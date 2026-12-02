// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Unit tests for PBKDF2-SHA256 hashing, constant-time verification, and password policy validation.

using CMS.Business.Auth;
using Microsoft.Extensions.Options;
using Xunit;

namespace CMS.Tests.Auth
{
    public sealed class Pbkdf2PasswordHasherTests
    {
        [Fact]
        public void HashPassword_GeneratesUniqueSaltAndValid32ByteHash()
        {
            var hasher = new Pbkdf2PasswordHasher();

            var first = hasher.HashPassword("CmsDemo@2026!");
            var second = hasher.HashPassword("CmsDemo@2026!");

            Assert.NotEqual(first.Salt, second.Salt);
            Assert.NotEqual(first.Hash, second.Hash);
            Assert.Equal(Pbkdf2PasswordHasher.SaltSizeBytes, Convert.FromBase64String(first.Salt).Length);
            Assert.Equal(Pbkdf2PasswordHasher.HashSizeBytes, Convert.FromBase64String(first.Hash).Length);
            Assert.True(hasher.VerifyPassword("CmsDemo@2026!", first.Hash, first.Salt));
            Assert.True(hasher.VerifyPassword("CmsDemo@2026!", second.Hash, second.Salt));
        }

        [Fact]
        public void VerifyPassword_RejectsInvalidPasswordAndMalformedInputs()
        {
            var hasher = new Pbkdf2PasswordHasher();
            var hashed = hasher.HashPassword("StrongPass@123");

            Assert.False(hasher.VerifyPassword("WrongPass@123", hashed.Hash, hashed.Salt));
            Assert.False(hasher.VerifyPassword(string.Empty, hashed.Hash, hashed.Salt));
            Assert.False(hasher.VerifyPassword("StrongPass@123", "not-base64!!!", hashed.Salt));
            Assert.False(hasher.VerifyPassword("StrongPass@123", hashed.Hash, "short"));
        }

        [Fact]
        public void ValidatePasswordPolicy_RespectsConfigurableComplexityRules()
        {
            var strictHasher = new Pbkdf2PasswordHasher(Options.Create(new AuthPolicyOptions
            {
                MinPasswordLength = 10,
                RequireUppercase = true,
                RequireLowercase = true,
                RequireDigit = true,
                RequireSpecialChar = true
            }));

            var weakErrors = strictHasher.ValidatePasswordPolicy("weak");
            Assert.True(weakErrors.Count >= 4);

            var validErrors = strictHasher.ValidatePasswordPolicy("Rahul@2026!");
            Assert.Empty(validErrors);
        }
    }
}
