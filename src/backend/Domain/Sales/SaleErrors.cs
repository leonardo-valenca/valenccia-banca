using Domain.Common;

namespace Domain.Sales
{
    public static class SaleErrors
    {
        public static readonly Error NotFound = new("Sale.NotFound", "Venda não encontrada.");

        public static readonly Error ItemNotFound = new("Sale.ItemNotFound", "Um dos itens da venda não foi encontrado. Atualize a tela e tente de novo.");

        public static readonly Error CustomerNotFound = new("Sale.CustomerNotFound", "O cliente escolhido não foi encontrado. Atualize a tela e tente de novo.");

        public static readonly Error CustomerInactive = new("Sale.CustomerInactive", "O cliente escolhido está inativo. Escolha outro ou ative o cadastro antes.");

        public static readonly Error PaymentMethodInvalid = new("Sale.PaymentMethodInvalid", "Escolha a forma de pagamento.");

        public static readonly Error QuantityInvalid = new("Sale.QuantityInvalid", "Informe uma quantidade inteira de 1 a 9.999 para cada item.");

        public static readonly Error TooManyItems = new("Sale.TooManyItems", $"Uma venda pode ter no máximo {Sale.MaxItems} itens.");

        public static readonly Error AlreadyCancelled = new("Sale.AlreadyCancelled", "Esta venda já foi cancelada.");

        public static readonly Error CancellationReasonEmpty = new("Sale.CancellationReasonEmpty", "Informe o motivo do cancelamento.");

        public static readonly Error CancellationReasonTooLong = new("Sale.CancellationReasonTooLong", $"O motivo deve ter no máximo {Sale.CancellationReasonMaxLength} caracteres.");

        public static Error ItemUnavailable(string sku) =>
            new("Sale.ItemUnavailable", $"{sku} está inativo e não pode ser vendido.");

        public static Error ItemRepeated(string sku) =>
            new("Sale.ItemRepeated", $"{sku} aparece mais de uma vez na venda. Junte as quantidades em um só item.");

        // A physical count that differs from the system is fixed by an administrator adjustment first.
        public static Error NotEnoughStock(string sku, int balance) =>
            new("Sale.NotEnoughStock", $"O saldo de {sku} é {balance}, menor que a quantidade vendida. Se houver mais peças na loja, peça a um administrador para ajustar o estoque antes de vender.");
    }
}
