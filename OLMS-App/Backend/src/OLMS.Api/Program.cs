using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using OLMS.Api.Common.Middleware;
using OLMS.Api.Common.Models;
using OLMS.Api.Common.Security;
using OLMS.Api.Data;
using OLMS.Api.Data.Seed;
using OLMS.Api.Domain.Entities;
using OLMS.Api.Modules.Administration;
using OLMS.Api.Modules.Borrowing;
using OLMS.Api.Modules.Catalog;
using OLMS.Api.Modules.Fines;
using OLMS.Api.Modules.Membership;
using OLMS.Api.Modules.Reservations;

var builder = WebApplication.CreateBuilder(args);

// 1. Database (SQL Server + EF Core)
builder.Services.AddDbContext<OlmsDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// 2. Security & Auth (JWT Bearer with 30-min sliding inactivity timeout)
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || jwtKey.Length < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must be set via environment variable (Jwt__Key) or appsettings.Development.json (minimum 32 characters).");
}

builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "NorthgateOLMS",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "NorthgateOLMS.Client",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// 3. Modular Services (NFR-18)
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IMembershipService, MembershipService>();
builder.Services.AddScoped<IBorrowingService, BorrowingService>();
builder.Services.AddScoped<IReservationService, ReservationService>();
builder.Services.AddScoped<IFineService, FineService>();
builder.Services.AddScoped<IAdministrationService, AdministrationService>();
builder.Services.AddHostedService<OverdueFineBackgroundService>();

// 4. Controllers & Consistent Validation Error Responses
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(
                    kvp => kvp.Key,
                    kvp => kvp.Value!.Errors.Select(e => e.ErrorMessage).ToArray());
            var firstError = errors.Values.SelectMany(v => v).FirstOrDefault() ?? "Invalid request data.";
            return new BadRequestObjectResult(new ApiErrorResponse(false, firstError, errors));
        };
    });

// 5. CORS (exposing X-Refreshed-Token for sliding 30-min session)
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? new[] { "http://localhost:3000", "http://localhost:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("X-Refreshed-Token");
    });
});

// 6. Swagger / OpenAPI with JWT Bearer Support
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Northgate Online Library Management System (OLMS) API",
        Version = "v1",
        Description = "ASP.NET Core Web API implementing the OLMS Software Requirements Specification."
    });

    var securityScheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter JWT Bearer token: Bearer {token}",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };

    options.AddSecurityDefinition("Bearer", securityScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { securityScheme, Array.Empty<string>() }
    });
});

var app = builder.Build();

// 7. Apply Migrations & Seed Initial Data on Startup (Relational SQL Server)
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OlmsDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }
    else
    {
        await db.Database.EnsureCreatedAsync();
    }
    await DbSeeder.SeedAsync(db, hasher);
}

// 8. Middleware Pipeline
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection(); // NFR-12
app.UseCors("FrontendPolicy");
app.UseAuthentication();
app.UseMiddleware<SlidingSessionMiddleware>(); // NFR-11
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program { }
