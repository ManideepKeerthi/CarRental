using CarRental.Api.Models;

namespace CarRental.Api.Providers;

public class PremiumDriveClient : ICarRentalProvider
{
    public string ProviderName => "PremiumDrive";

    // Hardcoded representative rates (per-day) for categories
    private readonly Dictionary<CarCategory, decimal> _rates = new()
    {
        { CarCategory.Economy, 70m },
        { CarCategory.Compact, 85m },
        { CarCategory.SUV, 120m },
        { CarCategory.Minivan, 150m }
    };

    public Task<IEnumerable<CarOffer>> SearchAsync(string pickup, DateTime from, DateTime to, CarCategory? category = null)
    {
        var days = (to - from).Days;
        var list = new List<CarOffer>();
        foreach (var kv in _rates)
        {
            if (category.HasValue && category.Value != kv.Key) continue;
            var daily = kv.Value;
            var total = daily * days;
            list.Add(new CarOffer
            {
                Provider = ProviderName,
                Category = kv.Key,
                DailyRate = daily,
                TotalPrice = total,
                CancellationPolicy = "Free cancellation up to 48h before pickup",
                InsuranceIncluded = true
            });
        }

        return Task.FromResult(list.AsEnumerable());
    }

    public Task<BookingConfirmation> BookAsync(BookingRequest request)
    {
        // Simple deterministic reference
        var refId = $"PD-{Guid.NewGuid():N}";
        var days = (request.To - request.From).Days;
        var total = _rates[request.Category] * days;
        var conf = new BookingConfirmation { Reference = refId, Provider = ProviderName, TotalPrice = total, CancellationPolicy = "Free cancellation up to 48h before pickup", Status = "Confirmed" };
        return Task.FromResult(conf);
    }
}
