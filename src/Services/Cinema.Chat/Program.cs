using Cinema.Chat.Consumers;
using Cinema.Chat.Data;
using Cinema.Chat.Hubs;
using Cinema.Chat.Services;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults(
    new ServiceDescription
    {
        Name = "chat",
        Title = "Cinema 101 Chat service",
        Description = "Owns the movie chats: messages, private messages and attached files, with live updates through the "
            + "SignalR hub at " + ChatHub.Path + ". Keeps copies of the movies and users from the Movies and Identity "
            + "services' events, re-checks every sender's current role and lock there, removes a movie's or user's "
            + "messages when they are deleted, and publishes UserMessageCountChanged.",
    },
    bus =>
    {
        bus.AddConsumer<MovieChangedConsumer>();
        bus.AddConsumer<MovieDeletedConsumer>();
        bus.AddConsumer<UserChangedConsumer>();
        bus.AddConsumer<UserDeletedConsumer>();
        bus.AddConsumer<SyncRequestedConsumer>();
    });

builder.Services.AddSqlServerDbContext<ChatDbContext>();

builder.Services.AddScoped<HubCallerUser>();
builder.Services.AddScoped<ICurrentUserService, HubAwareCurrentUserService>();
builder.Services.AddSignalR(options => options.AddFilter<CurrentUserHubFilter>());
builder.Services.AddSingleton<IUserIdProvider, SubjectUserIdProvider>();
builder.Services.AddSingleton<IChatNotifier, SignalRChatNotifier>();
builder.Services.AddScoped<IChatService, ChatService>();

var app = builder.Build();

await app.InitializeDatabaseAsync<ChatDbContext>();

app.UseServiceDefaults();
app.MapHub<ChatHub>(ChatHub.Path);

app.Run();
