using System.Text.Json.Serialization;

namespace CarRental.Api.Models;

public record BookingRequest
{
    public string ProviderName { get; init; } = null!;
    public string PickupLocation { get; init; } = null!;
    public DateTime From { get; init; }
    public DateTime To { get; init; }
    public CarCategory Category { get; init; }
    public string DriverName { get; init; } = null!;
    public DocumentType DocumentType { get; init; }
    public string DocumentNumber { get; init; } = null!;
}
