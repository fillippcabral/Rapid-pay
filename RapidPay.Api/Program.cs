using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RapidPay.Domain.Services;
using RapidPay.Infrastructure.Data;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "RapidPay Authorization API",
        Version = "v1",
        Description = "RESTful API for RapidPay payment authorization",
        Contact = new OpenApiContact
        {
            Name = "RapidPay Team",
            Email = ""
        }
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Include XML comments if available
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

builder.Services.AddDbContextFactory<RapidPayDbContext>(options =>
    options.UseInMemoryDatabase("RapidPayDb")
           .EnableSensitiveDataLogging(builder.Environment.IsDevelopment())
           .EnableDetailedErrors(builder.Environment.IsDevelopment()));

var jwtSecretKey = builder.Configuration["Jwt:SecretKey"] ?? "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLongForHS256!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "RapidPayApi";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "RapidPayClient";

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
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecretKey)),
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

builder.Services.AddScoped<CardService>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddSingleton<JwtService>();

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var contextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<RapidPayDbContext>>();
    using var context = contextFactory.CreateDbContext();

    context.Database.EnsureCreated();

    Console.WriteLine("✓ Database initialized");
    Console.WriteLine("✓ Default user created - Username: admin, Password: admin123");
}

var ufeInstance = UniversalFeesExchange.Instance;
Console.WriteLine($"✓ UFE initialized with fee: {ufeInstance.GetCurrentFee():F4}");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "RapidPay API v1");
        options.RoutePrefix = string.Empty; 
    });
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Display startup information
Console.WriteLine("\n" + new string('=', 80));
Console.WriteLine("🚀 RapidPay Authorization API is running!");
Console.WriteLine(new string('=', 80));
Console.WriteLine($"Environment: {app.Environment.EnvironmentName}");
Console.WriteLine($"Swagger UI: {(app.Environment.IsDevelopment() ? "https://localhost:7092" : "Not available in production")}");
Console.WriteLine("\n📋 Available Endpoints:");
Console.WriteLine("  POST   /api/auth/login          - Authenticate and get JWT token");
Console.WriteLine("  POST   /api/auth/register       - Register a new user");
Console.WriteLine("  POST   /api/cards               - Create a new card (requires JWT)");
Console.WriteLine("  POST   /api/cards/pay           - Process a payment (requires JWT)");
Console.WriteLine("  GET    /api/cards/{number}/balance - Get card balance (requires JWT)");
Console.WriteLine("  GET    /api/cards/{number}/details - Get card details (requires JWT)");
Console.WriteLine("  GET    /api/fees/current        - Get current fee (requires JWT)");
Console.WriteLine("  GET    /api/fees/history        - Get fee history (requires JWT)");
Console.WriteLine("  POST   /api/fees/force-update   - Force fee update (requires JWT)");
Console.WriteLine(new string('=', 80) + "\n");

app.Run();