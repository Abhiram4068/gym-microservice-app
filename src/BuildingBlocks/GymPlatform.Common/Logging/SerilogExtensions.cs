using System;
using System.IO;
using Microsoft.AspNetCore.Builder;
using Serilog;
using Serilog.Events;

namespace GymPlatform.Common.Logging;

/// <summary>
/// Centralized Serilog configuration writing clean, searchable daily log files
/// per service into a single shared root logs directory.
/// </summary>
public static class SerilogExtensions
{
    private const string OutputTemplate =
        "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{Service}] {SourceContext} - {Message:lj}{NewLine}{Exception}";

    public static WebApplicationBuilder AddGymSerilog(this WebApplicationBuilder builder, string serviceName)
    {
        var logsDirectory = ResolveCommonLogsDirectory(builder.Environment.ContentRootPath);
        Directory.CreateDirectory(logsDirectory);

        var logFilePath = Path.Combine(logsDirectory, $"{serviceName.Trim().ToLowerInvariant()}-.log");

        builder.Host.UseSerilog((context, services, loggerConfig) =>
        {
            loggerConfig
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
                .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Infrastructure", LogEventLevel.Warning)
                .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Service", serviceName)
                .ReadFrom.Configuration(context.Configuration)
                .WriteTo.Console(
                    restrictedToMinimumLevel: LogEventLevel.Information,
                    outputTemplate: OutputTemplate)
                .WriteTo.File(
                    path: logFilePath,
                    restrictedToMinimumLevel: LogEventLevel.Information,
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 14,
                    shared: true,
                    flushToDiskInterval: TimeSpan.FromSeconds(1),
                    outputTemplate: OutputTemplate);
        });

        return builder;
    }

    public static IApplicationBuilder UseGymSerilogRequestLogging(this IApplicationBuilder app)
    {
        return app.UseSerilogRequestLogging(options =>
        {
            options.GetLevel = (httpContext, _, ex) =>
            {
                if (ex is not null || httpContext.Response.StatusCode >= 500)
                    return LogEventLevel.Error;

                if (httpContext.Response.StatusCode >= 400)
                    return LogEventLevel.Warning;

                if (httpContext.Request.Path.StartsWithSegments("/health"))
                    return LogEventLevel.Verbose;

                return LogEventLevel.Information;
            };
        });
    }

    private static string ResolveCommonLogsDirectory(string contentRootPath)
    {
        var current = new DirectoryInfo(contentRootPath);
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, ".git")) ||
                current.GetFiles("*.sln*").Length > 0)
            {
                return Path.Combine(current.FullName, "logs");
            }

            current = current.Parent;
        }

        return Path.Combine(contentRootPath, "logs");
    }
}
