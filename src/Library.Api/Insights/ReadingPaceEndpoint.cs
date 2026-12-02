using Library.Contracts.Insights;
using Library.Domain.Insights;

namespace Library.Api.Insights;

public static class ReadingPaceEndpoint
{
    public static RouteGroupBuilder MapReadingPace(this RouteGroupBuilder group)
    {
        group.MapGet("/users/{userId:int}/reading-pace", async (
                LibraryInsights.LibraryInsightsClient client,
                int userId,
                CancellationToken cancellationToken) =>
            {
                if (!InsightQuery.TryRequirePositiveId(userId, "userId", out var error))
                {
                    return InsightResults.Invalid(error!);
                }

                var reply = await client.GetReadingPaceAsync(
                    new ReadingPaceRequest { UserId = userId },
                    cancellationToken: cancellationToken);

                var body = new ReadingPaceResponse(
                    reply.UserId,
                    reply.Name,
                    reply.HasPagesPerDay ? reply.PagesPerDay : null,
                    reply.TotalPagesRead,
                    reply.TotalReadingDays,
                    reply.CompletedLoans,
                    reply.OpenLoansExcluded,
                    reply.InvalidLoansExcluded,
                    string.IsNullOrWhiteSpace(reply.Assumption) ? ReadingPaceCalculator.Assumption : reply.Assumption);
                return Results.Ok(body);
            })
            .WithName("GetReadingPace")
            .WithSummary("Estimate a borrower's reading pace in pages per day.")
            .WithDescription(ReadingPaceCalculator.Assumption)
            .Produces<ReadingPaceResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }
}
