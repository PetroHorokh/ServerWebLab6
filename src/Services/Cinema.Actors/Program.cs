using Cinema.Actors.Consumers;
using Cinema.Actors.Data;
using Cinema.Actors.Services;
using Cinema.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults(
    new ServiceDescription
    {
        Name = "actors",
        Title = "Cinema 101 Actors service",
        Description = "Owns the actors. Keeps a copy of each actor's movies, received from the Cast service as RoleChanged and "
            + "RoleDeleted events, and publishes ActorChanged and ActorDeleted.",
    },
    bus =>
    {
        bus.AddConsumer<RoleChangedConsumer>();
        bus.AddConsumer<RoleDeletedConsumer>();
        bus.AddConsumer<SyncRequestedConsumer>();
    });

builder.Services.AddSqlServerDbContext<ActorsDbContext>();
builder.Services.AddScoped<IActorService, ActorService>();

var app = builder.Build();

await app.InitializeDatabaseAsync<ActorsDbContext>(ActorSeeder.SeedAsync);

app.UseServiceDefaults();

app.Run();
