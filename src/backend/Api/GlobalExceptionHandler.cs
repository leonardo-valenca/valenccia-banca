using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api
{
    public static partial class UnhandledExceptionLog
    {
        [LoggerMessage(EventId = 2001, Level = LogLevel.Error, Message = "Unhandled exception processing {RequestPath}")]
        public static partial void UnhandledExceptionOccurred(this ILogger logger, Exception exception, string requestPath);
    }

    // Expected failures come back as a Result and never reach this handler. Anything that does is
    // a bug or an infrastructure outage, logged here and answered with a generic 500.
    internal sealed class GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            logger.UnhandledExceptionOccurred(exception, httpContext.Request.Path);

            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Ocorreu um erro inesperado."
                }
            });
        }
    }
}
