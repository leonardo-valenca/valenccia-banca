using Domain.Customers;
using FluentValidation;

namespace Application.Customers.Commands
{
    public sealed class CreateCustomerCommandValidator : AbstractValidator<CreateCustomerCommand>
    {
        public CreateCustomerCommandValidator()
        {
            // Bounds the input before the domain normalizes it; the rules themselves live in Customer.
            RuleFor(x => x.Name).NotEmpty().MaximumLength(Customer.NameMaxLength).WithName("Nome do cliente");
            RuleFor(x => x.Phone).MaximumLength(Customer.PhoneInputMaxLength).WithName("Telefone");
            RuleFor(x => x.Email).MaximumLength(Customer.EmailMaxLength).WithName("E-mail");
            RuleFor(x => x.PreferredChannel).IsInEnum().WithName("Canal de contato preferido");
        }
    }
}
