namespace TixHub.Domain.Common.Errors;

public sealed record Error(string Code, string Description)
{
    public static readonly Error None = new(string.Empty, string.Empty);
    public static readonly Error NullValue = new("Error.NullValue", "Null value provided.");

    public static Error NotFound(string entity, object id) =>
        new($"{entity}.NotFound", $"{entity} with id '{id}' was not found.");

    public static Error Conflict(string entity) =>
        new($"{entity}.Conflict", $"A conflict occurred on {entity}.");

    public static Error Unauthorized(string message = "Unauthorized.") =>
        new("Auth.Unauthorized", message);

    public static Error Validation(string field, string message) =>
        new($"Validation.{field}", message);

    public static Error BusinessRule(string code, string message) =>
        new(code, message);
}
