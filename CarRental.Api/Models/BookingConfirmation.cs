namespace CarRental.Api.Models;

public record BookingConfirmation
{
    public string Reference { get; init; } = null!;
    public string Provider { get; init; } = null!;
    public decimal TotalPrice { get; init; }
    public string? CancellationPolicy { get; init; }
    public string Status { get; init; } = "Confirmed";
}
