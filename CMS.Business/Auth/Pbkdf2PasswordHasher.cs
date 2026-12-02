// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: PBKDF2-SHA256 (100,000 iterations) password hasher with constant-time compare and policy checks.

using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace CMS.Business.Auth
{
    public sealed class Pbkdf2PasswordHasher : IPasswordHasher
    {
        public const int Iterations = 100_000;
        public const int SaltSizeBytes = 16;
        public const int HashSizeBytes = 32;

        private readonly AuthPolicyOptions _policy;

        public Pbkdf2PasswordHasher(IOptions<AuthPolicyOptions>? policyOptions = null)
        {
            _policy = policyOptions?.Value ?? new AuthPolicyOptions();
        }

        public HashedPasswordResult HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("Password cannot be null or empty.", nameof(password));
            }

            var saltBytes = RandomNumberGenerator.GetBytes(SaltSizeBytes);
            var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                HashSizeBytes);

            return new HashedPasswordResult(
                Convert.ToBase64String(hashBytes),
                Convert.ToBase64String(saltBytes));
        }

        public bool VerifyPassword(string password, string storedHash, string storedSalt)
        {
            if (string.IsNullOrEmpty(password)
                || string.IsNullOrWhiteSpace(storedHash)
                || string.IsNullOrWhiteSpace(storedSalt))
            {
                return false;
            }

            byte[] saltBytes;
            byte[] expectedHashBytes;
            try
            {
                saltBytes = Convert.FromBase64String(storedSalt.Trim());
                expectedHashBytes = Convert.FromBase64String(storedHash.Trim());
            }
            catch (FormatException)
            {
                return false;
            }

            if (saltBytes.Length != SaltSizeBytes || expectedHashBytes.Length != HashSizeBytes)
            {
                return false;
            }

            var actualHashBytes = Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                expectedHashBytes.Length);

            return CryptographicOperations.FixedTimeEquals(actualHashBytes, expectedHashBytes);
        }

        public IReadOnlyList<string> ValidatePasswordPolicy(string password)
        {
            var errors = new List<string>();
            var minLength = _policy.MinPasswordLength > 0 ? _policy.MinPasswordLength : 8;

            if (string.IsNullOrEmpty(password))
            {
                errors.Add($"Password must be at least {minLength} characters long.");
                return errors;
            }

            if (password.Length < minLength)
            {
                errors.Add($"Password must be at least {minLength} characters long.");
            }

            if (_policy.RequireUppercase && !password.Any(char.IsUpper))
            {
                errors.Add("Password must contain at least one uppercase letter.");
            }

            if (_policy.RequireLowercase && !password.Any(char.IsLower))
            {
                errors.Add("Password must contain at least one lowercase letter.");
            }

            if (_policy.RequireDigit && !password.Any(char.IsDigit))
            {
                errors.Add("Password must contain at least one digit.");
            }

            if (_policy.RequireSpecialChar && !password.Any(ch => !char.IsLetterOrDigit(ch)))
            {
                errors.Add("Password must contain at least one special character.");
            }

            return errors;
        }
    }
}
