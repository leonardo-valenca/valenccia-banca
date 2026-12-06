using Application.Customers.Commands;
using Domain.Customers;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Customers
{
    public static class SetCustomerActive
    {
        public static Task<Results<NoContent, NotFound, ValidationProblem>> Activate(Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            HandleAsync(id, isActive: true, mediator, cancellationToken);

        public static Task<Results<NoContent, NotFound, ValidationProblem>> Deactivate(Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            HandleAsync(id, isActive: false, mediator, cancellationToken);

        private static async Task<Results<NoContent, NotFound, ValidationProblem>> HandleAsync(
            Guid id, bool isActive, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new SetCustomerActiveCommand(id, isActive), cancellationToken);

            if (result.IsSuccess)
                return TypedResults.NoContent();

            if (result.Error == CustomerErrors.NotFound)
                return TypedResults.NotFound();

            return ErrorResults.Validation(result.Error);
        }
    }
}
