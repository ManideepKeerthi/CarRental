using CarRental.Api.Models;

namespace CarRental.Api.Providers;

public interface ICarRentalProvider
{
    string ProviderName { get; }
    Task<IEnumerable<CarOffer>> SearchAsync(string pickup, DateTime from, DateTime to, CarCategory? category = null);
    Task<BookingConfirmation> BookAsync(BookingRequest request);
}
