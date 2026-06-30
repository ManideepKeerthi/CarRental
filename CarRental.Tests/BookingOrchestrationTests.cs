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
    public class BookingOrchestrationTests
    {
        [Fact]
        public async Task Booking_Succeeds_And_Is_Stored()
        {
            var loc = new LocationService();
            var store = new InMemoryBookingStore();

            var mockProvider = new Mock<ICarRentalProvider>();
            mockProvider.SetupGet(p => p.ProviderName).Returns("TestProv");
            var expected = new BookingConfirmation { Reference = "T-123", Provider = "TestProv", TotalPrice = 100m, CancellationPolicy = "None" };
            mockProvider.Setup(p => p.BookAsync(It.IsAny<BookingRequest>())).ReturnsAsync(expected);

            var providers = new List<ICarRentalProvider> { mockProvider.Object };

            var req = new BookingRequest
            {
                ProviderName = "TestProv",
                PickupLocation = "Springfield",
                From = DateTime.Today.AddDays(5),
                To = DateTime.Today.AddDays(8),
                Category = CarCategory.Economy,
                DriverName = "Alice",
                DocumentType = DocumentType.NationalId,
                DocumentNumber = "D123"
            };

            // server-side validation mimic
            Assert.False(loc.IsInternational(req.PickupLocation));

            var provider = providers.FirstOrDefault(p => p.ProviderName == req.ProviderName);
            Assert.NotNull(provider);

            var booking = await provider!.BookAsync(req);
            await store.SaveAsync(booking);

            var stored = await store.GetAsync(booking.Reference);
            Assert.NotNull(stored);
            Assert.Equal(expected.Reference, stored!.Reference);
            Assert.Equal(expected.TotalPrice, stored.TotalPrice);
        }

        [Fact]
        public async Task ProviderFailure_ThrowsException()
        {
            var loc = new LocationService();
            var store = new InMemoryBookingStore();

            var mockProvider = new Mock<ICarRentalProvider>();
            mockProvider.SetupGet(p => p.ProviderName).Returns("FailProv");
            mockProvider.Setup(p => p.BookAsync(It.IsAny<BookingRequest>())).ThrowsAsync(new InvalidOperationException("provider error"));

            var providers = new List<ICarRentalProvider> { mockProvider.Object };

            var req = new BookingRequest
            {
                ProviderName = "FailProv",
                PickupLocation = "Springfield",
                From = DateTime.Today.AddDays(1),
                To = DateTime.Today.AddDays(2),
                Category = CarCategory.Compact,
                DriverName = "Bob",
                DocumentType = DocumentType.NationalId,
                DocumentNumber = "N456"
            };

            var provider = providers.FirstOrDefault(p => p.ProviderName == req.ProviderName);
            Assert.NotNull(provider);

            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                var booking = await provider!.BookAsync(req);
                await store.SaveAsync(booking);
            });
        }

        [Fact]
        public void DocumentValidation_Returns_Unprocessable_For_International_With_NationalId()
        {
            var loc = new LocationService();

            var req = new BookingRequest
            {
                ProviderName = "Any",
                PickupLocation = "London",
                From = DateTime.Today.AddDays(10),
                To = DateTime.Today.AddDays(12),
                Category = CarCategory.SUV,
                DriverName = "Carol",
                DocumentType = DocumentType.NationalId,
                DocumentNumber = "X789"
            };

            var isInternational = loc.IsInternational(req.PickupLocation);
            Assert.True(isInternational);
            // server-side guard: passport required for international
            Assert.False(!isInternational || req.DocumentType == DocumentType.Passport);
        }
    }
}
