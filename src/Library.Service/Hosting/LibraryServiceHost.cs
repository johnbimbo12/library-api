using System.Net;
using Library.Service.Data;
using Library.Service.Grpc;
using Library.Service.Insights;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Library.Service.Hosting;

public static class LibraryServiceHost
{
    public static WebApplication Create(string[] args, Action<WebApplicationBuilder>? configure = null) =>
        Create(new WebApplicationOptions { Args = args }, configure);

    public static WebApplication CreateForEndToEndTests(string sqlitePath, bool seed = true)
    {
        var contentRoot = Directory.CreateTempSubdirectory("library-service-").FullName;
        return Create(
            new WebApplicationOptions
            {
                Args =
                [
                    "--Database:Provider", "Sqlite",
                    "--Database:ConnectionString", $"Data Source={sqlitePath}",
                    "--Seed:Enabled", seed ? "true" : "false",
                ],
                ContentRootPath = contentRoot,
            },
            ListenOnEphemeralPort);
    }

    public static WebApplication Create(WebApplicationOptions options, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(options);
        configure?.Invoke(builder);

        builder.Services.AddSingleton<InsightValidationInterceptor>();
        builder.Services.AddGrpc(grpcOptions => grpcOptions.Interceptors.Add<InsightValidationInterceptor>());
        builder.Services.AddScoped<LibraryInsightsReader>();
        builder.Services.AddLibraryPersistence(builder.Configuration);
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<LibraryDbContext>(failureStatus: HealthStatus.Unhealthy);

        var app = builder.Build();
        app.MapGrpcService<LibraryInsightsGrpcService>();
        app.MapHealthChecks("/health");
        return app;
    }

    /// <summary>
    /// Binds an ephemeral loopback port for HTTP/2 only. Cleartext gRPC needs that; a combined HTTP/1 and HTTP/2 port rejects the preface.
    /// </summary>
    public static void ListenOnEphemeralPort(WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(options =>
        {
            // Cleartext HTTP/2 is accepted when the endpoint is HTTP/2 only. HTTP/1 on the same port rejects the gRPC preface.
            options.Listen(IPAddress.Loopback, 0, listen => listen.Protocols = HttpProtocols.Http2);
        });
    }
}
