using Domain.Common;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints
{
    public static class ErrorResults
    {
        public static ValidationProblem Validation(Error error) =>
            TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                [error.Code] = [error.Message]
            });
    }
}
