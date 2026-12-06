using Domain.Common;

namespace Domain.Stores
{
    public static class StoreErrors
    {
        public static readonly Error NameEmpty = new("Store.NameEmpty", "Informe o nome da loja.");

        public static readonly Error NameTooLong = new("Store.NameTooLong", $"O nome da loja deve ter no máximo {Store.NameMaxLength} caracteres.");

        public static readonly Error LowStockThresholdOutOfRange = new("Store.LowStockThresholdOutOfRange", $"Informe um limite de 0 a {Store.MaxLowStockThreshold} peças.");

        public static readonly Error NotFound = new("Store.NotFound", "Loja não encontrada.");
    }
}
