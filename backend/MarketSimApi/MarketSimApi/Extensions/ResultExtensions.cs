using MarketSimApi.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace MarketSimApi.Extensions;

/// <summary>
/// Translates an Application <see cref="Result"/> / <see cref="Result{T}"/> into an HTTP
/// response. This is the ONE place ErrorType maps to a status code — Application stays
/// transport-agnostic. Validation failures carry the same <c>errors</c> extension array
/// the frontend already reads from FluentValidation ProblemDetails.
/// </summary>
public static class ResultExtensions
{
    #region - - - Methods - - -

    public static ActionResult<T> ToActionResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
            return new OkObjectResult(result.Value);

        return ToProblem(result.Error!);
    }

    // For commands with no return value (update/delete): success -> 204 No Content.
    public static ActionResult ToActionResult(this Result result)
    {
        if (result.IsSuccess)
            return new NoContentResult();

        return ToProblem(result.Error!);
    }

    private static ObjectResult ToProblem(Error error)
    {
        var status = error.Type switch
        {
            ErrorType.Validation   => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden    => StatusCodes.Status403Forbidden,
            ErrorType.NotFound     => StatusCodes.Status404NotFound,
            ErrorType.Conflict     => StatusCodes.Status409Conflict,
            _                      => StatusCodes.Status500InternalServerError
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title = error.Code,      // machine-readable code the frontend can switch on
            Detail = error.Message   // human-readable message
        };

        if (error.Details is { Count: > 0 })
            problem.Extensions["errors"] = error.Details;

        return new ObjectResult(problem) { StatusCode = status };
    }

    #endregion
}
