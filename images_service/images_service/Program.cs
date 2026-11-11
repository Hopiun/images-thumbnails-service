using images_service;
using images_service.Data;
using images_service.Services;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using shared_library.Extensions;
using shared_library.RabbitMq.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.Request | HttpLoggingFields.Response | HttpLoggingFields.Duration;
});

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration["ConnectionStrings:Default"]).UseSnakeCaseNamingConvention());

builder.Services.AddOptions<StorageOptions>()
    .BindConfiguration(StorageOptions.Section)
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

var rabbitMqOptions = builder.Configuration.GetSection("RabbitMq").Get<RabbitMqOptions>()!;

builder.Services.ConnectRabbitMq(rabbitMqOptions);
builder.Services.AddRabbitMq();

builder.Services.AddSingleton<ThumbnailServiceClient>();
builder.Services.AddSingleton<IThumbnailServiceClient>(sp => sp.GetRequiredService<ThumbnailServiceClient>());

builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddHostedService<ImagesBackgroundService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

var app = builder.Build();

app.UseHttpLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    app.MapScalarApiReference(options =>
    {
        options.WithTitle("images_service API").WithDefaultHttpClient(ScalarTarget.CSharp, ScalarClient.HttpClient);
    });

    app.MapGet("/", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();
}

app.UseExceptionHandler();
app.UseAuthorization();
app.MapControllers();

using var scope = app.Services.CreateScope();
var context = scope.ServiceProvider.GetService<AppDbContext>();
SeedData.SeedThumbnailFormats(context!);

app.Run();
