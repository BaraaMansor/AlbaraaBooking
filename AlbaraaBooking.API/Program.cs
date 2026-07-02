using AlbaraaBooking.API.Bookings;
using AlbaraaBooking.Infrastructure;
using AlbaraaBooking.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

const string FrontendCors = "frontend";

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddScoped<BookingService>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
    options.AddPolicy(FrontendCors, policy => policy
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod()));

var connectionString = builder.Configuration.GetConnectionString("BookingDb")
                       ?? "Data Source=albaraabooking.db";
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

// Create the SQLite database on first run so the app works from a clean checkout,
// and seed a little sample data in development.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    db.Database.EnsureCreated();

    if (app.Environment.IsDevelopment())
        BookingSeeder.SeedDevData(db);
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors(FrontendCors);
app.MapControllers();

app.Run();
