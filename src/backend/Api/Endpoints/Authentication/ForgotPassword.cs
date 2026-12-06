using Application.Authentication.Commands;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Authentication
{
    public static class ForgotPassword
    {
        // Answers 204 for any well formed email, registered or not.
        public static async Task<Results<NoContent, ValidationProblem>> Handle(
            ForgotPasswordCommand request, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(request, cancellationToken);

            if (result.IsFailure)
                return ErrorResults.Validation(result.Error);

            return TypedResults.NoContent();
        }
    }
}
