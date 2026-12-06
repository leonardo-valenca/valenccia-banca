using Application.Products.Commands;
using Domain.Catalog;
using Mediator;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints.Products
{
    public static class SetVariantActive
    {
        public static Task<Results<NoContent, NotFound>> Activate(Guid id, Guid variantId, IMediator mediator, CancellationToken cancellationToken) =>
            HandleAsync(id, variantId, isActive: true, mediator, cancellationToken);

        public static Task<Results<NoContent, NotFound>> Deactivate(Guid id, Guid variantId, IMediator mediator, CancellationToken cancellationToken) =>
            HandleAsync(id, variantId, isActive: false, mediator, cancellationToken);

        private static async Task<Results<NoContent, NotFound>> HandleAsync(
            Guid id, Guid variantId, bool isActive, IMediator mediator, CancellationToken cancellationToken)
        {
            var result = await mediator.Send(new SetVariantActiveCommand(id, variantId, isActive), cancellationToken);

            if (result.Error == ProductErrors.NotFound || result.Error == ProductErrors.VariantNotFound)
                return TypedResults.NotFound();

            return TypedResults.NoContent();
        }
    }
}
