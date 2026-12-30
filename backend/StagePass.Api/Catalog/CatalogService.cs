using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using StagePass.Api.Data;

namespace StagePass.Api.Catalog;

public record EventView(long Id, string Title, string Category, string Venue, string City, DateTimeOffset StartsAt, string Description, int FromCents);
public record SummaryView(long EventId, string Title, int Capacity, int Sold, long RevenueCents);

public sealed class CatalogService(TicketDb db, IDistributedCache cache, ILogger<CatalogService> logger)
{
    private const string Key = "events:v2";
    public async Task<EventView[]> Events(CancellationToken ct)
    {
        try
        {
            var json = await cache.GetStringAsync(Key, ct);
            if (json != null && JsonSerializer.Deserialize<EventView[]>(json) is { } cached) return cached;
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "Catalog cache read failed"); }
        var events = await db.Events.AsNoTracking().OrderBy(e => e.StartsAt)
            .Select(e => new EventView(e.Id, e.Title, e.Category, e.Venue, e.City, e.StartsAt, e.Description,
                db.Seats.Where(s => s.EventId == e.Id).Min(s => s.PriceCents))).ToArrayAsync(ct);
        try
        {
            await cache.SetStringAsync(Key, JsonSerializer.Serialize(events), new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2) }, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException) { logger.LogWarning(ex, "Catalog cache write failed"); }
        return events;
    }

    public Task<SummaryView[]> Summary(CancellationToken ct) => db.Events.AsNoTracking().OrderBy(e => e.Id)
        .Select(e => new SummaryView(e.Id, e.Title, db.Seats.Count(s => s.EventId == e.Id),
            db.Seats.Count(s => s.EventId == e.Id && s.OrderId != null),
            db.Orders.Where(o => o.EventId == e.Id).Sum(o => (long)o.TotalCents))).ToArrayAsync(ct);
}
