using CarRental.Api.Models;

namespace CarRental.Api.Providers;

public class RoadRunnerClient : ICarRentalProvider
{
    public string ProviderName => "RoadRunner";

    // supports Economy and Compact only
    private readonly Dictionary<CarCategory, bool> _available = new()
    {
        { CarCategory.Economy, true },
        { CarCategory.Compact, true },
        { CarCategory.SUV, false },
        { CarCategory.Minivan, false }
    };

    // rates per tier
    private readonly (decimal premium, decimal standard, decimal discount) _rates = (100m, 80m, 60m);

    public Task<IEnumerable<CarOffer>> SearchAsync(string pickup, DateTime from, DateTime to, CarCategory? category = null)
    {
        var list = new List<CarOffer>();
        var days = (to - from).Days;
        foreach (var kv in _available)
        {
            if (category.HasValue && category.Value != kv.Key) continue;
            if (!kv.Value) continue;

            decimal daily = _rates.standard;
            if (days <= 3) daily = _rates.premium;
            else if (days >= 8) daily = _rates.discount;

            var total = daily * days;

            list.Add(new CarOffer
            {
                Provider = ProviderName,
                Category = kv.Key,
                DailyRate = daily,
                TotalPrice = total,
                CancellationPolicy = "Free cancellation up to 72h before pickup",
                InsuranceIncluded = false
            });
        }

        return Task.FromResult(list.AsEnumerable());
    }

    public Task<BookingConfirmation> BookAsync(BookingRequest request)
    {
        var days = (request.To - request.From).Days;
        decimal daily = _rates.standard;
        if (days <= 3) daily = _rates.premium;
        else if (days >= 8) daily = _rates.discount;
        var total = daily * days;
        var conf = new BookingConfirmation { Reference = $"RR-{Guid.NewGuid():N}", Provider = ProviderName, TotalPrice = total, CancellationPolicy = "Free cancellation up to 72h before pickup", Status = "Confirmed" };
        return Task.FromResult(conf);
    }
}
