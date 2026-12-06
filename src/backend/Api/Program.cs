using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Api;
using Api.Authentication;
using Api.Endpoints;
using Api.Endpoints.Authentication;
using Api.Endpoints.Categories;
using Api.Endpoints.Customers;
using Api.Endpoints.Imports;
using Api.Endpoints.Overview;
using Api.Endpoints.Products;
using Api.Endpoints.Sales;
using Api.Endpoints.Stock;
using Api.Endpoints.Stores;
using Api.Endpoints.Users;
using Api.Provisioning;
using Application.Abstractions.Behaviors;
using Application.Authentication;
using Application.Imports;
using Domain.Users;
using FluentValidation;
using Infrastructure;
using Infrastructure.Persistence;
using Mediator;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Net.Http.Headers;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

// Catches failures that happen before the configured Serilog pipeline exists, such as a bad
// connection string or an invalid configuration value.
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // Assigned directly instead of using the reloadable logger overload: WebApplicationFactory runs
    // this file more than once in the same process, and a reloadable logger can only be frozen once.
    Log.Logger = new LoggerConfiguration()
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithEnvironmentName()
        .WriteTo.Console(builder.Environment.IsDevelopment()
            ? new Serilog.Formatting.Display.MessageTemplateTextFormatter(
                "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            : new CompactJsonFormatter())
        .CreateLogger();

    builder.Host.UseSerilog();

    builder.Services.AddMediator(options =>
    {
        options.Assemblies = [typeof(Application.AssemblyReference)];
        options.PipelineBehaviors = [typeof(ValidationBehavior<,>)];
        options.ServiceLifetime = ServiceLifetime.Scoped;
    });
    builder.Services.AddValidatorsFromAssembly(typeof(Application.AssemblyReference).Assembly);
    ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("pt-BR");

    builder.Services.TryAddSingleton(TimeProvider.System);
    builder.Services.AddSingleton<PasswordResetCooldown>();
    builder.Services.Configure<ImportOptions>(builder.Configuration.GetSection(ImportOptions.SectionName));

    builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddScoped<ICurrentStore, HttpCurrentStore>();
    builder.Services.AddOpenApi();

    // Handlers run in registration order until one handles the exception, so the specific one goes
    // first. Both are registered before AddProblemDetails so they can fall back to its writer.
    builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    builder.Services.AddProblemDetails(options =>
    {
        options.CustomizeProblemDetails = context =>
        {
            if (!builder.Environment.IsDevelopment())
                return;

            var exception = context.HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
            if (exception is not null)
                context.ProblemDetails.Extensions["exception"] = exception.ToString();
        };
    });

    builder.Services
        .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            // Keeps claim types as issued ("sub", "email") instead of remapping them to ClaimTypes URIs.
            options.MapInboundClaims = false;

            var signingKeys = builder.Configuration.GetSection("Jwt:SigningKeys").GetChildren()
                .Select(section => new SymmetricSecurityKey(Encoding.UTF8.GetBytes(section["Key"]!)) { KeyId = section["Id"] })
                .ToArray();

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = builder.Configuration["Jwt:Issuer"],
                ValidAudience = builder.Configuration["Jwt:Audience"],
                IssuerSigningKeys = signingKeys,
                // Pinned instead of trusting the token header: HMAC SHA256 is the only algorithm we sign with.
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.Zero,
                RoleClaimType = SessionClaimTypes.Role
            };

            // The access token travels in an HttpOnly cookie, never in the Authorization header.
            options.Events = new JwtBearerEvents
            {
                OnMessageReceived = context =>
                {
                    if (context.Request.Cookies.TryGetValue(AuthCookies.AccessToken, out var token))
                        context.Token = token;

                    return Task.CompletedTask;
                }
            };
        });

    builder.Services.AddAuthorizationBuilder()
        .AddPolicy(AuthorizationPolicies.Administrator, policy => policy.RequireRole(nameof(UserRole.Administrator)));

    builder.Services.ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        // In production the App Service front end is the only way to reach the app, so the
        // headers it adds are trusted without listing its addresses.
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });

    // The SPA is served from its own subdomain, so its calls to the API are cross origin. Only the
    // address in Frontend:BaseUrl may make them with cookies and read the answers.
    var frontendOrigin = Uri.TryCreate(builder.Configuration["Frontend:BaseUrl"], UriKind.Absolute, out var frontendUrl)
        ? frontendUrl.GetLeftPart(UriPartial.Authority)
        : null;

    builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    {
        if (frontendOrigin is not null)
            policy.WithOrigins(frontendOrigin);

        policy
            .AllowCredentials()
            .WithHeaders(HeaderNames.ContentType, CsrfCookie.HeaderName)
            .WithMethods(HttpMethods.Get, HttpMethods.Post, HttpMethods.Put, HttpMethods.Delete)
            .SetPreflightMaxAge(TimeSpan.FromHours(1));
    }));

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        var permitLimit = builder.Configuration.GetValue("RateLimiting:Auth:PermitLimit", 10);
        var windowSeconds = builder.Configuration.GetValue("RateLimiting:Auth:WindowSeconds", 60);

        options.OnRejected = (context, cancellationToken) =>
        {
            var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<Program>>();
            var remoteIp = context.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            logger.RateLimitExceeded(remoteIp, context.HttpContext.Request.Path);
            return ValueTask.CompletedTask;
        };

        // In memory, which is correct for the single instance deployment. A second instance would
        // need a shared counter, otherwise each one would allow the full limit.
        options.AddPolicy(AuthenticationEndpoints.AuthRateLimiterPolicy, httpContext => RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permitLimit,
                Window = TimeSpan.FromSeconds(windowSeconds),
                QueueLimit = 0
            }));
    });

    var otlpEndpoint = builder.Configuration["Otel:OtlpEndpoint"];
    if (!string.IsNullOrEmpty(otlpEndpoint))
    {
        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName: "Valenccia.Api"))
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint)))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddEntityFrameworkCoreInstrumentation()
                .AddOtlpExporter(options => options.Endpoint = new Uri(otlpEndpoint)));
    }

    var app = builder.Build();

    // Fine for a single instance. Running several instances would call for applying migrations
    // as a separate deployment step instead of racing them on startup.
    using (var migrationScope = app.Services.CreateScope())
    {
        var dbContext = migrationScope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }

    if (ProvisionStoreCommandLine.IsInvocation(args))
    {
        Environment.ExitCode = await ProvisionStoreCommandLine.RunAsync(app.Services, args);
        return;
    }

    // Runs first so everything after it, HSTS included, sees the scheme and client address the
    // proxy received. Behind the App Service front end every request would otherwise look like HTTP.
    // With ASPNETCORE_FORWARDEDHEADERS_ENABLED the host already runs it ahead of the pipeline, and a
    // second pass would take an address the client wrote into the forwarded for header as its own.
    if (!app.Configuration.GetValue<bool>("FORWARDEDHEADERS_ENABLED"))
        app.UseForwardedHeaders();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference();
    }
    else
    {
        app.UseHsts();
    }

    app.UseSerilogRequestLogging(options =>
    {
        // Health checks are polled constantly and would drown out real traffic at Information.
        options.GetLevel = (httpContext, _, exception) => exception is not null
            ? LogEventLevel.Error
            : httpContext.Request.Path.StartsWithSegments("/alive") || httpContext.Request.Path.StartsWithSegments("/ready")
                ? LogEventLevel.Verbose
                : LogEventLevel.Information;
    });

    app.UseExceptionHandler();

    app.Use(async (context, next) =>
    {
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Append("Referrer-Policy", "no-referrer");

        // The API only returns JSON, so nothing needs to load. Skipped in Development, where the
        // Scalar reference page needs its own scripts and styles.
        if (!app.Environment.IsDevelopment())
            context.Response.Headers.Append("Content-Security-Policy", "default-src 'none'; frame-ancestors 'none'");

        await next();
    });

    app.UseHttpsRedirection();

    // Ahead of the rate limiter and authentication, so preflight requests are answered here and a
    // refused request still carries the headers that let the SPA read its status.
    app.UseCors();

    app.UseRateLimiter();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapAuthenticationEndpoints();
    app.MapCsrfEndpoints();
    app.MapUserEndpoints();
    app.MapStoreEndpoints();
    app.MapCategoryEndpoints();
    app.MapProductEndpoints();
    app.MapStockEndpoints();
    app.MapCustomerEndpoints();
    app.MapSaleEndpoints();
    app.MapImportEndpoints();
    app.MapOverviewEndpoints();

    // /alive only answers whether the process responds. /ready also checks the database and is
    // what should gate traffic.
    app.MapHealthChecks("/alive", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
    app.MapHealthChecks("/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

    app.Run();
}
catch (Exception exception) when (exception is not HostAbortedException)
{
    // HostAbortedException is expected: WebApplicationFactory and the EF tools start the host
    // only to discover services and then abort it.
    Log.Fatal(exception, "Valenccia API terminated unexpectedly during startup");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program;
