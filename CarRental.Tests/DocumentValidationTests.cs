using System;
using CarRental.Api.Models;
using CarRental.Api.Services;
using Xunit;

namespace CarRental.Tests;

public class DocumentValidationTests
{
    [Fact]
    public void InternationalLocation_RequiresPassport()
    {
        var loc = new LocationService();
        Assert.True(loc.IsInternational("London"));
        Assert.False(loc.IsInternational("Springfield"));
    }
}
