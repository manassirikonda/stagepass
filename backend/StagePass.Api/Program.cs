using System.Threading.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using StagePass.Api.Booking;
using StagePass.Api.Catalog;
using StagePass.Api.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<TicketDb>(options => options.UseNpgsql(builder.Configuration.GetConnectionString("Postgres") ?? throw new InvalidOperationException("Postgres connection missing")));
builder.Services.AddStackExchangeRedisCache(options => {
    options.Configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379,abortConnect=false";
    options.InstanceName = "stagepass:";
});
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<CatalogService>();
builder.Services.AddSignalR();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.WithOrigins("http://localhost:3000", "http://127.0.0.1:3000").AllowAnyHeader().AllowAnyMethod().AllowCredentials()));
builder.Services.AddRateLimiter(options => {
    options.RejectionStatusCode = 429;
    options.AddPolicy("booking", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new FixedWindowRateLimiterOptions { PermitLimit = 60, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
var app = builder.Build();
app.Use(async (context, next) => {
    try { await next(context); }
    catch (BookingException ex) when (!context.Response.HasStarted)
    {
        context.Response.StatusCode = ex.Status;
        await context.Response.WriteAsJsonAsync(new { message = ex.Message });
    }
});
app.UseCors();
app.UseRateLimiter();
await using (var scope = app.Services.CreateAsyncScope())
    await Seed.Initialize(scope.ServiceProvider.GetRequiredService<TicketDb>());

app.MapGet("/health", async (TicketDb db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct) ? Results.Ok(new { status = "UP" }) : Results.StatusCode(503));
var api = app.MapGroup("/api");
api.MapGet("/events", (CatalogService catalog, CancellationToken ct) => catalog.Events(ct));
api.MapGet("/events/{id:long}/seats", (long id, BookingService booking, CancellationToken ct) => booking.Seats(id, ct));
api.MapGet("/summary", (CatalogService catalog, CancellationToken ct) => catalog.Summary(ct));
api.MapPost("/holds", async (HoldRequest request, BookingService booking, IHubContext<InventoryHub> hub, ILogger<InventoryHub> log, CancellationToken ct) => {
    var result = await booking.Reserve(request, ct);
    await Notify(hub, log, result.EventId);
    return Results.Json(result, statusCode: 201);
}).RequireRateLimiting("booking");
api.MapPost("/holds/{id:guid}/checkout", async (Guid id, BookingService booking, IHubContext<InventoryHub> hub, ILogger<InventoryHub> log, CancellationToken ct) => {
    var result = await booking.Checkout(id, ct);
    await Notify(hub, log, result.EventId);
    return Results.Ok(result);
}).RequireRateLimiting("booking");
api.MapDelete("/holds/{id:guid}", async (Guid id, BookingService booking, IHubContext<InventoryHub> hub, ILogger<InventoryHub> log, CancellationToken ct) => {
    var eventId = await booking.Release(id, ct);
    await Notify(hub, log, eventId);
    return Results.NoContent();
}).RequireRateLimiting("booking");
app.MapHub<InventoryHub>("/hubs/inventory");
app.Run();

static async Task Notify(IHubContext<InventoryHub> hub, ILogger<InventoryHub> log, long eventId)
{
    // Notifications are best effort; a failed broadcast must not undo a committed booking.
    try { await hub.Clients.All.SendAsync("InventoryChanged", eventId); }
    catch (Exception ex) { log.LogWarning(ex, "Inventory notification failed for event {EventId}", eventId); }
}

public sealed class InventoryHub : Hub { }
