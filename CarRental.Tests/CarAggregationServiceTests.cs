using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CarRental.Api.Models;
using CarRental.Api.Services;
using CarRental.Api.Providers;
using Moq;
using Xunit;

namespace CarRental.Tests
{
    public class CarAggregationServiceTests
    {
        [Fact]
        public async Task Aggregation_Returns_Normalized_And_Sorted_Offers()
        {
            // Arrange: two providers with overlapping categories and different prices
            var mockProvA = new Mock<ICarRentalProvider>();
            mockProvA.SetupGet(p => p.ProviderName).Returns("ProvA");
            mockProvA.Setup(p => p.SearchAsync(It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CarCategory?>()))
                .ReturnsAsync(new[] {
                    new CarOffer { Provider = "ProvA", Category = CarCategory.Economy, DailyRate = 100m, TotalPrice = 200m, CancellationPolicy = "X", InsuranceIncluded = false },
                    new CarOffer { Provider = "ProvA", Category = CarCategory.Compact, DailyRate = 80m, TotalPrice = 160m, CancellationPolicy = "X", InsuranceIncluded = false }
                } as IEnumerable<CarOffer>);

            var mockProvB = new Mock<ICarRentalProvider>();
            mockProvB.SetupGet(p => p.ProviderName).Returns("ProvB");
            mockProvB.Setup(p => p.SearchAsync(It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<CarCategory?>()))
                .ReturnsAsync(new[] {
                    new CarOffer { Provider = "ProvB", Category = CarCategory.Economy, DailyRate = 70m, TotalPrice = 150m, CancellationPolicy = "Y", InsuranceIncluded = true }
                } as IEnumerable<CarOffer>);

            var providers = new List<ICarRentalProvider> { mockProvA.Object, mockProvB.Object };
            var svc = new CarAggregationService(providers);

            // Act
            var from = DateTime.Today.AddDays(10);
            var to = from.AddDays(2);
            var results = (await svc.SearchAsync("Any", from, to, null)).ToArray();

            // Assert: all offers present and sorted by TotalPrice ascending
            Assert.Equal(3, results.Length);
            Assert.Equal(150m, results[0].TotalPrice);
            Assert.Equal("ProvB", results[0].Provider);
            Assert.Equal(160m, results[1].TotalPrice);
            Assert.Equal("ProvA", results[1].Provider);
            Assert.Equal(200m, results[2].TotalPrice);
            Assert.Equal("ProvA", results[2].Provider);

            // Normalization: check required fields are present
            foreach (var r in results)
            {
                Assert.False(string.IsNullOrWhiteSpace(r.Provider));
                Assert.True(r.DailyRate > 0);
                Assert.True(r.TotalPrice > 0);
            }
        }
    }
}
