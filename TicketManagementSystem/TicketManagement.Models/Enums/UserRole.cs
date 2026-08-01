namespace TicketManagement.Models.Enums
{
    /// <summary>
    /// Kullanıcı rolleri enum'u
    /// Sistemdeki kullanıcı türlerini tanımlar
    /// </summary>
    public enum UserRole
    {
        /// <summary>
        /// Admin - Sistem yöneticisi, tüm yetkilere sahip
        /// </summary>
        Admin = 1,

        /// <summary>
        /// Yetkili - Talep oluşturabilen ve yönetebilen kullanıcı
        /// </summary>
        Yetkili = 2,

        /// <summary>
        /// Standard - Sadece kendi taleplerini görebilen normal kullanıcı
        /// </summary>
        Standard = 3
    }

    /// <summary>
    /// UserRole enum'u için yardımcı extension metodları
    /// </summary>
    public static class UserRoleExtensions
    {
        /// <summary>
        /// Enum değerini string'e çevirir
        /// </summary>
        /// <param name="role">Kullanıcı rolü</param>
        /// <returns>Rol string değeri</returns>
        public static string GetDisplayName(this UserRole role)
        {
            return role switch
            {
                UserRole.Admin => "Admin",
                UserRole.Yetkili => "Yetkili",
                UserRole.Standard => "Standard",
                _ => "Standard"
            };
        }

        /// <summary>
        /// String değerini enum'a çevirir
        /// </summary>
        /// <param name="roleString">Rol string değeri</param>
        /// <returns>UserRole enum değeri</returns>
        public static UserRole FromString(string roleString)
        {
            return roleString switch
            {
                "Admin" => UserRole.Admin,
                "Yetkili" => UserRole.Yetkili,
                "Standard" => UserRole.Standard,
                _ => UserRole.Standard
            };
        }

        /// <summary>
        /// Rolün yetkilerini kontrol eder
        /// </summary>
        /// <param name="role">Kullanıcı rolü</param>
        /// <param name="permission">Kontrol edilecek yetki</param>
        /// <returns>Yetkisi var mı?</returns>
        public static bool HasPermission(this UserRole role, string permission)
        {
            return permission switch
            {
                "CREATE_USER" => role == UserRole.Admin,
                "EDIT_USER" => role == UserRole.Admin,
                "DELETE_USER" => role == UserRole.Admin,
                "CREATE_REQUEST" => role == UserRole.Admin || role == UserRole.Yetkili,
                "ASSIGN_REQUEST" => role == UserRole.Admin || role == UserRole.Yetkili,
                "APPROVE_REQUEST" => role == UserRole.Admin || role == UserRole.Yetkili,
                "VIEW_ALL_REQUESTS" => role == UserRole.Admin || role == UserRole.Yetkili,
                "ADD_NOTE" => role == UserRole.Admin || role == UserRole.Yetkili,
                "VIEW_DASHBOARD" => role == UserRole.Admin || role == UserRole.Yetkili,
                _ => false
            };
        }
    }
}
