using Cinema.Movies.Consumers;
using Cinema.Movies.Data;
using Cinema.Movies.Services;
using Cinema.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults(
    new ServiceDescription
    {
        Name = "movies",
        Title = "Cinema 101 Movies service",
        Description = "Owns the movies. Keeps a copy of each movie's cast, received from the Cast service as RoleChanged and "
            + "RoleDeleted events, and publishes MovieChanged and MovieDeleted.",
    },
    bus =>
    {
        bus.AddConsumer<RoleChangedConsumer>();
        bus.AddConsumer<RoleDeletedConsumer>();
        bus.AddConsumer<SyncRequestedConsumer>();
    });

builder.Services.AddSqlServerDbContext<MoviesDbContext>();
builder.Services.AddScoped<IMovieService, MovieService>();

var app = builder.Build();

await app.InitializeDatabaseAsync<MoviesDbContext>(MovieSeeder.SeedAsync);

app.UseServiceDefaults();

app.Run();
