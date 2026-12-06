using Domain.Common;

namespace Domain.Stock
{
    public static class StockErrors
    {
        public const string NotEnoughStockCode = "Stock.NotEnoughStock";

        public static readonly Error EntryQuantityInvalid = new("Stock.EntryQuantityInvalid", "Informe uma quantidade inteira de 1 a 9.999.");

        public static readonly Error AdjustmentQuantityInvalid = new("Stock.AdjustmentQuantityInvalid", "Informe uma quantidade inteira de 1 a 9.999 para o ajuste.");

        public static readonly Error ReasonEmpty = new("Stock.ReasonEmpty", "Informe a justificativa do ajuste.");

        public static readonly Error ReasonTooLong = new("Stock.ReasonTooLong", $"A justificativa deve ter no máximo {StockMovement.ReasonMaxLength} caracteres.");

        public static readonly Error StockTooHigh = new("Stock.StockTooHigh", "O saldo de uma variante não pode passar de 999.999 unidades.");

        public static readonly Error EntryForInactiveItem = new("Stock.EntryForInactiveItem", "Não é possível dar entrada em uma variante inativa ou de um produto inativo. Ative o item antes, ou use um ajuste para corrigir o saldo.");

        public static Error NotEnoughStock(string sku, int balance) =>
            new(NotEnoughStockCode, $"O saldo de {sku} é {balance}. A operação deixaria o estoque negativo.");
    }
}
