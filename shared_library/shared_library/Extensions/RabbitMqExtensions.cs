namespace shared_library.Extensions;

using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using shared_library.RabbitMq.Core;
using shared_library.RabbitMq.Models;

public static class RabbitMqExtensions
{
    public static IConnection GetRabbitMqConnection(this IServiceProvider serviceProvider)
    {
        var connection = serviceProvider.GetService<IConnection>();

        if (connection is null)
        {
            throw new InvalidOperationException("RabbitMQ connection is not configured. Please call 'ConnectRabbitMq' in your service configuration.");
        }
        return connection;
    }

    public static IServiceCollection ConnectRabbitMq(this IServiceCollection services, RabbitMqOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        services.AddSingleton<IConnection>(sp =>
        {
            var factory = new ConnectionFactory
            {
                HostName = options.HostName,
                Port = options.Port > 0 ? options.Port : 5672,
                UserName = options.UserName,
                Password = options.Password
            };

            const int maxRetries = 10;
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    return factory.CreateConnectionAsync().GetAwaiter().GetResult();
                }
                catch (Exception ex) when (attempt < maxRetries)
                {
                    Console.WriteLine($"[RabbitMQ] Waiting for broker to accept connections (attempt {attempt}/{maxRetries}): {ex.Message}");
                    Thread.Sleep(2000);
                }
            }

            return factory.CreateConnectionAsync().GetAwaiter().GetResult();
        });

        return services;
    }

    public static IServiceCollection AddRabbitMq(this IServiceCollection services)
    {
        services.AddSingleton<RabbitMqManager>();
        services.AddSingleton<RabbitMqPublisher>();
        services.AddTransient<RabbitMqConsumer>();

        return services;
    }
}
