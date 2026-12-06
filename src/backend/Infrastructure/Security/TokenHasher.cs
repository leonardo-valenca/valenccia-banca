using System.Security.Cryptography;
using System.Text;
using Application.Abstractions.Security;

namespace Infrastructure.Security
{
    // Refresh tokens are 64 random bytes, not secrets chosen by a person, so a fast unsalted hash
    // is enough. Passwords are the ones that need Identity's slow, salted hashing.
    internal sealed class TokenHasher : ITokenHasher
    {
        public string Hash(string token)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            return Convert.ToHexString(bytes);
        }
    }
}
