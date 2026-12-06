using Domain.Common;

namespace Domain.Users
{
    public static class UserErrors
    {
        public static readonly Error EmailEmpty = new("User.EmailEmpty", "Informe o e-mail.");

        public static readonly Error EmailInvalidFormat = new("User.EmailInvalidFormat", "O e-mail informado não é válido.");

        // Rejected here because a longer value would only fail later, as a truncation error when saving.
        public static readonly Error EmailTooLong = new("User.EmailTooLong", "O e-mail deve ter no máximo 256 caracteres.");

        // Emails are unique across all stores, so this also tells an administrator that the address
        // is in use somewhere else. Accepted as the cost of one login identity per person.
        public static readonly Error EmailAlreadyInUse = new("User.EmailAlreadyInUse", "Este e-mail já está cadastrado.");

        public static readonly Error NameEmpty = new("User.NameEmpty", "Informe o nome do usuário.");

        public static readonly Error NameTooLong = new("User.NameTooLong", $"O nome deve ter no máximo {User.NameMaxLength} caracteres.");

        public static readonly Error RoleInvalid = new("User.RoleInvalid", "Perfil inválido.");

        public static readonly Error InvalidCredentials = new("User.InvalidCredentials", "E-mail ou senha incorretos.");

        public static readonly Error WeakPassword = new("User.WeakPassword", "A senha não atende aos requisitos mínimos de segurança.");

        public static readonly Error CurrentPasswordIncorrect = new("User.CurrentPasswordIncorrect", "A senha atual está incorreta.");

        // Also returned for an unknown or deactivated account, so the link alone reveals nothing about it.
        public static readonly Error InvalidResetToken = new("User.InvalidResetToken", "O link de redefinição é inválido ou expirou. Peça um novo link.");

        public static readonly Error NotFound = new("User.NotFound", "Usuário não encontrado.");

        public static readonly Error CannotDeactivateSelf = new("User.CannotDeactivateSelf", "Você não pode desativar o seu próprio usuário.");
    }
}
