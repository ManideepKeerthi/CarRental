Specification for CarRental usecase

Endpoints

GET /cars/search?pickup={location}&from={date}&to={date}&category={category}
- Validates inputs
- Queries providers via ICarRentalProvider implementations
- BudgetWheels weekend surcharge applied inside BudgetWheelsClient
- Filters unavailable vehicles (BudgetWheels may return available=false)
- Returns unified list of CarOffer (provider, category, dailyRate, totalPrice, cancellationPolicy, insuranceIncluded)

POST /cars/book
- Validates driver name, document, pickup location
- Validates document: Passport for international, National ID accepted for domestic
- Calls provider.BookAsync
- Stores booking in in-memory store
- Returns BookingConfirmation

GET /cars/booking/{reference}
- Returns stored booking

Providers
- PremiumDrive: flat daily rate, insurance included, free cancellation up to 48h
- BudgetWheels: base daily rate, weekend surcharge for Fri/Sat/Sun nights +20%, may be unavailable for some categories, non-refundable
- RoadRunner: tiered rates by duration, supports Economy and Compact only, free cancellation up to 72h

Submission structure

The expected submission layout (under submissions/<your-name>/usecase-002/) is:

```
README.md
spec.md
prompts.md
CarRental.Api/
CarRental.Tests/
carrental-ui/
prompts.md
reflection.md
```

