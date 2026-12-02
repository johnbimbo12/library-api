using Google.Protobuf.WellKnownTypes;
using Library.Contracts.Insights;
using Library.Domain.Insights;

namespace Library.Api.Insights;

public static class MostActiveUsersEndpoint
{
    public static RouteGroupBuilder MapMostActiveUsers(this RouteGroupBuilder group)
    {
        group.MapGet("/users/most-active", async (
                LibraryInsights.LibraryInsightsClient client,
                DateOnly? from,
                DateOnly? to,
                int? limit,
                CancellationToken cancellationToken) =>
            {
                if (!InsightQuery.TryResolveLimit(limit, out var resolvedLimit, out var limitError))
                {
                    return InsightResults.Invalid(limitError!);
                }

                if (!InsightQuery.TryResolveWindow(from, to, out var start, out var end, out var windowError))
                {
                    return InsightResults.Invalid(windowError!);
                }

                var reply = await client.GetMostActiveUsersAsync(
                    new MostActiveUsersRequest
                    {
                        From = Timestamp.FromDateTimeOffset(start),
                        To = Timestamp.FromDateTimeOffset(end),
                        Limit = resolvedLimit,
                    },
                    cancellationToken: cancellationToken);

                var body = reply.Users
                    .Select(user => new UserBorrowCountResponse(user.UserId, user.Name, user.LoanCount))
                    .ToArray();
                return Results.Ok(body);
            })
            .WithName("GetMostActiveUsers")
            .WithSummary("List the borrowers with the most checkouts in a time frame.")
            .WithDescription("from and to are inclusive UTC calendar days. A checkout counts when its borrow instant falls in that window. Each checkout counts, even a repeat of the same book.")
            .Produces<IReadOnlyList<UserBorrowCountResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        return group;
    }
}
