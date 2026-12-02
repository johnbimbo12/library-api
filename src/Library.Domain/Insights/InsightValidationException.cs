namespace Library.Domain.Insights;

/// <summary>
/// A query was rejected before it reached the database.
/// </summary>
public sealed class InsightValidationException(string message) : Exception(message);
