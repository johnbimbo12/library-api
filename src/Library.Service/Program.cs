using Library.Service.Data;
using Library.Service.Hosting;

namespace Library.Service;

public partial class Program
{
    public static async Task Main(string[] args)
    {
        var app = LibraryServiceHost.Create(args);
        await app.InitializeDatabaseAsync();
        await app.RunAsync();
    }
}
