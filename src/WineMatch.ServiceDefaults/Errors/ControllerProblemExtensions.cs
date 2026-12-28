using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace WineMatch.ServiceDefaults.Errors;

public static class ControllerProblemExtensions
{
    /// <summary>Returns a ProblemDetails result carrying a stable error <paramref name="code"/>.</summary>
    public static ObjectResult WineMatchProblem(
        this ControllerBase controller,
        string code,
        string detail,
        int statusCode = StatusCodes.Status400BadRequest)
    {
        var problem = controller.ProblemDetailsFactory.CreateProblemDetails(controller.HttpContext, statusCode, detail: detail);
        problem.Extensions[ProblemDetailsExtensionKeys.Code] = code;
        return new ObjectResult(problem) { StatusCode = statusCode };
    }
}
