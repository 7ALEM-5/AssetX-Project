using Microsoft.AspNetCore.Identity;

namespace AssetX_MVC.Services
{
    public static class Passwords
    {
        private static readonly PasswordHasher<object> Hasher = new();
        private static readonly object Owner = new();

        public static string Hash(string password) => Hasher.HashPassword(Owner, password);

        public static bool Verify(string hash, string password) =>
            Hasher.VerifyHashedPassword(Owner, hash, password) != PasswordVerificationResult.Failed;
    }
}
