namespace TicketManagement.Models.Enums
{
    /// <summary>
    /// Talep öncelik seviyesi enum'u
    /// İş emirlerinin öncelik durumlarını tanımlar
    /// </summary>
    public enum Priority
    {
        /// <summary>
        /// Düşük öncelik - Acil olmayan işler
        /// </summary>
        Dusuk = 1,

        /// <summary>
        /// Normal öncelik - Standart işleyiş
        /// </summary>
        Normal = 2,

        /// <summary>
        /// Yüksek öncelik - Öncelikli işler
        /// </summary>
        Yuksek = 3,

        /// <summary>
        /// Acil öncelik - Acil müdahale gereken işler
        /// </summary>
        Acil = 4
    }

    /// <summary>
    /// Priority enum'u için yardımcı extension metodları
    /// </summary>
    public static class PriorityExtensions
    {
        /// <summary>
        /// Enum değerini string'e çevirir
        /// </summary>
        /// <param name="priority">Öncelik seviyesi</param>
        /// <returns>Öncelik string değeri</returns>
        public static string GetDisplayName(this Priority priority)
        {
            return priority switch
            {
                Priority.Dusuk => "Düşük",
                Priority.Normal => "Normal",
                Priority.Yuksek => "Yüksek",
                Priority.Acil => "Acil",
                _ => "Normal"
            };
        }

        /// <summary>
        /// Öncelik seviyesinin rengini döndürür (CSS class için)
        /// </summary>
        /// <param name="priority">Öncelik seviyesi</param>
        /// <returns>CSS renk class'ı</returns>
        public static string GetColorClass(this Priority priority)
        {
            return priority switch
            {
                Priority.Dusuk => "text-success",      // Yeşil
                Priority.Normal => "text-primary",     // Mavi
                Priority.Yuksek => "text-warning",     // Sarı
                Priority.Acil => "text-danger",        // Kırmızı
                _ => "text-primary"
            };
        }

        /// <summary>
        /// String değerini enum'a çevirir
        /// </summary>
        /// <param name="priorityString">Öncelik string değeri</param>
        /// <returns>Priority enum değeri</returns>
        public static Priority FromString(string priorityString)
        {
            return priorityString switch
            {
                "Düşük" => Priority.Dusuk,
                "Normal" => Priority.Normal,
                "Yüksek" => Priority.Yuksek,
                "Acil" => Priority.Acil,
                _ => Priority.Normal
            };
        }
    }
}
