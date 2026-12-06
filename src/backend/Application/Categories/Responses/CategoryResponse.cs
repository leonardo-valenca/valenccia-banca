using Domain.Catalog;

namespace Application.Categories.Responses
{
    public sealed record CategoryResponse(Guid Id, string Name, bool IsActive)
    {
        public static CategoryResponse From(Category category) => new(category.Id, category.Name, category.IsActive);
    }
}
