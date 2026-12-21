 using Microsoft.EntityFrameworkCore;
using MTOApp.Helpers;
using MTOApp.Models;

namespace MTOApp.Services
{
    /// <summary>
    /// Проверка логина и пароля по таблице app_user.
    /// </summary>
    public class AuthService
    {
        public AppUser? Authenticate(string login, string password)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            using var db = new MtoDbContext();
            var user = db.AppUsers
                .Include(u => u.Role)
                .Include(u => u.Employee)
                .FirstOrDefault(u => u.Login == login.Trim() && u.IsActive);

            if (user == null)
            {
                return null;
            }

            var hash = PasswordHelper.Hash(user.PasswordSalt, password);
            return string.Equals(hash, user.PasswordHash, StringComparison.OrdinalIgnoreCase)
                ? user
                : null;
        }
    }
}
