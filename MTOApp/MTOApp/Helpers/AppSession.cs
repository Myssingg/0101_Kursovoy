using MTOApp.Models;

namespace MTOApp.Helpers
{
    /// <summary>
    /// Текущий вошедший пользователь. Заполняется после успешного входа.
    /// </summary>
    public static class AppSession
    {
        public static AppUser? CurrentUser { get; set; }

        public static int RoleId => CurrentUser?.RoleId ?? 0;

        public static bool IsSpecialist => RoleId == 1;

        public static bool IsMol => RoleId == 2;

        public static bool IsAdmin => RoleId == 3;
    }
}
