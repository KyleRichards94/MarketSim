namespace MarketSimApi.Application.Common
{
    /// <summary>
    /// Transport-agnostic classification of a failure. The Application layer speaks in
    /// these terms; the Api layer maps each to an HTTP status. Application never sees HTTP.
    /// </summary>
    public enum ErrorType
    {
        Validation,    // 400 — bad input shape (also raised by ValidationBehavior)
        Unauthorized,  // 401 — not authenticated / bad credentials
        Forbidden,     // 403 — authenticated but not allowed
        NotFound,      // 404 — resource doesn't exist
        Conflict,      // 409 — violates a uniqueness/state rule
        Unexpected     // 500 — should not normally happen
    }
}
