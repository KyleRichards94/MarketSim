using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Exceptions;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    #region - - - Methods - - -

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        if (exception is not ValidationException _Validation)
            return false; // Let the default handler process other exceptions.

        var _Problem = new ProblemDetails
        {
            Type = "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.1",
            Title = "Validation error",
            Status = StatusCodes.Status400BadRequest,
            Detail = "One or more validation errors occurred.",
            Instance = httpContext.Request.Path
        };

        _Problem.Extensions["errors"] = _Validation.Errors
            .Select(g => g.ErrorMessage.ToString()).ToList();

        httpContext.Response.StatusCode = _Problem.Status.Value;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(_Problem, ct);
        return true;
    }

    #endregion
}
