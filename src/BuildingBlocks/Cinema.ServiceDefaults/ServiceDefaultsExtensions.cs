using System.Text;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;

namespace Cinema.ServiceDefaults;

public static class ServiceDefaultsExtensions
{
    public const string HubPathPrefix = "/hubs";

    private const string BearerSchemeId = "Bearer";

    public static WebApplicationBuilder AddServiceDefaults(
        this WebApplicationBuilder builder,
        ServiceDescription service,
        Action<IBusRegistrationConfigurator> configureConsumers)
    {
        var services = builder.Services;
        services.AddSingleton(service);

        services.AddControllers();
        services.AddProblemDetails();
        services.AddHttpContextAccessor();
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ICurrentUserService, HttpContextCurrentUserService>();
        services.AddScoped<AuditStamper>();

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
        });

        AddJwtAuthentication(builder);
        AddSwagger(builder, service);
        AddMessaging(builder, service, configureConsumers);

        return builder;
    }

    public static WebApplication UseServiceDefaults(this WebApplication app)
    {
        var service = app.Services.GetRequiredService<ServiceDescription>();

        app.UseForwardedHeaders();
        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.UseSwagger();
        app.UseSwaggerUI(options => options.DocumentTitle = service.Title);

        app.UseAuthentication();
        app.UseAuthorization();

        app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
        app.MapControllers();

        return app;
    }

    private static void AddJwtAuthentication(WebApplicationBuilder builder)
    {
        builder.Services.AddOptions<JwtOptions>()
            .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
            .Validate(options => Encoding.UTF8.GetByteCount(options.Key) >= 32, "Jwt:Key must be at least 32 bytes long.")
            .ValidateOnStart();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwt) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = jwt.Value.CreateValidationParameters();
                options.Events = new JwtBearerEvents { OnMessageReceived = ReadHubAccessToken };
            });

        builder.Services.AddAuthorization();
    }

    private static Task ReadHubAccessToken(MessageReceivedContext context)
    {
        var token = context.Request.Query["access_token"];
        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(HubPathPrefix))
        {
            context.Token = token;
        }

        return Task.CompletedTask;
    }

    private static void AddSwagger(WebApplicationBuilder builder, ServiceDescription service)
    {
        var xmlPath = Path.Combine(AppContext.BaseDirectory, $"{builder.Environment.ApplicationName}.xml");

        builder.Services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = service.Title,
                Version = "v1",
                Description = service.Description,
            });

            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
            }

            options.AddSecurityDefinition(BearerSchemeId, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the accessToken returned by POST /api/account/login or /api/account/register.",
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = BearerSchemeId },
                }] = Array.Empty<string>(),
            });
        });
    }

    private static void AddMessaging(
        WebApplicationBuilder builder,
        ServiceDescription service,
        Action<IBusRegistrationConfigurator> configureConsumers)
    {
        builder.Services.AddOptions<RabbitMqOptions>().Bind(builder.Configuration.GetSection(RabbitMqOptions.SectionName));

        builder.Services.AddMassTransit(bus =>
        {
            configureConsumers(bus);

            bus.UsingRabbitMq((context, rabbit) =>
            {
                var options = context.GetRequiredService<IOptions<RabbitMqOptions>>().Value;
                rabbit.Host(options.Host, options.VirtualHost, host =>
                {
                    host.Username(options.Username);
                    host.Password(options.Password);
                });

                rabbit.ReceiveEndpoint(service.QueueName, endpoint =>
                {
                    endpoint.PrefetchCount = 1;
                    endpoint.ConcurrentMessageLimit = 1;
                    endpoint.UseMessageRetry(retry => retry.Intervals(200, 1000, 5000));
                    endpoint.ConfigureConsumers(context);
                });
            });
        });

        builder.Services.Configure<MassTransitHostOptions>(options =>
        {
            options.WaitUntilStarted = true;
            options.StartTimeout = TimeSpan.FromMinutes(2);
        });

        builder.Services.AddHostedService<StartupSyncPublisher>();
    }
}
