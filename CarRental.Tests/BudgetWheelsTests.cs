using System;
using System.Linq;
using CarRental.Api.Providers;
using System.Threading.Tasks;
using Xunit;

namespace CarRental.Tests;

public class BudgetWheelsTests
{
    [Fact]
    public async Task WeekendSurcharge_AppliedCorrectly()
    {
        var client = new BudgetWheelsClient();
        var pickup = new DateTime(2026, 06, 05); // Friday
        var to = pickup.AddDays(3); // Fri, Sat, Sun nights -> 3 nights all weekends
        var results = await client.SearchAsync("London", pickup, to, null);
        var econ = results.First(r => r.Category == CarRental.Api.Models.CarCategory.Economy);
        // base rate 45, weekend nights 45 *1.2 = 54.0 each, total 162.0
        Assert.Equal(162.0m, econ.TotalPrice);
    }
}
