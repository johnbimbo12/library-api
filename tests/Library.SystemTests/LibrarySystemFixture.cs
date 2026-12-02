using System.Net.Http.Json;
using Library.Service.Data;
using Library.Service.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Library.SystemTests;

public sealed class LibrarySystemFixture : IAsyncLifetime
{
    private WebApplication? _service;
    private WebApplicationFactory<Library.Api.Program>? _api;
    private string? _databasePath;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        _databasePath = Path.Combine(Path.GetTempPath(), $"library-system-{Guid.NewGuid():N}.db");
        _service = LibraryServiceHost.CreateForEndToEndTests(_databasePath);

        await _service.InitializeDatabaseAsync();
        await _service.StartAsync();
        var address = ResolveAddress(_service);

        _api = new WebApplicationFactory<Library.Api.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Grpc:ServiceAddress", address);
        });
        Client = _api.CreateClient();
    }

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }

        if (_service is not null)
        {
            await _service.StopAsync();
            await _service.DisposeAsync();
        }

        DeleteQuietly(_databasePath);
    }

    public async Task<T?> GetAsync<T>(string url)
    {
        var response = await Client.GetAsync(url);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException($"HTTP {(int)response.StatusCode} for {url}: {body}");
        }

        return await response.Content.ReadFromJsonAsync<T>();
    }

    private static string ResolveAddress(WebApplication app)
    {
        if (app.Urls.Count == 1)
        {
            return app.Urls.Single();
        }

        var server = app.Services.GetRequiredService<IServer>();
        var feature = server.Features.Get<IServerAddressesFeature>();
        var address = feature?.Addresses.FirstOrDefault(candidate => candidate.StartsWith("http://127.0.0.1:", StringComparison.Ordinal)
            || candidate.StartsWith("http://localhost:", StringComparison.Ordinal));
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new InvalidOperationException("The library service did not report a listen address.");
        }

        return address;
    }

    private static void DeleteQuietly(string? path)
    {
        if (path is null)
        {
            return;
        }

        foreach (var candidate in new[] { path, path + "-wal", path + "-shm" })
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
}

[CollectionDefinition(LibrarySystemCollection.Name)]
public sealed class LibrarySystemCollection : ICollectionFixture<LibrarySystemFixture>
{
    public const string Name = "Library system";
}
