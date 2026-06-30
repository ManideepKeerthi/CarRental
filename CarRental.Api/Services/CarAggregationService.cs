using CarRental.Api.Models;
using CarRental.Api.Providers;

namespace CarRental.Api.Services;

public interface ICarAggregationService
{
    Task<IEnumerable<CarOffer>> SearchAsync(string pickup, DateTime from, DateTime to, CarCategory? category = null);
}

public class CarAggregationService : ICarAggregationService
{
    private readonly IEnumerable<ICarRentalProvider> _providers;

    public CarAggregationService(IEnumerable<ICarRentalProvider> providers)
    {
        _providers = providers;
    }

    public async Task<IEnumerable<CarOffer>> SearchAsync(string pickup, DateTime from, DateTime to, CarCategory? category = null)
    {
        var tasks = _providers.Select(p => p.SearchAsync(pickup, from, to, category));
        var results = await Task.WhenAll(tasks);
        return results.SelectMany(x => x).OrderBy(r => r.TotalPrice);
    }
}
