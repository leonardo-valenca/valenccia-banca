using Domain.Common;

namespace Domain.Catalog
{
    public static class CategoryErrors
    {
        public static readonly Error NameEmpty = new("Category.NameEmpty", "Informe o nome da categoria.");

        public static readonly Error NameTooLong = new("Category.NameTooLong", $"O nome da categoria deve ter no máximo {Category.NameMaxLength} caracteres.");

        public static readonly Error NameAlreadyInUse = new("Category.NameAlreadyInUse", "Já existe uma categoria com este nome.");

        public static readonly Error NotFound = new("Category.NotFound", "Categoria não encontrada.");

        public static readonly Error Inactive = new("Category.Inactive", "A categoria escolhida está inativa. Escolha outra ou ative-a antes.");
    }
}
