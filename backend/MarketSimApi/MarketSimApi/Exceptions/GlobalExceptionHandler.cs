using FluentValidation;
using MarketSimApi.Application.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Exceptions;

// Fallback for ValidationException thrown outside Result-returning MediatR handlers.
// Emits the same ProblemDetails shape as ResultExtensions.ToActionResult.
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    #region - - - Methods - - -

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken ct)
    {
        if (exception is not ValidationException _Validation)
            return false;

        var _Messages = _Validation.Errors.Select(error => error.ErrorMessage).ToList();
        var _Error = Error.Validation(
            "validation.failed",
            "One or more validation errors occurred.",
            _Messages);

        var _Problem = new ProblemDetails
        {
            Type = "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.1",
            Title = _Error.Code,
            Status = StatusCodes.Status400BadRequest,
            Detail = _Error.Message,
            Instance = httpContext.Request.Path
        };
        _Problem.Extensions["errors"] = _Error.Details;

        httpContext.Response.StatusCode = _Problem.Status.Value;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(_Problem, ct);
        return true;
    }

    #endregion
}
