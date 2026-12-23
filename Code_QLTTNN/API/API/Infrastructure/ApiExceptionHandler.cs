using BLL.Authentication;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace API.Infrastructure;

public sealed class ApiExceptionHandler(IProblemDetailsService problemDetails, ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var statusCode = exception is AuthException auth ? auth.StatusCode : StatusCodes.Status500InternalServerError;
        if (statusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Lỗi xử lý yêu cầu {TraceId}", httpContext.TraceIdentifier);
        httpContext.Response.StatusCode = statusCode;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = exception is AuthException ? exception.Message : "Không xử lý được yêu cầu. Vui lòng thử lại sau.",
                Extensions = { ["traceId"] = httpContext.TraceIdentifier }
            }
        });
    }
}
