using CarRental.Api.Models;

namespace CarRental.Api.Providers;

public class BudgetWheelsClient : ICarRentalProvider
{
    public string ProviderName => "BudgetWheels";

    // base daily rates
    private readonly Dictionary<CarCategory, (decimal rate, bool available)> _base = new()
    {
        { CarCategory.Economy, (45m, true) },
        { CarCategory.Compact, (55m, true) },
        { CarCategory.SUV, (90m, false) },
        { CarCategory.Minivan, (130m, true) }
    };

    public Task<IEnumerable<CarOffer>> SearchAsync(string pickup, DateTime from, DateTime to, CarCategory? category = null)
    {
        var list = new List<CarOffer>();
        var days = (to - from).Days;
        foreach (var kv in _base)
        {
            if (category.HasValue && category.Value != kv.Key) continue;
            if (!kv.Value.available) continue; // filter unavailable

            var daily = kv.Value.rate;
            // weekend surcharge: Friday, Saturday, Sunday nights cost 20% more
            decimal total = 0m;
            for (var d = from.Date; d < to.Date; d = d.AddDays(1))
            {
                var nightly = daily;
                var dow = d.DayOfWeek;
                if (dow == DayOfWeek.Friday || dow == DayOfWeek.Saturday || dow == DayOfWeek.Sunday)
                    nightly = decimal.Round(nightly * 1.2m, 2);
                total += nightly;
            }

            list.Add(new CarOffer
            {
                Provider = ProviderName,
                Category = kv.Key,
                DailyRate = kv.Value.rate,
                TotalPrice = total,
                CancellationPolicy = "Non-refundable",
                InsuranceIncluded = false
            });
        }

        return Task.FromResult(list.AsEnumerable());
    }

    public Task<BookingConfirmation> BookAsync(BookingRequest request)
    {
        var days = (request.To - request.From).Days;
        // Calculate total same way as search
        var baseRate = _base[request.Category].rate;
        decimal total = 0m;
        for (var d = request.From.Date; d < request.To.Date; d = d.AddDays(1))
        {
            var nightly = baseRate;
            var dow = d.DayOfWeek;
            if (dow == DayOfWeek.Friday || dow == DayOfWeek.Saturday || dow == DayOfWeek.Sunday)
                nightly = decimal.Round(nightly * 1.2m, 2);
            total += nightly;
        }

        var conf = new BookingConfirmation { Reference = $"BW-{Guid.NewGuid():N}", Provider = ProviderName, TotalPrice = total, CancellationPolicy = "Non-refundable", Status = "Confirmed" };
        return Task.FromResult(conf);
    }
}
