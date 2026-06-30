using System.Text.Json.Serialization;
using CarRental.Api.Models;
using System.Text.Json;
using CarRental.Api.Providers;
using CarRental.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();

// Allow CORS for local development (Angular dev server)
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowLocalDev", b =>
    {
        b.WithOrigins("http://localhost:4200", "http://localhost:5173")
         .AllowAnyHeader()
         .AllowAnyMethod()
         .AllowCredentials();
    });
});

// Accept/return enum values as strings in JSON payloads (helps with interactive testing)
builder.Services.Configure<Microsoft.AspNetCore.Http.Json.JsonOptions>(opts =>
{
    opts.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

// Domain services
builder.Services.AddSingleton<ILocationService, LocationService>();
builder.Services.AddSingleton<IBookingStore, InMemoryBookingStore>();
builder.Services.AddScoped<ICarAggregationService, CarAggregationService>();

// Providers - register implementations
builder.Services.AddScoped<ICarRentalProvider, PremiumDriveClient>();
builder.Services.AddScoped<ICarRentalProvider, BudgetWheelsClient>();
builder.Services.AddScoped<ICarRentalProvider, RoadRunnerClient>();

var app = builder.Build();

// Enable CORS middleware
app.UseCors("AllowLocalDev");
// Developer exception handler to return JSON error details during tests
app.UseExceptionHandler(a => a.Run(async context =>
{
    var feature = context.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>();
    var ex = feature?.Error;
    context.Response.StatusCode = 500;
    context.Response.ContentType = "text/plain; charset=utf-8";
    var msg = ex?.Message + "\n" + ex?.StackTrace;
    await context.Response.WriteAsync(msg ?? "Internal server error");
}));

// Serve a minimal OpenAPI document and a Swagger UI that loads it from CDN.
app.MapGet("/swagger/v1/swagger.json", () =>
{
    var json = @"{
  ""openapi"":""3.0.1"",
  ""info"": { ""title"": ""CarRental.Api"", ""version"": ""v1"" },
  ""paths"": {
    ""/cars/search"": { ""get"": { ""summary"": ""Search cars"", ""parameters"": [
      { ""name"": ""pickup"", ""in"": ""query"", ""required"": true, ""schema"": { ""type"": ""string"" } },
      { ""name"": ""from"", ""in"": ""query"", ""required"": true, ""schema"": { ""type"": ""string"", ""format"": ""date-time"" } },
      { ""name"": ""to"", ""in"": ""query"", ""required"": true, ""schema"": { ""type"": ""string"", ""format"": ""date-time"" } },
      { ""name"": ""category"", ""in"": ""query"", ""required"": false, ""schema"": { ""type"": ""string"" } }
    ], ""responses"": { ""200"": { ""description"": ""OK"" } } } },
    ""/cars/book"": { ""post"": { ""summary"": ""Create booking"", ""requestBody"": { ""required"": true, ""content"": { ""application/json"": { ""schema"": { ""$ref"": ""#/components/schemas/BookingRequest"" } } } }, ""responses"": { ""200"": { ""description"": ""OK"" } } } },
    ""/cars/booking/{reference}"": { ""get"": { ""summary"": ""Get booking"", ""parameters"": [ { ""name"": ""reference"", ""in"": ""path"", ""required"": true, ""schema"": { ""type"": ""string"" } } ], ""responses"": { ""200"": { ""description"": ""OK"" }, ""404"": { ""description"": ""Not found"" } } } }
  },
  ""components"": { ""schemas"": {
    ""BookingRequest"": { ""type"": ""object"", ""properties"": { ""ProviderName"": { ""type"": ""string"" }, ""PickupLocation"": { ""type"": ""string"" }, ""From"": { ""type"": ""string"", ""format"": ""date-time"" }, ""To"": { ""type"": ""string"", ""format"": ""date-time"" }, ""Category"": { ""type"": ""string"" }, ""DriverName"": { ""type"": ""string"" }, ""DocumentType"": { ""type"": ""string"" }, ""DocumentNumber"": { ""type"": ""string"" } }, ""required"": [""ProviderName"", ""PickupLocation"", ""From"", ""To"", ""DriverName"", ""DocumentNumber""] },
    ""CarOffer"": { ""type"": ""object"", ""properties"": { ""Provider"": { ""type"": ""string"" }, ""Category"": { ""type"": ""string"" }, ""DailyRate"": { ""type"": ""number"" }, ""TotalPrice"": { ""type"": ""number"" } } },
    ""BookingConfirmation"": { ""type"": ""object"", ""properties"": { ""Reference"": { ""type"": ""string"" }, ""Provider"": { ""type"": ""string"" }, ""TotalPrice"": { ""type"": ""number"" }, ""CancellationPolicy"": { ""type"": ""string"" }, ""Status"": { ""type"": ""string"" } } }
  } }
}";

    return Results.Content(json, "application/json");
});

app.MapGet("/", () => Results.Content(@"<!doctype html>
<html>
  <head>
    <meta charset='utf-8'/>
    <title>CarRental.Api - Swagger UI</title>
    <link rel='stylesheet' href='https://cdnjs.cloudflare.com/ajax/libs/swagger-ui/4.15.5/swagger-ui.css' />
  </head>
  <body>
    <div id='swagger-ui'></div>
    <script src='https://cdnjs.cloudflare.com/ajax/libs/swagger-ui/4.15.5/swagger-ui-bundle.js'></script>
    <script>
      const ui = SwaggerUIBundle({ url: '/swagger/v1/swagger.json', dom_id: '#swagger-ui' });
    </script>
  </body>
</html>", "text/html"));

// Minimal OpenAPI JSON and Swagger UI are served from application endpoints below.

app.MapGet("/cars/search", async (HttpRequest req, ICarAggregationService aggregator, ILocationService locService) =>
{
    var pickup = req.Query["pickup"].ToString();
    var fromStr = req.Query["from"].ToString();
    var toStr = req.Query["to"].ToString();
    var category = req.Query["category"].ToString();

    if (string.IsNullOrWhiteSpace(pickup) || string.IsNullOrWhiteSpace(fromStr) || string.IsNullOrWhiteSpace(toStr))
        return Results.Text(JsonSerializer.Serialize(new { error = "pickup, from and to query parameters are required" }), "application/json", statusCode: 400);

    if (!DateTime.TryParse(fromStr, out var from) || !DateTime.TryParse(toStr, out var to))
        return Results.Text(JsonSerializer.Serialize(new { error = "from and to must be valid dates" }), "application/json", statusCode: 400);

    if (to <= from)
        return Results.Text(JsonSerializer.Serialize(new { error = "to must be after from" }), "application/json", statusCode: 400);

    CarCategory? cat = null;
    if (!string.IsNullOrWhiteSpace(category))
    {
        if (!Enum.TryParse<CarCategory>(category, true, out var c))
            return Results.Text(JsonSerializer.Serialize(new { error = "invalid category" }), "application/json", statusCode: 400);
        cat = c;
    }

    var results = (await aggregator.SearchAsync(pickup, from, to, cat)).ToArray();
    var json = JsonSerializer.Serialize(results);
    return Results.Content(json, "application/json");
})
.WithName("SearchCars");

// Provide list of supported pickup locations for the UI
app.MapGet("/locations", (ILocationService locService) =>
{
    var locations = locService.GetAll();
    return Results.Json(locations);
}).WithName("Locations");

app.MapPost("/cars/book", async (HttpRequest httpReq, IEnumerable<ICarRentalProvider> providers, IBookingStore store, ILocationService locService) =>
{
    // read raw body for more robust deserialization and clearer errors
    string body;
    using (var sr = new StreamReader(httpReq.Body))
    {
        body = await sr.ReadToEndAsync();
    }

    var options = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    };
    options.Converters.Add(new JsonStringEnumConverter());

    BookingRequest? request = null;
    try
    {
        request = JsonSerializer.Deserialize<BookingRequest>(body, options);
    }
    catch (Exception ex)
    {
        return Results.Text(JsonSerializer.Serialize(new { error = "Failed to parse JSON body", details = ex.Message, body }), "application/json", statusCode: 400);
    }

    if (request == null)
        return Results.Text(JsonSerializer.Serialize(new { error = "Empty or invalid booking request", body }), "application/json", statusCode: 400);

    // basic validation
    if (string.IsNullOrWhiteSpace(request.DriverName) || string.IsNullOrWhiteSpace(request.DocumentNumber) || string.IsNullOrWhiteSpace(request.PickupLocation))
        return Results.Text(JsonSerializer.Serialize(new { error = "driverName, documentNumber and pickupLocation are required" }), "application/json", statusCode: 400);

    if (request.To <= request.From)
        return Results.Text(JsonSerializer.Serialize(new { error = "to must be after from" }), "application/json", statusCode: 400);

    // document validation server-side
    var isInternational = locService.IsInternational(request.PickupLocation);
    if (isInternational && request.DocumentType != DocumentType.Passport)
        return Results.Text(JsonSerializer.Serialize(new { error = "Passport required for international pickup locations" }), "application/json", statusCode: 422);

    if (!isInternational && request.DocumentType != DocumentType.Passport && request.DocumentType != DocumentType.NationalId)
        return Results.Text(JsonSerializer.Serialize(new { error = "Invalid document type for domestic pickup" }), "application/json", statusCode: 422);

    // find provider
    var provider = providers.FirstOrDefault(p => p.ProviderName == request.ProviderName);
    if (provider == null)
        return Results.Text(JsonSerializer.Serialize(new { error = "unknown provider" }), "application/json", statusCode: 400);

    var booking = await provider.BookAsync(request);
    // store booking
    await store.SaveAsync(booking);
    var j = JsonSerializer.Serialize(booking);
    return Results.Content(j, "application/json");
});

app.MapGet("/cars/booking/{reference}", async (string reference, IBookingStore store) =>
{
    var b = await store.GetAsync(reference);
    if (b == null) return Results.NotFound();
    var jb = JsonSerializer.Serialize(b);
    return Results.Content(jb, "application/json");
});

app.Run();

public partial class Program { }
