using Cinema.Identity;
using Cinema.Identity.Consumers;
using Cinema.Identity.Data;
using Cinema.Identity.Services;
using Cinema.ServiceDefaults;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults(
    new ServiceDescription
    {
        Name = "identity",
        Title = "Cinema 101 Identity service",
        Description = "Owns the user accounts: registration, sign-in with JWT access tokens and user management for admins. "
            + "Publishes UserChanged and UserDeleted, and stores each user's chat message count from the Chat service's "
            + "UserMessageCountChanged events.",
    },
    bus =>
    {
        bus.AddConsumer<UserMessageCountChangedConsumer>();
        bus.AddConsumer<SyncRequestedConsumer>();
    });

builder.Services.AddSqlServerDbContext<IdentityDb>();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = UserConstraints.PasswordMinLength;
        options.SignIn.RequireConfirmedAccount = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddRoles<IdentityRole<Guid>>()
    .AddEntityFrameworkStores<IdentityDb>()
    .AddSignInManager();

builder.Services.AddOptions<DefaultAdminOptions>()
    .Bind(builder.Configuration.GetSection(DefaultAdminOptions.SectionName))
    .Validate(options => options.Email.Length > 0 && options.Password.Length > 0, "DefaultAdmin:Email and DefaultAdmin:Password are required.")
    .ValidateOnStart();

builder.Services.AddScoped<UserDirectory>();
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IUserService, UserService>();

var app = builder.Build();

await app.InitializeDatabaseAsync<IdentityDb>(IdentitySeeder.SeedAsync);

app.UseServiceDefaults();

app.Run();
