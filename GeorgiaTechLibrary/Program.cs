using System.Text;
using GeorgiaTechLibrary.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using GeorgiaTechLibrary.Extensions;
using GeorgiaTechLibrary.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();

builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register application health checks
builder.Services.AddApplicationHealthChecks(builder.Configuration);

var jwt = new JwtSettings();
jwt.Key = builder.Configuration["JwtSettings:Secret"];
int.TryParse(builder.Configuration["JwtSettings:ExpiresMinutes"], out int minnutes);
jwt.ExpiresMinutes = minnutes;
jwt.Audience = builder.Configuration["JwtSettings:Audience"];
jwt.Issuer = builder.Configuration["JwtSettings:Issuer"];

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key));

// ---------- Authentication / Authorization ----------
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = signingKey,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "name"
        };
    });

builder.Services.AddSingleton(jwt);
builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.Configure<RabbitMQOptions>(builder.Configuration.GetSection("RabbitMQ"));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Register request logging middleware
app.UseMiddleware<RequestLoggingMiddleware>();

// Map health check endpoints
app.MapApplicationHealthChecks();

app.Run();
