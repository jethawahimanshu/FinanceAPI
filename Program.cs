using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using FinanceAPI.Data;
using FinanceAPI.Models;
using FinanceAPI.Services;
using FinanceAPI.Events;
using FinanceAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Register DbContext with Postgres
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString)
);

// Register HttpContextAccessor (for accessing HttpContext in services)
builder.Services.AddHttpContextAccessor();

// Register OrderService as Scoped
builder.Services.AddScoped<OrderService>();

// Register Identity framework
builder.Services.AddIdentity<User, IdentityRole<int>>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// Register JWT authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = jwtSettings["SecretKey"] ?? throw new InvalidOperationException("JWT SecretKey not found in configuration");
var issuer = jwtSettings["Issuer"] ?? throw new InvalidOperationException("JWT Issuer not found in configuration");
var audience = jwtSettings["Audience"] ?? throw new InvalidOperationException("JWT Audience not found in configuration");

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
        ValidIssuer = issuer,
        ValidAudience = audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey))
    };
});

// Register Authorization
builder.Services.AddAuthorization();

// Register AuthService
builder.Services.AddScoped<IAuthService, AuthService>();

// Register token service
builder.Services.AddSingleton<ITokenService, TokenService>();

// Register Kafka producer (scoped - one per HTTP request)
builder.Services.AddScoped<IKafkaProducer, KafkaProducer>();

// Register Kafka consumer as background service (runs for app lifetime)
builder.Services.AddHostedService<OrderEventConsumer>();

// Register controllers
builder.Services.AddControllers();

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

// Add Correlation ID middleware (early in pipeline, before other middleware)
app.UseCorrelationId();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else{
app.UseHttpsRedirection();
}

// Add authentication and authorization middleware
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
