using Domain.Common;

namespace Domain.Authentication
{
    public static class RefreshTokenErrors
    {
        public static readonly Error NotFound = new("RefreshToken.NotFound", "Sessão inválida.");

        public static readonly Error Expired = new("RefreshToken.Expired", "Sessão expirada.");

        public static readonly Error ReuseDetected = new("RefreshToken.ReuseDetected", "Sessão encerrada por segurança. Entre novamente.");
    }
}
