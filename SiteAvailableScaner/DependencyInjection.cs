using SiteAvailableScanner.Application;
using SiteAvailableScanner.Domain.Rules;
using SiteAvailableScanner.Domain.Services;
using SiteAvailableScanner.Infrastructure;

namespace SiteAvailableScaner;

public static class DependencyInjection
{
    public static IServiceCollection AddDomain(this IServiceCollection services)
    {
        services.AddSingleton<IHealthRule, NetworkHealthRule>();
        services.AddSingleton<IHealthRule, HttpStatusHealthRule>();
        services.AddSingleton<IHealthRule, ResponseTimeHealthRule>();
        services.AddSingleton<AvailabilityCalculator>();
        services.AddSingleton<IUptimeCalculator, UptimeCalculator>();
        return services;
    }

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<UserService>();
        services.AddScoped<SiteMonitorService>();
        services.AddScoped<MonitorReportService>();
        services.AddScoped<IMonitorCheckService, MonitorCheckService>();
        return services;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Sqlite") ?? "Data Source=site-scanner.db"; // взять из json
        services.AddSingleton(new SqliteConnectionFactory(connectionString));

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISiteMonitorRepository, SiteMonitorRepository>();
        services.AddScoped<ICheckResultRepository, CheckResultRepository>();
        services.AddScoped<IMonitorCheckWriter, MonitorCheckWriter>();

        services.AddHttpClient<ISiteProbe, HttpSiteProbe>();

        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddScoped<INotificationSender, EmailNotificationSender>();
        return services;
    }
}
