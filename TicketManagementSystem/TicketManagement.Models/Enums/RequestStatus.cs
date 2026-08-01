namespace TicketManagement.Models.Enums
{
    /// <summary>
    /// Talep durumu enum'u
    /// İş emirlerinin alabileceği tüm durumları tanımlar
    /// </summary>
    public enum RequestStatus
    {
        /// <summary>
        /// Bekliyor - Talep oluşturuldu, onay bekliyor
        /// </summary>
        Bekliyor = 1,

        /// <summary>
        /// Onaylandı - Talep onaylandı, işleme alınmayı bekliyor
        /// </summary>
        Onaylandi = 2,

        /// <summary>
        /// İşleme Alındı - Talep üzerinde çalışılmaya başlandı
        /// </summary>
        IslemeAlindi = 3,

        /// <summary>
        /// Bitti - Talep tamamlandı
        /// </summary>
        Bitti = 4,

        /// <summary>
        /// İptal - Talep iptal edildi
        /// </summary>
        Iptal = 5,

        /// <summary>
        /// Zaman Aşımı - Talep belirlenen süre içinde tamamlanamadı
        /// </summary>
        ZamanAsimi = 6,

        /// <summary>
        /// Reddedildi - Talep reddedildi
        /// </summary>
        Reddedildi = 7
    }

    /// <summary>
    /// RequestStatus enum'u için yardımcı extension metodları
    /// </summary>
    public static class RequestStatusExtensions
    {
        /// <summary>
        /// Enum değerini string'e çevirir
        /// </summary>
        /// <param name="status">Request durumu</param>
        /// <returns>Durum string değeri</returns>
        public static string GetDisplayName(this RequestStatus status)
        {
            return status switch
            {
                RequestStatus.Bekliyor => "Bekliyor",
                RequestStatus.Onaylandi => "Onaylandı",
                RequestStatus.IslemeAlindi => "İşleme Alındı",
                RequestStatus.Bitti => "Bitti",
                RequestStatus.Iptal => "İptal",
                RequestStatus.ZamanAsimi => "Zaman Aşımı",
                RequestStatus.Reddedildi => "Reddedildi",
                _ => "Bilinmeyen"
            };
        }

        /// <summary>
        /// String değerini enum'a çevirir
        /// </summary>
        /// <param name="statusString">Durum string değeri</param>
        /// <returns>RequestStatus enum değeri</returns>
        public static RequestStatus FromString(string statusString)
        {
            return statusString switch
            {
                "Bekliyor" => RequestStatus.Bekliyor,
                "Onaylandı" => RequestStatus.Onaylandi,
                "İşleme Alındı" => RequestStatus.IslemeAlindi,
                "Bitti" => RequestStatus.Bitti,
                "İptal" => RequestStatus.Iptal,
                "Zaman Aşımı" => RequestStatus.ZamanAsimi,
                "Reddedildi" => RequestStatus.Reddedildi,
                _ => RequestStatus.Bekliyor
            };
        }
    }
}
