using Microsoft.EntityFrameworkCore;

namespace StagePass.Api.Data;

internal static class Seed
{
    public static async Task Initialize(TicketDb db)
    {
        // Local demo schema. Use versioned migrations before changing a deployed schema.
        await db.Database.EnsureCreatedAsync();
        var pacific = TimeZoneInfo.FindSystemTimeZoneById("America/Los_Angeles");
        var existing = await db.Events.ToDictionaryAsync(e => e.Id);
        var firstDate = existing.TryGetValue(1, out var first)
            ? TimeZoneInfo.ConvertTime(first.StartsAt, pacific).Date
            : TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, pacific).Date.AddDays(35);

        DateTimeOffset ShowTime(int day, int hour, int minute = 0)
        {
            var local = DateTime.SpecifyKind(firstDate.AddDays(day).AddHours(hour).AddMinutes(minute), DateTimeKind.Unspecified);
            return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(local, pacific));
        }

        var events = new[] {
            Event(1, "Coastal Frequencies", "Music", "Harbor Pavilion", "Long Beach, CA", ShowTime(0, 19, 30), "An evening of indie and electronic music by the waterfront."),
            Event(2, "City Lights Comedy", "Comedy", "The Magnolia Room", "Los Angeles, CA", ShowTime(7, 20), "A late-night lineup of stand-up performers."),
            Event(3, "Pacific Hoops Invitational", "Sports", "Westline Arena", "Anaheim, CA", ShowTime(15, 18, 30), "A showcase game featuring regional basketball teams."),
            Event(4, "A Night at the Orchestra", "Arts", "Civic Concert Hall", "Pasadena, CA", ShowTime(23, 19), "An orchestral program of contemporary and classical favorites."),
            Event(5, "Desert Echoes", "Music", "Canyon Sound Hall", "Palm Springs, CA", ShowTime(28, 20), "Alternative rock and desert-inspired sounds in an intimate setting."),
            Event(6, "After Hours Improv", "Comedy", "The Corner Stage", "Burbank, CA", ShowTime(30, 20, 30), "An improvised comedy show built around audience suggestions."),
            Event(7, "South Bay Volleyball Classic", "Sports", "Shoreline Sports Center", "Torrance, CA", ShowTime(33, 15), "Regional volleyball teams compete in an afternoon exhibition."),
            Event(8, "Scenes from the City", "Arts", "The Lantern Theatre", "Glendale, CA", ShowTime(37, 19, 30), "A collection of short plays exploring life in Southern California."),
            Event(9, "Blue Hour Jazz", "Music", "Juniper Music Room", "Santa Monica, CA", ShowTime(42, 19), "A small ensemble performs jazz standards and original arrangements."),
            Event(10, "The Weekend Mic", "Comedy", "Orange Grove Comedy Club", "Fullerton, CA", ShowTime(44, 20), "A rotating bill of local stand-up comedians."),
            Event(11, "Coastline Futsal Cup", "Sports", "Pacific Court Arena", "Irvine, CA", ShowTime(48, 17), "Fast-paced indoor soccer featuring local clubs."),
            Event(12, "Motion and Light", "Arts", "Willow Performing Arts Center", "Costa Mesa, CA", ShowTime(51, 19, 30), "An evening of contemporary dance and theatrical lighting.")
        };

        // Keep existing event IDs and seats intact so demo bookings survive catalog updates.
        foreach (var item in events)
        {
            if (existing.TryGetValue(item.Id, out var saved))
            {
                if (saved.StartsAt != item.StartsAt) saved.StartsAt = item.StartsAt;
                continue;
            }
            db.Events.Add(item);
            foreach (var row in "ABCDEF")
                for (int number = 1; number <= 8; number++)
                    db.Seats.Add(new Seat { EventId = item.Id, Label = $"{row}{number}", PriceCents = row <= 'B' ? 9500 : row <= 'D' ? 7500 : 5500 });
        }
        await db.SaveChangesAsync();
    }

    private static LiveEvent Event(long id, string title, string category, string venue, string city, DateTimeOffset date, string description) => new() {
        Id = id, Title = title, Category = category, Venue = venue, City = city, StartsAt = date, Description = description
    };
}
