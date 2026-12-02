namespace Library.Api.Insights;

public static class InsightEndpointRouteBuilderExtensions
{
    public static IEndpointRouteBuilder MapInsightEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api").WithTags("Insights");
        group.MapMostBorrowed();
        group.MapMostActiveUsers();
        group.MapReadingPace();
        group.MapAlsoBorrowed();
        return endpoints;
    }
}
