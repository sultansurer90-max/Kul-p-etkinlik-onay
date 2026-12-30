using System.Text;
using System.Text.Json.Serialization;
using ClubEventApproval.Api.Data;
using ClubEventApproval.Api.Hubs;
using ClubEventApproval.Api.Middleware;
using ClubEventApproval.Api.Repositories;
using ClubEventApproval.Api.Services;
using ClubEventApproval.Api.Validators;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Serilog yapılandırılmış loglama (Konsol + Günlük dönen dosya)
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File(
            path: "logs/club-event-api-.log",
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 7));

    // PostgreSQL + EF Core
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("DefaultConnection bağlantı dizesi tanımlanmamış.");

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));

    // Generic Repository & Servis Katmanı DI
    builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(EfGenericRepository<>));
    builder.Services.AddScoped<ITokenService, TokenService>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IEventApplicationService, EventApplicationService>();

    // FluentValidation
    builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

    // Controllers + Enum string serileştirme
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
        {
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

    // SignalR (Enum string desteği ile)
    builder.Services.AddSignalR()
        .AddJsonProtocol(options =>
        {
            options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

    // JWT Kimlik Doğrulama (+ SignalR query string token desteği)
    var jwtSection = builder.Configuration.GetSection("Jwt");
    var jwtKey = jwtSection["Key"] ?? throw new InvalidOperationException("Jwt:Key yapılandırması eksik.");
    var jwtIssuer = jwtSection["Issuer"] ?? "ClubEventApproval.Api";
    var jwtAudience = jwtSection["Audience"] ?? "ClubEventApproval.Web";

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

    builder.Services.AddAuthorization();

    // CORS (React Vite dev server & Docker Nginx)
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? ["http://localhost:5173", "http://localhost:3000", "http://localhost:8080"];

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("WebClient", policy =>
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
    });

    // OpenAPI + Scalar
    builder.Services.AddOpenApi();

    // Sağlık kontrolü
    builder.Services.AddHealthChecks();

    var app = builder.Build();

    // Özel Middleware sırası: önce request loglama, sonra merkezi hata yönetimi, sonra süre ölçümü
    app.UseSerilogRequestLogging();
    app.UseMiddleware<GlobalExceptionMiddleware>();
    app.UseMiddleware<RequestTimingMiddleware>();

    // Scalar dokümantasyonu (hem Development hem Docker demosunda erişilebilir)
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("KulüpEtkinlik API — Üniversite Öğrenci Kulübü Etkinlik Onay Sistemi");
        options.WithTheme(ScalarTheme.BluePlanet);
    });

    app.UseCors("WebClient");

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllers();
    app.MapHub<EventApprovalHub>("/hubs/events");
    app.MapHealthChecks("/health");

    // Veritabanı Migration + Seed verileri (Docker başlangıcında PostgreSQL hazır olana kadar retry)
    await ApplyMigrationsAndSeedAsync(app);

    Log.Information("ClubEventApproval API başarıyla başlatıldı.");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Uygulama başlatılırken kritik bir hata oluştu.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

static async Task ApplyMigrationsAndSeedAsync(WebApplication app)
{
    const int maxRetries = 10;
    for (var attempt = 1; attempt <= maxRetries; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

            await db.Database.MigrateAsync();
            await DbInitializer.SeedAsync(db, logger);
            return;
        }
        catch (Exception ex) when (attempt < maxRetries)
        {
            Log.Warning(ex, "Veritabanı henüz hazır değil (deneme {Attempt}/{Max}). 3 sn sonra tekrar denenecek...", attempt, maxRetries);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
    }
}
