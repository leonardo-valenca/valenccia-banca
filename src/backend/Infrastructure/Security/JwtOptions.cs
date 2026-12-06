using System.ComponentModel.DataAnnotations;

namespace Infrastructure.Security
{
    public sealed class JwtSigningKeyOptions
    {
        [Required]
        public required string Id { get; init; }

        [Required]
        public required string Key { get; init; }
    }

    public sealed class JwtOptions : IValidatableObject
    {
        public const string SectionName = "Jwt";

        [Required]
        public required string Issuer { get; init; }

        [Required]
        public required string Audience { get; init; }

        // The first key signs new tokens. Every listed key still validates the tokens it signed,
        // so a key can be rotated without ending active sessions.
        [MinLength(1)]
        public required IReadOnlyList<JwtSigningKeyOptions> SigningKeys { get; init; }

        [Range(1, int.MaxValue)]
        public int AccessTokenLifetimeMinutes { get; init; } = 15;

        // DataAnnotations does not validate collection elements, so the checks for each key run here.
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            for (var i = 0; i < SigningKeys.Count; i++)
            {
                var signingKey = SigningKeys[i];

                if (string.IsNullOrWhiteSpace(signingKey.Id))
                    yield return new ValidationResult($"{SectionName}:SigningKeys:{i}:Id must not be empty.", [nameof(SigningKeys)]);

                if (string.IsNullOrWhiteSpace(signingKey.Key) || signingKey.Key.Length < 32)
                {
                    yield return new ValidationResult(
                        $"{SectionName}:SigningKeys:{i}:Key must be at least 32 characters (HMACSHA256 needs a 256 bit key).",
                        [nameof(SigningKeys)]);
                }
            }
        }
    }
}
