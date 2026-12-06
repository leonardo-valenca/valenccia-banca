using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace Infrastructure.Identity
{
    // Checked when a login has no real hash to check, so it answers after the same hashing work as a
    // wrong password for an existing account and its response time doesn't reveal which emails exist.
    // Uses the same options as Identity's own hasher, so the cost matches.
    internal sealed class DummyPasswordHash
    {
        private static readonly AppIdentityUser NoUser = new();

        private readonly PasswordHasher<AppIdentityUser> _hasher;
        private readonly string _hash;

        public DummyPasswordHash(IOptions<PasswordHasherOptions> options)
        {
            _hasher = new PasswordHasher<AppIdentityUser>(options);
            _hash = _hasher.HashPassword(NoUser, RandomNumberGenerator.GetHexString(32));
        }

        public void Check(string password) => _hasher.VerifyHashedPassword(NoUser, _hash, password);
    }
}
