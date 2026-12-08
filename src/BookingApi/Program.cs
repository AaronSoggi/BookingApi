using System.Text.Json.Serialization;
using BookingApi.Data;
using BookingApi.Infrastructure;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();
builder.Services.AddBookingApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

// The front end lives in wwwroot and is served by the API itself, so no CORS setup is needed.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRateLimiter();

// API docs are left on in every environment because this is a public demo.
app.MapOpenApi();
app.UseSwaggerUI(o =>
{
    o.SwaggerEndpoint("/openapi/v1.json", "Booking API v1");
    o.RoutePrefix = "swagger";
});

app.MapControllers();
app.MapHealthChecks("/health");

await InitialiseDatabaseAsync(app);

app.Run();

static async Task InitialiseDatabaseAsync(WebApplication app)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

    if (BookingApiServiceCollectionExtensions.IsSqlite(app.Configuration) || !db.Database.GetMigrations().Any())
    {
        // SQLite (local dev and tests) builds the schema straight from the model.
        await db.Database.EnsureCreatedAsync();
    }
    else
    {
        await db.Database.MigrateAsync();
    }
}

// Lets the integration tests start the app with WebApplicationFactory<Program>.
public partial class Program { }
