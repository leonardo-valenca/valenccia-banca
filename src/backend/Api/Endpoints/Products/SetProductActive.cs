using Application.Products.Commands;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class SetProductActive
    {
        public static Task<Results<NoContent, NotFound>> Activate(Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            HandleAsync(id, isActive: true, mediator, cancellationToken);

        public static Task<Results<NoContent, NotFound>> Deactivate(Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            HandleAsync(id, isActive: false, mediator, cancellationToken);

        private static async Task<Results<NoContent, NotFound>> HandleAsync(Guid id, bool isActive, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new SetProductActiveCommand(id, isActive), cancellationToken);

            if (result.Error == ProductErrors.NotFound)
                return TypedResults.NotFound();

            return TypedResults.NoContent();
        }
    }
}
