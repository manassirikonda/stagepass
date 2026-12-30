using Microsoft.EntityFrameworkCore;

namespace StagePass.Api.Data;

public sealed class TicketDb(DbContextOptions<TicketDb> options) : DbContext(options)
{
    public DbSet<LiveEvent> Events => Set<LiveEvent>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Hold> Holds => Set<Hold>();
    public DbSet<TicketOrder> Orders => Set<TicketOrder>();
    public DbSet<OrderSeat> OrderSeats => Set<OrderSeat>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<LiveEvent>().ToTable("events");
        model.Entity<LiveEvent>().Property(x => x.Id).ValueGeneratedNever();
        model.Entity<Hold>().ToTable("holds", t => t.HasCheckConstraint("hold_status", "\"Status\" IN ('ACTIVE','BOOKED','EXPIRED','RELEASED')"));
        model.Entity<Hold>().HasOne<LiveEvent>().WithMany().HasForeignKey(x => x.EventId);
        model.Entity<Hold>().HasIndex(x => new { x.EventId, x.Status, x.ExpiresAt });
        model.Entity<TicketOrder>().ToTable("orders");
        model.Entity<TicketOrder>().HasIndex(x => x.HoldId).IsUnique();
        model.Entity<TicketOrder>().HasOne<Hold>().WithMany().HasForeignKey(x => x.HoldId);
        model.Entity<TicketOrder>().HasOne<LiveEvent>().WithMany().HasForeignKey(x => x.EventId);
        model.Entity<Seat>().ToTable("seats", t => {
            t.HasCheckConstraint("seat_owner", "\"HoldId\" IS NULL OR \"OrderId\" IS NULL");
            t.HasCheckConstraint("seat_price", "\"PriceCents\" > 0");
        });
        model.Entity<Seat>().HasKey(x => new { x.EventId, x.Label });
        model.Entity<Seat>().HasOne<LiveEvent>().WithMany().HasForeignKey(x => x.EventId);
        model.Entity<Seat>().HasOne(x => x.Hold).WithMany().HasForeignKey(x => x.HoldId);
        model.Entity<Seat>().HasOne<TicketOrder>().WithMany().HasForeignKey(x => x.OrderId);
        model.Entity<OrderSeat>().ToTable("order_seats");
        model.Entity<OrderSeat>().HasKey(x => new { x.OrderId, x.Label });
        model.Entity<OrderSeat>().HasOne<TicketOrder>().WithMany().HasForeignKey(x => x.OrderId);
    }
}

public sealed class LiveEvent
{
    public long Id { get; set; }
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public string Venue { get; set; } = "";
    public string City { get; set; } = "";
    public DateTimeOffset StartsAt { get; set; }
    public string Description { get; set; } = "";
}

public sealed class Seat
{
    public long EventId { get; set; }
    public string Label { get; set; } = "";
    public int PriceCents { get; set; }
    public Guid? HoldId { get; set; }
    public Hold? Hold { get; set; }
    public Guid? OrderId { get; set; }
}

public sealed class Hold
{
    public Guid Id { get; set; }
    public long EventId { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public sealed class TicketOrder
{
    public Guid Id { get; set; }
    public Guid HoldId { get; set; }
    public long EventId { get; set; }
    public int TotalCents { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed class OrderSeat
{
    public Guid OrderId { get; set; }
    public string Label { get; set; } = "";
    public int PriceCents { get; set; }
}
