using CampusResourceBooking.Api.Context;
using CampusResourceBooking.Api.Data;
using CampusResourceBooking.Api.Models;
using CampusResourceBooking.Api.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// DbContext (needs ConnectionStrings:DefaultConnection in appsettings.json)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Controllers (enums are written/read as text: "Pending", "Approved"...)
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Consistent JSON error bodies (ProblemDetails) for exceptions and empty 401/403/404 responses
builder.Services.AddProblemDetails();

// OpenAPI
builder.Services.AddOpenApi();
builder.Services.AddOpenApi("internal");

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Authentication (JWT)
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    // Keep claim names exactly as written in the token ("role", "email", "name"...)
    options.MapInboundClaims = false;
    options.TokenValidationParameters = JwtSettings.CreateValidationParameters(builder.Configuration);
});

builder.Services.AddAuthorization();

// Identity: the API owns the user accounts, passwords and roles (Member / Admin)
builder.Services.AddCampusIdentity();

// Dependency injection
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IResourceService, ResourceService>();
builder.Services.AddScoped<IBookingService, BookingService>();

var app = builder.Build();

// Fail fast, with a clear message, if the signing key was not provided (it is no longer in appsettings.json)
var jwtKey = app.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key is missing or shorter than 32 characters. In development run: " +
        "dotnet user-secrets set \"Jwt:Key\" \"<random 32+ character string>\" --project CampusResourceBooking.Api. " +
        "In containers or Azure set the environment variable Jwt__Key (from Key Vault).");
}

// Apply migrations, create the roles/demo accounts, then seed resources + sample bookings
// (all safe to run on every startup)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    if (!context.Database.GetMigrations().Any())
    {
        throw new InvalidOperationException(
            "No EF Core migrations found. Create the first one with: " +
            "dotnet ef migrations add InitialCreate --project CampusResourceBooking.Api");
    }

    await context.Database.MigrateAsync();
    await IdentitySeeder.SeedAsync(scope.ServiceProvider, app.Configuration);
    await DbSeeder.SeedAsync(context, DateTime.UtcNow);
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.UseSwagger();
app.UseSwaggerUI();

app.MapOpenApi("/openapi/{documentName}.yaml");

app.Run();

// Lets integration tests reference the entry point later if needed
public partial class Program { }
