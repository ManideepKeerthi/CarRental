using System.Net.Http.Json;
using System.Threading.Tasks;
using CarRental.Api.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CarRental.Tests.Integration;

public class ApiIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public ApiIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SearchEndpoint_ReturnsOk()
    {
        var client = _factory.CreateClient();
        var from = System.DateTime.UtcNow.Date.AddDays(10).ToString("o");
        var to = System.DateTime.UtcNow.Date.AddDays(12).ToString("o");
        var resp = await client.GetAsync($"/cars/search?pickup=London&from={from}&to={to}");
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync();
            Assert.True(false, $"Search failed: {resp.StatusCode} {body}");
        }
        var offers = await resp.Content.ReadFromJsonAsync<CarOffer[]>();
        Assert.NotNull(offers);
    }

    [Fact]
    public async Task Full_Search_Book_Confirm_EndToEnd()
    {
        var client = _factory.CreateClient();
        var from = System.DateTime.UtcNow.Date.AddDays(15);
        var to = from.AddDays(3);

        // 1) search
        var searchResp = await client.GetAsync($"/cars/search?pickup=Springfield&from={from:o}&to={to:o}");
        searchResp.EnsureSuccessStatusCode();
        var offers = await searchResp.Content.ReadFromJsonAsync<CarOffer[]>();
        Assert.NotNull(offers);
        Assert.NotEmpty(offers);

        // pick first offer and book
        var first = offers![0];
        var req = new BookingRequest
        {
            ProviderName = first.Provider,
            PickupLocation = "Springfield",
            From = from,
            To = to,
            Category = first.Category,
            DriverName = "E2ETester",
            DocumentType = DocumentType.NationalId,
            DocumentNumber = "E2E-100"
        };

        var bookResp = await client.PostAsJsonAsync("/cars/book", req);
        bookResp.EnsureSuccessStatusCode();
        var conf = await bookResp.Content.ReadFromJsonAsync<BookingConfirmation>();
        Assert.NotNull(conf);

        // retrieve booking
        var get = await client.GetAsync($"/cars/booking/{conf!.Reference}");
        get.EnsureSuccessStatusCode();
        var stored = await get.Content.ReadFromJsonAsync<BookingConfirmation>();
        Assert.Equal(conf.Reference, stored!.Reference);
    }

    [Fact]
    public async Task BookingFlow_EndToEnd()
    {
        var client = _factory.CreateClient();
        var from = System.DateTime.UtcNow.Date.AddDays(20);
        var to = from.AddDays(3);

        var req = new BookingRequest
        {
            ProviderName = "PremiumDrive",
            PickupLocation = "Springfield",
            From = from,
            To = to,
            Category = CarCategory.Economy,
            DriverName = "Tester",
            DocumentType = DocumentType.NationalId,
            DocumentNumber = "ID100"
        };

        var resp = await client.PostAsJsonAsync("/cars/book", req);
        if (!resp.IsSuccessStatusCode)
        {
            var body = await resp.Content.ReadAsStringAsync();
            Assert.True(false, $"Booking failed: {resp.StatusCode} {body}");
        }
        var conf = await resp.Content.ReadFromJsonAsync<BookingConfirmation>();
        Assert.NotNull(conf);

        var get = await client.GetAsync($"/cars/booking/{conf!.Reference}");
        get.EnsureSuccessStatusCode();
        var stored = await get.Content.ReadFromJsonAsync<BookingConfirmation>();
        Assert.Equal(conf.Reference, stored!.Reference);
    }

    [Fact]
    public async Task BookingEndpoint_Returns422_For_InvalidDocument()
    {
        var client = _factory.CreateClient();
        var from = System.DateTime.UtcNow.Date.AddDays(30);
        var to = from.AddDays(2);

        var req = new BookingRequest
        {
            ProviderName = "PremiumDrive",
            PickupLocation = "London",
            From = from,
            To = to,
            Category = CarCategory.Economy,
            DriverName = "Tester",
            DocumentType = DocumentType.NationalId,
            DocumentNumber = "ID200"
        };

        var resp = await client.PostAsJsonAsync("/cars/book", req);
        if (resp.IsSuccessStatusCode)
        {
            Assert.True(false, "Expected UnprocessableEntity but request succeeded");
        }
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Equal(System.Net.HttpStatusCode.UnprocessableEntity, resp.StatusCode);
    }
}
