using Application.Abstractions.Notifications;
using Application.Abstractions.Persistence;
using Application.Abstractions.Security;
using Infrastructure.Notifications;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Security;
using MailKit.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
        {
            services.AddDbContext<AppDbContext>(options =>
                options.UseSqlServer(
                    configuration.GetConnectionString("Database"),
                    sqlOptions => sqlOptions.EnableRetryOnFailure()));

            services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());

            // Only /ready runs the database check. /alive must stay healthy during a database outage,
            // otherwise the host would restart a process that has nothing wrong with it.
            services.AddHealthChecks().AddDbContextCheck<AppDbContext>(tags: ["ready"]);

            services
                .AddIdentityCore<AppIdentityUser>(options =>
                {
                    options.User.RequireUniqueEmail = true;

                    options.Password.RequireDigit = true;
                    options.Password.RequireLowercase = true;
                    options.Password.RequireUppercase = true;
                    options.Password.RequireNonAlphanumeric = true;
                    options.Password.RequiredLength = 8;

                    options.Lockout.AllowedForNewUsers = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                })
                .AddRoles<IdentityRole<Guid>>()
                .AddEntityFrameworkStores<AppDbContext>()
                .AddSignInManager()
                .AddTokenProvider<DataProtectorTokenProvider<AppIdentityUser>>(TokenOptions.DefaultProvider);

            // Reset tokens are signed with Data Protection keys. On App Service the keys live in the
            // shared %HOME% folder, so links survive restarts and deployments.
            services.AddDataProtection().SetApplicationName("Valenccia");

            services.Configure<DataProtectionTokenProviderOptions>(options =>
                options.TokenLifespan = TimeSpan.FromHours(PasswordResetLink.LifetimeHours));

            AddEmail(services, configuration, environment);

            services.AddSingleton<DummyPasswordHash>();
            services.AddScoped<IUserRepository, UserRepository>();
            services.AddScoped<IStoreRepository, StoreRepository>();
            services.AddScoped<ICategoryRepository, CategoryRepository>();
            services.AddScoped<IProductRepository, ProductRepository>();
            services.AddScoped<IStockRepository, StockRepository>();
            services.AddScoped<ICustomerRepository, CustomerRepository>();
            services.AddScoped<ISaleRepository, SaleRepository>();
            services.AddScoped<IProductImportRepository, ProductImportRepository>();
            services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();

            services.AddSingleton<ITokenHasher, TokenHasher>();
            services.AddSingleton<IJwtTokenGenerator, JwtTokenGenerator>();

            services.AddOptions<JwtOptions>()
                .Bind(configuration.GetSection(JwtOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddHostedService<RefreshTokenCleanupBackgroundService>();

            return services;
        }

        // Development runs without a mail server. Any other environment refuses to start without one,
        // since nobody could recover a forgotten password.
        private static void AddEmail(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
        {
            if (environment.IsDevelopment() && string.IsNullOrWhiteSpace(configuration["Smtp:Host"]))
            {
                services.AddSingleton<IEmailQueue, UnconfiguredEmailQueue>();
                return;
            }

            services.AddOptions<SmtpOptions>()
                .Bind(configuration.GetSection(SmtpOptions.SectionName))
                .ValidateDataAnnotations()
                .Validate(
                    options => string.IsNullOrEmpty(options.Username) || !string.IsNullOrEmpty(options.Password),
                    "Smtp:Password is required when Smtp:Username is set.")
                .Validate(
                    options => environment.IsDevelopment() || options.Security is SecureSocketOptions.SslOnConnect or SecureSocketOptions.StartTls,
                    "Smtp:Security must be SslOnConnect or StartTls outside Development.")
                .ValidateOnStart();

            services.AddOptions<FrontendOptions>()
                .Bind(configuration.GetSection(FrontendOptions.SectionName))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            services.AddSingleton<SmtpEmailSender>();
            services.AddSingleton<EmailQueue>();
            services.AddSingleton<IEmailQueue>(serviceProvider => serviceProvider.GetRequiredService<EmailQueue>());
            services.AddHostedService<EmailDeliveryService>();
        }
    }
}
