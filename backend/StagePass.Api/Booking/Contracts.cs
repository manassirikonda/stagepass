namespace StagePass.Api.Booking;

public record HoldRequest(long EventId, string[]? Seats);
public record SeatView(string Label, int PriceCents, string Status);
public record HoldView(Guid Id, long EventId, string[] Seats, int TotalCents, DateTimeOffset ExpiresAt);
public record OrderView(Guid Id, long EventId, string[] Seats, int TotalCents, DateTimeOffset CreatedAt);
public sealed class BookingException(int status, string message) : Exception(message)
{
    public int Status { get; } = status;
}

public static class BookingRules
{
    public static string[] Validate(string[]? seats)
    {
        if (seats is null || seats.Length is < 1 or > 6)
            throw new BookingException(400, "Select between one and six seats.");
        if (seats.Any(s => s is null || s.Length != 2 || s[0] is < 'A' or > 'F' || s[1] is < '1' or > '8'))
            throw new BookingException(400, "Invalid seat label.");
        if (seats.Distinct(StringComparer.Ordinal).Count() != seats.Length)
            throw new BookingException(400, "A seat may only be selected once.");
        return seats.Order(StringComparer.Ordinal).ToArray();
    }

    public static bool IsActive(string status, DateTimeOffset expiresAt, DateTimeOffset now) => status == "ACTIVE" && expiresAt > now;
}
