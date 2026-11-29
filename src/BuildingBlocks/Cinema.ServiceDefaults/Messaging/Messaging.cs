using Cinema.Contracts;
using MassTransit;
using Microsoft.Extensions.Hosting;

namespace Cinema.ServiceDefaults;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";

    public string VirtualHost { get; set; } = "/";

    public string Username { get; set; } = "guest";

    public string Password { get; set; } = "guest";
}

public sealed class ServiceDescription
{
    public required string Name { get; init; }

    public required string Title { get; init; }

    public required string Description { get; init; }

    public string QueueName => $"cinema-{Name}";
}

internal sealed class StartupSyncPublisher(IBus bus, ServiceDescription service) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) =>
        bus.Publish(new SyncRequested(service.Name), cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
