CarRental: Car Hire Search & Booking Scenario

Summary
This repository contains a .NET Minimal API (CarRental.Api) that demonstrates searching and booking car rental offers by aggregating multiple provider clients (stubs). The implementation focuses on a clear provider abstraction, provider-specific pricing rules, request validation, and an in-memory booking store for demos and tests.

Approach
- Minimal API: single-file Program.cs that exposes lightweight endpoints and an embedded minimal OpenAPI JSON + Swagger UI.
- Provider abstraction: ICarRentalProvider defines SearchAsync and BookAsync; three providers implement it: PremiumDriveClient, BudgetWheelsClient, RoadRunnerClient. Providers are registered in DI and aggregated by CarAggregationService.
- Normalization: Each provider returns CarOffer records so aggregation can sort and return unified results.
- Encapsulated pricing rules: provider-specific logic lives inside provider clients (BudgetWheels applies a weekend surcharge, RoadRunner uses tiered daily rates based on rental length, PremiumDrive provides fixed per-day rates and includes insurance).
- Validation & booking: Program.cs validates requests (required fields, date ranges) and uses LocationService to enforce document rules (passports required for international pickups). Successful bookings are returned as BookingConfirmation and persisted in InMemoryBookingStore.

Architectural decisions
- Single responsibility and separation of concerns: provider pricing and availability logic is contained inside each ICarRentalProvider implementation so adding or changing providers does not affect aggregation or booking orchestration.
- Provider aggregation: CarAggregationService simply composes provider SearchAsync results and sorts by TotalPrice. This keeps aggregation logic minimal and testable.
- Deterministic stubs and in-memory store: providers are deterministic in-code stubs and bookings are persisted in-memory to make unit and integration tests reliable and fast.
- Validation boundaries: Input validation and document-type enforcement are implemented at the API boundary (Program.cs) to guarantee server-side safety even when client-side validation is present.
- Extensibility for new providers: RoadRunner demonstrates the live-tweak requirement: adding a new provider required only a new ICarRentalProvider implementation and DI registration, no change to aggregator or booking logic.

Copilot usage
- GitHub Copilot was used interactively to generate code patterns, initial method bodies, and test scaffolding. All Copilot suggestions were reviewed and adjusted by hand.
- Files where Copilot provided noticeable scaffolding that was then adapted:
  - CarRental.Api/Program.cs (endpoints and validation wiring)
  - CarRental.Api/Providers/*Client.cs (pricing rule implementation sketches)
  - CarRental.Api/Services/* (aggregation and in-memory store helpers)
  - CarRental.Tests/* (unit and integration test scaffolds)
  - carrental-ui/* (component templates and signal-based state wiring)
- Review process: after accepting Copilot suggestions I audited pricing calculations, edge cases (date parsing and weekend surcharge), and server responses to ensure they matched the spec and tests.

Key components
- Program.cs: endpoint definitions (/, /swagger/v1/swagger.json, /cars/search, /cars/book, /cars/booking/{reference}), request validation, DI registration, and minimal OpenAPI JSON.
- Providers/: PremiumDriveClient.cs, BudgetWheelsClient.cs, RoadRunnerClient.cs, ICarRentalProvider.cs
- Services/: CarAggregationService.cs, BookingStore.cs (InMemoryBookingStore), LocationService
- Models/: CarOffer.cs, CarCategory.cs, BookingRequest.cs, BookingConfirmation.cs

Endpoints (summary)
- GET /cars/search?pickup={loc}&from={date}&to={date}[&category={category}] : aggregate provider offers and return sorted results by TotalPrice.
- POST /cars/book : create a booking (accepts BookingRequest JSON). Server validates required fields, date ranges, and document rules before calling the chosen provider's BookAsync.
- GET /cars/booking/{reference} : retrieve stored booking confirmation (in-memory store).

Examples

GET /cars/search example
- Request (HTTP GET):

  /cars/search?pickup=London&from=2026-06-10T10:00:00Z&to=2026-06-13T10:00:00Z

- Successful JSON response (array of CarOffer objects):

  [
	{
	  "Provider": "BudgetWheels",
	  "Category": "Economy",
	  "DailyRate": 45.00,
	  "TotalPrice": 162.00,
	  "CancellationPolicy": "Non-refundable",
	  "InsuranceIncluded": false
	},
	{
	  "Provider": "PremiumDrive",
	  "Category": "Economy",
	  "DailyRate": 70.00,
	  "TotalPrice": 210.00,
	  "CancellationPolicy": "Free cancellation up to 48h before pickup",
	  "InsuranceIncluded": true
	}
  ]

POST /cars/book example
- Request (HTTP POST to /cars/book) JSON payload (BookingRequest):

  {
	"ProviderName": "PremiumDrive",
	"PickupLocation": "Springfield",
	"From": "2026-06-20T10:00:00Z",
	"To": "2026-06-23T10:00:00Z",
	"Category": "Economy",
	"DriverName": "Alice Example",
	"DocumentType": "NationalId",
	"DocumentNumber": "ID123456"
  }

- Successful JSON response (BookingConfirmation):

  {
	"Reference": "PD-5f2e3c8b9a4e4f1a9c6d3b2a",
	"Provider": "PremiumDrive",
	"TotalPrice": 210.00,
	"CancellationPolicy": "Free cancellation up to 48h before pickup",
	"Status": "Confirmed"
  }

GET /cars/booking/{reference} example
- Request (HTTP GET):

  /cars/booking/PD-5f2e3c8b9a4e4f1a9c6d3b2a

- Successful JSON response (BookingConfirmation):

  {
	"Reference": "PD-5f2e3c8b9a4e4f1a9c6d3b2a",
	"Provider": "PremiumDrive",
	"TotalPrice": 210.00,
	"CancellationPolicy": "Free cancellation up to 48h before pickup",
	"Status": "Confirmed"
  }

Example error response (invalid document for international pickup)
- POST /cars/book with a NationalId for an international pickup (London) returns 422 Unprocessable Entity.

Request payload:

  {
	"ProviderName": "PremiumDrive",
	"PickupLocation": "London",
	"From": "2026-06-20T10:00:00Z",
	"To": "2026-06-23T10:00:00Z",
	"Category": "Economy",
	"DriverName": "Alice Example",
	"DocumentType": "NationalId",
	"DocumentNumber": "ID123456"
  }

Response (HTTP 422):

  {
	"error": "Passport required for international pickup locations"
  }

Enum values (pass as strings)
- CarCategory: Economy, Compact, SUV, Minivan
- DocumentType: Passport, NationalId

Note: Program.cs configures JSON to serialize enums as strings (JsonStringEnumConverter). When calling the API from clients, use the enum names shown above for the category and documentType fields.

Provider rules (high level)
- BudgetWheels: base daily rates per category; Friday/Saturday/Sunday nights cost 20% more (weekend surcharge). Some categories may be marked unavailable.
- RoadRunner: supports Economy and Compact only; applies tiered rates (premium for short rentals, standard for mid-length, discount for long rentals).
- PremiumDrive: fixed per-day rates across all categories and includes insurance by default.

Validation rules
- Basic required fields: DriverName, DocumentNumber, PickupLocation, and valid From/To.
- Document enforcement: LocationService.IsInternational determines whether a pickup is international; passports are required for international pickups; domestic pickups accept Passport or NationalId.

How to run
1. Install .NET 10 SDK (or the SDK matching the TargetFramework in CarRental.Api.csproj): https://dotnet.microsoft.com
2. From the repository root run: dotnet run --project CarRental.Api
3. Open http://localhost:5000/ (or the URL printed by the app) to open the embedded Swagger UI.

Testing
Run unit tests from the solution root: dotnet test

Copilot usage
- GitHub Copilot assisted during development by generating code patterns, wiring DI, and producing initial implementations and tests. All suggestions were reviewed and adjusted manually to ensure the provider pricing rules, validation, and aggregation behavior matched the intended use case.

Notes
- This project is for demonstration and exercises: it uses deterministic stubs and in-memory persistence and is not production-ready. Replace in-memory stores and stubs with real services for production use.

Assumptions
- Target framework: The projects target net10.0 in the provided csproj files. This README and scripts assume the .NET 10 SDK is available. If you intend to run on a different SDK (for example .NET 7), update the project TargetFramework accordingly.
- Location determination: LocationService contains a small deterministic list of domestic (Springfield, Shelbyville) and international (London, Paris, Tokyo) locations. Unknown locations are treated as international by default.
- Currency and rounding: Prices are represented as decimal and rounded to two decimal places where surcharges apply. No currency conversion or localization is implemented.
- Time zones: Date/time values are accepted in ISO 8601 format and parsed with DateTime.TryParse; the sample scripts use UTC timestamps. The implementation assumes dates in requests are comparable using DateTime values without timezone normalization.
- Concurrency and persistence: Bookings are persisted in an in-memory dictionary (InMemoryBookingStore). This is deterministic for tests but not durable across restarts. For production, replace with a persistent store.
- Provider stubs: Provider clients are deterministic in-code stubs with representative rates and availability. They are not networked APIs.
- Security: No authentication/authorization is implemented for this demo. Do not expose this API publicly without adding proper security.

Frontend (carrental-ui)
- The frontend is an Angular application located in the carrental-ui folder. It is an Angular standalone-component based UI (uses Angular 22 APIs and signals) that demonstrates the same scenarios described in the spec:
  - Search form (pickup dropdown, pickup date, return date, optional category)
  - Results list showing per-provider badge, category, per-day rate, total price, cancellation policy, and insurance indicator
  - Booking form (driver name, document type, document number) with client-side document checks that mirror server-side rules
  - Booking confirmation view

How to run the Angular UI
1. Install Node.js (recommended v18+) and npm.
2. Change to the UI folder and install dependencies:
   cd carrental-ui
   npm install
3. Start the dev server (default port 4200):
   npm start
4. The app will run at http://localhost:4200 by default. It expects the API at http://localhost:5000. To point the UI at a different API base URL set the global variable before the app loads (for dev/testing) or edit the API base injection in the source:
   window.CAR_RENTAL_API_URL = 'http://localhost:5000'

Notes
- The frontend currently uses template bindings and Angular signals. Client-side checks are provided but server-side validation is authoritative.
- The UI scripts are defined in carrental-ui/package.json (start, build, test).
- To build a production bundle run `npm run build` from the carrental-ui folder. Server-side rendering is available via the provided npm script if desired (see package.json).

Sample script
 - A convenience PowerShell script is included at scripts/run-samples.ps1. It can start the API and then performs a sample search and booking request against the running API.
 - Prerequisites: .NET SDK (dotnet) on PATH.
 - Examples:
	- Start API run samples (PowerShell Core or Windows PowerShell):
		pwsh .\scripts\run-samples.ps1 -StartApi
	- If you already started services, run only the sample calls (uses CAR_RENTAL_API_URL or http://localhost:5000):
		pwsh .\scripts\run-samples.ps1
 - The script URL-encodes date parameters and prints JSON responses (search results and booking confirmation) to the console. If the API returns errors the script prints them as well.
