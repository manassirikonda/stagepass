using StagePass.Api.Booking;
using Xunit;

namespace StagePass.Tests;

public class BookingRulesTests
{
    [Fact]
    public void SeatsAreSorted() => Assert.Equal(new[] { "A1", "F8" }, BookingRules.Validate(["F8", "A1"]));

    [Theory]
    [InlineData("A0")]
    [InlineData("G1")]
    [InlineData("A10")]
    [InlineData("")]
    public void InvalidSeatIsRejected(string label) => Assert.Throws<BookingException>(() => BookingRules.Validate([label]));

    [Fact]
    public void DuplicateSeatsAreRejected() => Assert.Throws<BookingException>(() => BookingRules.Validate(["A1", "A1"]));

    [Fact]
    public void EmptySelectionIsRejected() => Assert.Throws<BookingException>(() => BookingRules.Validate([]));

    [Fact]
    public void SevenSeatsAreRejected() => Assert.Throws<BookingException>(() => BookingRules.Validate(["A1", "A2", "A3", "A4", "A5", "A6", "A7"]));

    [Fact]
    public void ExpirationIsExclusive()
    {
        var now = DateTimeOffset.UtcNow;
        Assert.False(BookingRules.IsActive("ACTIVE", now, now));
        Assert.True(BookingRules.IsActive("ACTIVE", now.AddSeconds(1), now));
        Assert.False(BookingRules.IsActive("BOOKED", now.AddMinutes(1), now));
    }
}
