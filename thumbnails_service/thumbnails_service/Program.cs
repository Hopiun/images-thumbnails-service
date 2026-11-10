using shared_library.Extensions;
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

app.Run();
