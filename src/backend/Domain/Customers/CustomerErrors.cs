using Domain.Common;

namespace Domain.Customers
{
    public static class CustomerErrors
    {
        public static readonly Error NameEmpty = new("Customer.NameEmpty", "Informe o nome do cliente.");

        public static readonly Error NameTooLong = new("Customer.NameTooLong", $"O nome do cliente deve ter no máximo {Customer.NameMaxLength} caracteres.");

        public static readonly Error PhoneInvalid = new("Customer.PhoneInvalid", "Informe o telefone com DDD, como (51) 99999-9999.");

        public static readonly Error EmailInvalid = new("Customer.EmailInvalid", "O e-mail informado não é válido.");

        public static readonly Error PreferredChannelWithoutContact = new("Customer.PreferredChannelWithoutContact", "Informe o telefone ou o e-mail do canal de contato preferido.");

        public static readonly Error NotFound = new("Customer.NotFound", "Cliente não encontrado.");

        public static readonly Error HasSales = new("Customer.HasSales", "Este cliente tem compras registradas e não pode ser excluído. Use Anonimizar para apagar os dados pessoais e manter as compras no histórico.");

        public static readonly Error Anonymized = new("Customer.Anonymized", "Os dados deste cliente foram anonimizados e não podem mais ser alterados.");
    }
}
