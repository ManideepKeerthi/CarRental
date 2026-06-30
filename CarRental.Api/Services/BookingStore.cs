using CarRental.Api.Models;

namespace CarRental.Api.Services;

public interface IBookingStore
{
    Task SaveAsync(BookingConfirmation conf);
    Task<BookingConfirmation?> GetAsync(string reference);
}

public class InMemoryBookingStore : IBookingStore
{
    private readonly Dictionary<string, BookingConfirmation> _store = new();

    public Task SaveAsync(BookingConfirmation conf)
    {
        _store[conf.Reference] = conf;
        return Task.CompletedTask;
    }

    public Task<BookingConfirmation?> GetAsync(string reference)
    {
        _store.TryGetValue(reference, out var conf);
        return Task.FromResult(conf);
    }
}

public interface ILocationService
{
    bool IsInternational(string location);
    IEnumerable<string> GetAll();
}

public class LocationService : ILocationService
{
    // deterministic list with at least 2 domestic and 3 international
    private readonly HashSet<string> _domestic = new(StringComparer.OrdinalIgnoreCase) { "Springfield", "Shelbyville" };
    private readonly HashSet<string> _international = new(StringComparer.OrdinalIgnoreCase) { "London", "Paris", "Tokyo" };

    public bool IsInternational(string location)
    {
        if (string.IsNullOrWhiteSpace(location)) return false;
        if (_domestic.Contains(location)) return false;
        if (_international.Contains(location)) return true;
        // fallback: treat unknown locations as international
        return true;
    }

    public IEnumerable<string> GetAll()
    {
        return _domestic.Concat(_international);
    }
}
