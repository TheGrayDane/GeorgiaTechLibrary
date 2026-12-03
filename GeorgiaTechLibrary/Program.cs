using GeorgiaTechLibrary.Extensions;
using GeorgiaTechLibrary.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Configure structured logging
builder.Logging.ClearProviders();

builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
});

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Register application health checks
builder.Services.AddApplicationHealthChecks(builder.Configuration);

var app = builder.Build();

// Register request logging middleware
app.UseMiddleware<RequestLoggingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// Map health check endpoints
app.MapApplicationHealthChecks();


app.Run();
