using Library.Api.GraphQL;
using Library.Api.Grpc;
using Library.Contracts.Insights;

namespace Library.Api;

public partial class Program
{
    public static void Main(string[] args)
    {
        AppContext.SetSwitch("System.Net.Http.SocketsHttpHandler.Http2UnencryptedSupport", true);

        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddOptions<GrpcServiceOptions>()
            .Bind(builder.Configuration.GetSection(GrpcServiceOptions.SectionName))
            .Validate(
                options => Uri.TryCreate(options.ServiceAddress, UriKind.Absolute, out var uri)
                    && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps),
                "Grpc:ServiceAddress must be an absolute http or https URI.")
            .ValidateOnStart();

        builder.Services.AddGrpcClient<LibraryInsights.LibraryInsightsClient>((provider, options) =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var serviceAddress = configuration[$"{GrpcServiceOptions.SectionName}:ServiceAddress"];
            if (string.IsNullOrWhiteSpace(serviceAddress))
            {
                throw new InvalidOperationException("Grpc:ServiceAddress is required.");
            }

            options.Address = new Uri(serviceAddress);
        });

        builder.Services
            .AddGraphQLServer()
            .AddQueryType<InsightQuery>()
            .ModifyRequestOptions(options => options.IncludeExceptionDetails = false);

        var app = builder.Build();
        app.MapGet("/", () => Results.Redirect("/graphql"));
        app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
        app.MapGraphQL("/graphql").WithOptions(options =>
        {
            options.Tool.Enable = true;
        });
        app.Run();
    }
}
