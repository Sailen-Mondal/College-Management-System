// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Password hashing, constant-time verification, and configurable password policy abstraction.

namespace CMS.Business.Auth
{
    public sealed record HashedPasswordResult(string Hash, string Salt);

    public interface IPasswordHasher
    {
        HashedPasswordResult HashPassword(string password);

        bool VerifyPassword(string password, string storedHash, string storedSalt);

        IReadOnlyList<string> ValidatePasswordPolicy(string password);
    }
}
