using Microsoft.AspNetCore.Mvc;

namespace Desbravadores.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>
    /// Business error as RFC 9457 ProblemDetails. Also carries <c>message</c> and <c>sucess: false</c>
    /// (misspelling kept on purpose) because the TCCDBV app reads those two fields.
    /// </summary>
    protected ObjectResult Error(int statusCode, string message)
    {
        var problem = ProblemDetailsFactory.CreateProblemDetails(HttpContext, statusCode, detail: message);
        problem.Extensions["message"] = message;
        problem.Extensions["sucess"] = false;

        var result = new ObjectResult(problem) { StatusCode = statusCode };
        result.ContentTypes.Add("application/problem+json");
        return result;
    }
}
