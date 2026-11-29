using Cinema.Cast.Consumers;
using Cinema.Cast.Data;
using Cinema.Cast.Services;
using Cinema.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults(
    new ServiceDescription
    {
        Name = "cast",
        Title = "Cinema 101 Cast service",
        Description = "Owns the roles that link actors to movies. Keeps copies of the movies and actors from the Movies and "
            + "Actors services' events, removes roles when their movie or actor is deleted, and publishes RoleChanged "
            + "(with the movie's and actor's names) and RoleDeleted.",
    },
    bus =>
    {
        bus.AddConsumer<MovieChangedConsumer>();
        bus.AddConsumer<MovieDeletedConsumer>();
        bus.AddConsumer<ActorChangedConsumer>();
        bus.AddConsumer<ActorDeletedConsumer>();
        bus.AddConsumer<SyncRequestedConsumer>();
    });

builder.Services.AddSqlServerDbContext<CastDbContext>();
builder.Services.AddScoped<IRoleService, RoleService>();

var app = builder.Build();

await app.InitializeDatabaseAsync<CastDbContext>(CastSeeder.SeedAsync);

app.UseServiceDefaults();

app.Run();
