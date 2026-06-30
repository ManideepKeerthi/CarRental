namespace CarRental.Api.Models;

public record CarOffer
{
    public string Provider { get; init; } = null!;
    public CarCategory Category { get; init; }
    public decimal DailyRate { get; init; }
    public decimal TotalPrice { get; init; }
    public string? CancellationPolicy { get; init; }
    public bool InsuranceIncluded { get; init; }
}
