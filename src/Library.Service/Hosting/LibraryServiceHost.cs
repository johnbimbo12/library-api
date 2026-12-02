using Library.Service.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Library.Service.Hosting;

public static class LibraryServiceHost
{
    public static WebApplication Create(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddLibraryPersistence(builder.Configuration);
        builder.Services.AddHealthChecks()
            .AddDbContextCheck<LibraryDbContext>(failureStatus: HealthStatus.Unhealthy);

        var app = builder.Build();
        app.MapHealthChecks("/health");
        return app;
    }
}
