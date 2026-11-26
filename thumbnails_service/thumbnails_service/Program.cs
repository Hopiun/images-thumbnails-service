using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using shared_library.Extensions;
using shared_library.HealthChecks;
using shared_library.RabbitMq.Models;
using thumbnails_service.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

var rabbitMqOptions = builder.Configuration.GetSection("RabbitMq").Get<RabbitMqOptions>()!;

builder.Services.ConnectRabbitMq(rabbitMqOptions);
builder.Services.AddRabbitMq();

builder.Services.AddSingleton<IThumbnailService, ThumbnailService>();
builder.Services.AddHostedService<ThumbnailBackgroundService>();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddSingleton<BackgroundServiceHealthCheck>();

builder.Services.AddHealthChecks()
    .AddRabbitMQ(RabbitMqExtensions.GetRabbitMqConnection, tags: new[] { "ready" })
    .AddCheck<BackgroundServiceHealthCheck>("background_service", tags: new[] { "ready" });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();
app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    service = "thumbnails_service",
    status = "running",
    timestamp = DateTime.UtcNow
}));

app.MapHealthChecks("health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.Run();
