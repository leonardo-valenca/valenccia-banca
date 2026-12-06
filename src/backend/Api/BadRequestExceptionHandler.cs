using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api
{
    // In Development, request binding throws BadHttpRequestException for a body it can't read
    // (RouteHandlerOptions.ThrowOnBadRequest), while Production answers 400 directly. Either way it is
    // the client's error, so it must not reach GlobalExceptionHandler and turn into a 500.
    internal sealed class BadRequestExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            if (exception is not BadHttpRequestException badRequest)
                return false;

            httpContext.Response.StatusCode = badRequest.StatusCode;

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = badRequest.StatusCode,
                    Title = "A requisição enviada não pôde ser lida."
                }
            });
        }
    }
}
