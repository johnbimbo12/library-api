using System.Net.Http.Json;
using System.Text.Json;

namespace Library.SystemTests;

internal static class GraphQlClient
{
    public static async Task<JsonDocument> ExecuteAsync(HttpClient client, string query)
    {
        using var response = await client.PostAsJsonAsync("/graphql", new { query });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);
        return JsonDocument.Parse(body);
    }

    public static string RequireErrorCode(JsonDocument document)
    {
        var errors = document.RootElement.GetProperty("errors");
        var error = Assert.Single(errors.EnumerateArray());
        return error.GetProperty("extensions").GetProperty("code").GetString()
            ?? throw new InvalidOperationException("The GraphQL error has no code.");
    }

    public static string RequireErrorMessage(JsonDocument document)
    {
        var errors = document.RootElement.GetProperty("errors");
        var error = Assert.Single(errors.EnumerateArray());
        return error.GetProperty("message").GetString()
            ?? throw new InvalidOperationException("The GraphQL error has no message.");
    }

    public static ExpectedBook[] BorrowedBooks(JsonDocument document, string field, string countName)
    {
        return document.RootElement.GetProperty("data").GetProperty(field).EnumerateArray()
            .Select(item =>
            {
                var book = item.GetProperty("book");
                return new ExpectedBook(
                    book.GetProperty("id").GetInt32(),
                    book.GetProperty("title").GetString()!,
                    book.GetProperty("author").GetString()!,
                    item.GetProperty(countName).GetInt32());
            })
            .ToArray();
    }

    public static ExpectedUser[] ActiveUsers(JsonDocument document)
    {
        return document.RootElement.GetProperty("data").GetProperty("mostActiveUsers").EnumerateArray()
            .Select(item =>
            {
                var user = item.GetProperty("user");
                return new ExpectedUser(
                    user.GetProperty("id").GetInt32(),
                    user.GetProperty("name").GetString()!,
                    item.GetProperty("loanCount").GetInt32());
            })
            .ToArray();
    }
}
