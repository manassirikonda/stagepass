using Microsoft.EntityFrameworkCore;
using StagePass.Api.Data;

namespace StagePass.Api.Booking;

public sealed class BookingService(TicketDb db, TimeProvider clock)
{
    public async Task<SeatView[]> Seats(long eventId, CancellationToken ct)
    {
        if (!await db.Events.AnyAsync(e => e.Id == eventId, ct)) throw new BookingException(404, "Event not found.");
        var now = clock.GetUtcNow();
        return await db.Seats.AsNoTracking().Where(s => s.EventId == eventId).OrderBy(s => s.Label)
            .Select(s => new SeatView(s.Label, s.PriceCents, s.OrderId != null ? "SOLD" :
                s.Hold != null && s.Hold.Status == "ACTIVE" && s.Hold.ExpiresAt > now ? "HELD" : "AVAILABLE"))
            .ToArrayAsync(ct);
    }

    public async Task<HoldView> Reserve(HoldRequest request, CancellationToken ct)
    {
        var labels = BookingRules.Validate(request.Seats);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockEvent(request.EventId, ct);
        var now = clock.GetUtcNow();
        await ExpireHolds(request.EventId, now, ct);
        var seats = await db.Seats.Where(s => s.EventId == request.EventId && labels.Contains(s.Label)).ToListAsync(ct);
        if (seats.Count != labels.Length || seats.Any(s => s.HoldId != null || s.OrderId != null))
            throw new BookingException(409, "One or more seats are no longer available.");
        var hold = new Hold { Id = Guid.NewGuid(), EventId = request.EventId, ExpiresAt = now.AddMinutes(5) };
        db.Holds.Add(hold);
        foreach (var seat in seats) seat.HoldId = hold.Id;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(hold.Id, hold.EventId, labels, seats.Sum(s => s.PriceCents), hold.ExpiresAt);
    }

    public async Task<OrderView> Checkout(Guid id, CancellationToken ct)
    {
        var eventId = await EventForHold(id, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockEvent(eventId, ct);
        // A repeated checkout returns the original order, even after the hold expires.
        var existing = await db.Orders.AsNoTracking().SingleOrDefaultAsync(o => o.HoldId == id, ct);
        if (existing != null)
        {
            var previous = await OrderViewFor(existing, ct);
            await tx.CommitAsync(ct);
            return previous;
        }
        var hold = await db.Holds.SingleAsync(h => h.Id == id, ct);
        var now = clock.GetUtcNow();
        if (!BookingRules.IsActive(hold.Status, hold.ExpiresAt, now))
            throw new BookingException(409, "This reservation has expired or was released.");
        var seats = await db.Seats.Where(s => s.HoldId == id).ToListAsync(ct);
        if (seats.Count == 0) throw new BookingException(409, "Reservation has no seats.");
        var order = new TicketOrder { Id = Guid.NewGuid(), HoldId = id, EventId = eventId, TotalCents = seats.Sum(s => s.PriceCents), CreatedAt = now };
        db.Orders.Add(order);
        foreach (var seat in seats)
        {
            db.OrderSeats.Add(new OrderSeat { OrderId = order.Id, Label = seat.Label, PriceCents = seat.PriceCents });
            seat.HoldId = null;
            seat.OrderId = order.Id;
        }
        hold.Status = "BOOKED";
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return new(order.Id, eventId, seats.Select(s => s.Label).Order().ToArray(), order.TotalCents, now);
    }

    public async Task<long> Release(Guid id, CancellationToken ct)
    {
        var eventId = await EventForHold(id, ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await LockEvent(eventId, ct);
        var hold = await db.Holds.SingleAsync(h => h.Id == id, ct);
        if (hold.Status == "BOOKED") throw new BookingException(409, "This reservation is already booked.");
        if (hold.Status == "ACTIVE")
        {
            await db.Seats.Where(s => s.HoldId == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.HoldId, (Guid?)null), ct);
            hold.Status = hold.ExpiresAt <= clock.GetUtcNow() ? "EXPIRED" : "RELEASED";
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return eventId;
    }

    private async Task<long> EventForHold(Guid id, CancellationToken ct) =>
        await db.Holds.Where(h => h.Id == id).Select(h => (long?)h.EventId).SingleOrDefaultAsync(ct)
        ?? throw new BookingException(404, "Reservation not found.");

    private async Task LockEvent(long id, CancellationToken ct)
    {
        // Serialize inventory changes within one event, not across the whole catalog.
        var rows = await db.Events.FromSqlInterpolated($"SELECT * FROM events WHERE \"Id\" = {id} FOR UPDATE").AsNoTracking().ToListAsync(ct);
        if (rows.Count == 0) throw new BookingException(404, "Event not found.");
    }

    private async Task ExpireHolds(long eventId, DateTimeOffset now, CancellationToken ct)
    {
        var expired = db.Holds.Where(h => h.EventId == eventId && h.Status == "ACTIVE" && h.ExpiresAt <= now);
        await db.Seats.Where(s => s.HoldId != null && expired.Select(h => h.Id).Contains(s.HoldId.Value))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.HoldId, (Guid?)null), ct);
        await expired.ExecuteUpdateAsync(h => h.SetProperty(x => x.Status, "EXPIRED"), ct);
    }

    private async Task<OrderView> OrderViewFor(TicketOrder order, CancellationToken ct) => new(order.Id, order.EventId,
        await db.OrderSeats.Where(s => s.OrderId == order.Id).OrderBy(s => s.Label).Select(s => s.Label).ToArrayAsync(ct),
        order.TotalCents, order.CreatedAt);
}
