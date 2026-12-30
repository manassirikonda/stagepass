using Microsoft.EntityFrameworkCore;

namespace StagePass.Api.Data;

internal static class Seed
{
    public static async Task Initialize(TicketDb db)
    {
        // Local demo schema. Use versioned migrations before changing a deployed schema.
        await db.Database.EnsureCreatedAsync();
        if (await db.Events.AnyAsync()) return;
        var today = DateTimeOffset.UtcNow;
        var events = new[] {
            Event(1, "Coastal Frequencies", "Music", "Harbor Pavilion", "Long Beach, CA", today.AddDays(35), "An evening of indie and electronic music by the waterfront."),
            Event(2, "City Lights Comedy", "Comedy", "The Magnolia Room", "Los Angeles, CA", today.AddDays(42), "A late-night lineup of stand-up performers."),
            Event(3, "Pacific Hoops Invitational", "Sports", "Westline Arena", "Anaheim, CA", today.AddDays(50), "A showcase game featuring regional basketball teams."),
            Event(4, "A Night at the Orchestra", "Arts", "Civic Concert Hall", "Pasadena, CA", today.AddDays(58), "An orchestral program of contemporary and classical favorites.")
        };
        db.Events.AddRange(events);
        foreach (var item in events)
            foreach (var row in "ABCDEF")
                for (int number = 1; number <= 8; number++)
                    db.Seats.Add(new Seat { EventId = item.Id, Label = $"{row}{number}", PriceCents = row <= 'B' ? 9500 : row <= 'D' ? 7500 : 5500 });
        await db.SaveChangesAsync();
    }

    private static LiveEvent Event(long id, string title, string category, string venue, string city, DateTimeOffset date, string description) => new() {
        Id = id, Title = title, Category = category, Venue = venue, City = city, StartsAt = date, Description = description
    };
}
