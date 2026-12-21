using System.Security.Cryptography;
using System.Text;

namespace MTOApp.Helpers
{
    /// <summary>
    /// Хеширование паролей: SHA-256 от строки «соль + пароль».
    /// Та же схема использована при заполнении таблицы app_user.
    /// </summary>
    public static class PasswordHelper
    {
        public static string GenerateSalt()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        }

        public static string Hash(string salt, string password)
        {
            var data = Encoding.UTF8.GetBytes(salt + password);
            return Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        }
    }
}
