using System.Net.Http.Json;
using System.Text.Json;
using Library.Service.Data;
using Library.Service.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Library.FunctionalTests;

/// <summary>
/// HTTP API in front of a real gRPC service and a real SQLite file. The demo seed is off so each test loads its own loans.
/// </summary>
public sealed class GraphQlStack : IAsyncDisposable
{
    private readonly WebApplication _service;
    private readonly WebApplicationFactory<Library.Api.Program> _api;
    private readonly string _databasePath;

    private GraphQlStack(WebApplication service, WebApplicationFactory<Library.Api.Program> api, string databasePath, HttpClient client)
    {
        _service = service;
        _api = api;
        _databasePath = databasePath;
        Client = client;
    }

    public HttpClient Client { get; }

    public static async Task<GraphQlStack> StartAsync()
    {
        var databasePath = Path.Combine(Path.GetTempPath(), $"library-functional-graphql-{Guid.NewGuid():N}.db");
        var service = LibraryServiceHost.CreateForEndToEndTests(databasePath, seed: false);
        await service.InitializeDatabaseAsync();
        await service.StartAsync();

        var api = new WebApplicationFactory<Library.Api.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Grpc:ServiceAddress", ResolveAddress(service));
        });

        return new GraphQlStack(service, api, databasePath, api.CreateClient());
    }

    public async Task SeedAsync(Func<LibraryDbContext, Task> seed)
    {
        await using var scope = _service.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        await seed(database);
    }

    public async Task<JsonDocument> QueryAsync(string query)
    {
        using var response = await Client.PostAsJsonAsync("/graphql", new { query });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        return JsonDocument.Parse(body);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _api.DisposeAsync();
        await _service.StopAsync();
        await _service.DisposeAsync();
        foreach (var candidate in new[] { _databasePath, _databasePath + "-wal", _databasePath + "-shm" })
        {
            try
            {
                if (File.Exists(candidate))
                {
                    File.Delete(candidate);
                }
            }
            catch (IOException)
            {
            }
        }
    }

    private static string ResolveAddress(WebApplication app)
    {
        if (app.Urls.Count == 1)
        {
            return app.Urls.Single();
        }

        var server = app.Services.GetRequiredService<IServer>();
        var feature = server.Features.Get<IServerAddressesFeature>();
        return feature?.Addresses.FirstOrDefault(candidate =>
                candidate.StartsWith("http://127.0.0.1:", StringComparison.Ordinal)
                || candidate.StartsWith("http://localhost:", StringComparison.Ordinal))
            ?? throw new InvalidOperationException("The library service did not report a listen address.");
    }
}
