using Domain.Common;

namespace Domain.Catalog
{
    public static class ProductErrors
    {
        public static readonly Error ModelCodeEmpty = new("Product.ModelCodeEmpty", "Informe o código do modelo.");

        public static readonly Error ModelCodeTooLong = new("Product.ModelCodeTooLong", $"O código do modelo deve ter no máximo {Product.ModelCodeMaxLength} caracteres.");

        public static readonly Error ModelCodeInvalidFormat = new("Product.ModelCodeInvalidFormat", "O código do modelo aceita apenas letras sem acento e números, separados por hífen.");

        public static readonly Error NameEmpty = new("Product.NameEmpty", "Informe o nome do produto.");

        public static readonly Error NameTooLong = new("Product.NameTooLong", $"O nome do produto deve ter no máximo {Product.NameMaxLength} caracteres.");

        public static readonly Error DescriptionTooLong = new("Product.DescriptionTooLong", $"A descrição deve ter no máximo {Product.DescriptionMaxLength} caracteres.");

        public static readonly Error PriceInvalid = new("Product.PriceInvalid", "Informe um preço de venda maior que zero, com até duas casas decimais.");

        public static readonly Error PriceTooHigh = new("Product.PriceTooHigh", "O preço de venda deve ser de no máximo R$ 999.999,99.");

        public static readonly Error NotFound = new("Product.NotFound", "Produto não encontrado.");

        public static readonly Error ColorEmpty = new("Product.ColorEmpty", "Informe a cor de cada variante.");

        public static readonly Error ColorTooLong = new("Product.ColorTooLong", $"A cor deve ter no máximo {ProductVariant.ColorMaxLength} caracteres.");

        public static readonly Error SizeEmpty = new("Product.SizeEmpty", "Informe o tamanho de cada variante.");

        public static readonly Error SizeTooLong = new("Product.SizeTooLong", $"O tamanho deve ter no máximo {ProductVariant.SizeMaxLength} caracteres.");

        public static readonly Error SkuEmpty = new("Product.SkuEmpty", "Informe o SKU de cada variante.");

        public static readonly Error SkuTooLong = new("Product.SkuTooLong", $"O SKU deve ter no máximo {ProductVariant.SkuMaxLength} caracteres.");

        public static readonly Error SkuInvalidFormat = new("Product.SkuInvalidFormat", "O SKU aceita apenas letras sem acento e números, separados por hífen.");

        public static readonly Error VariantNotFound = new("Product.VariantNotFound", "Variante não encontrada.");

        public static readonly Error HasHistory = new("Product.HasHistory", "Este produto já tem movimentações de estoque e não pode ser excluído. Inative o produto para tirá-lo de venda.");

        public static readonly Error VariantHasHistory = new("Product.VariantHasHistory", "Esta variante já tem movimentações de estoque e não pode ser excluída. Inative a variante para tirá-la de venda.");

        public static Error ModelCodeAlreadyInUse(string modelCode) =>
            new("Product.ModelCodeAlreadyInUse", $"O código {modelCode} já está em uso em outro produto da loja.");

        public static Error SkuNotGenerated(string color, string size) =>
            new("Product.SkuNotGenerated", $"Não foi possível gerar um SKU para a variante {color} {size}. Informe o SKU dela.");

        public static Error VariantDuplicated(string color, string size) =>
            new("Product.VariantDuplicated", $"O produto já tem a variante {color} {size}.");

        public static Error SkuRepeated(string sku) =>
            new("Product.SkuRepeated", $"O SKU {sku} aparece em mais de uma variante deste produto.");

        public static Error SkuAlreadyInUse(string sku) =>
            new("Product.SkuAlreadyInUse", $"O SKU {sku} já está em uso em outro produto da loja.");
    }
}
