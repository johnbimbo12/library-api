namespace Library.Api.Insights;

internal static class InsightResults
{
    public static IResult Invalid(string detail) =>
        Results.Problem(title: "Invalid request", detail: detail, statusCode: StatusCodes.Status400BadRequest);
}
