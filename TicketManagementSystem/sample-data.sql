-- ==================================================
-- TICKET MANAGEMENT SYSTEM - SAMPLE DATA SCRIPT
-- Bu script örnek test verileri oluşturur
-- Chart ve raporların düzgün çalışması için gereklidir
-- ==================================================

USE [TicketManagement]
GO

-- Önce mevcut test verilerini temizle (isteğe bağlı)
-- DELETE FROM RequestNotes;
-- DELETE FROM Notifications; 
-- DELETE FROM Requests;
-- DELETE FROM AspNetUserRoles;
-- DELETE FROM AspNetUsers WHERE Email LIKE '%@test.com';

-- ==================================================
-- ÖRNEK KULLANICILAR
-- ==================================================

-- Admin Kullanıcı
IF NOT EXISTS (SELECT * FROM AspNetUsers WHERE Email = 'admin@test.com')
BEGIN
    INSERT INTO AspNetUsers (Id, FullName, Email, NormalizedEmail, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, IsActive, UserRole, CreatedAt)
    VALUES (
        NEWID(), 
        'Sistem Yöneticisi',
        'admin@test.com',
        'ADMIN@TEST.COM', 
        'admin@test.com',
        'ADMIN@TEST.COM',
        1,
        'AQAAAAEAACcQAAAAEDqQpYhm8X8QVXZcJJ7t9gUCCOZ+C6T6Y0XlvKQGJL7C2L8Y1D3K5P9N0M4A9Z1T4S==', -- Test123!
        NEWID(),
        NEWID(),
        1,
        'Admin',
        GETDATE()
    )
END

-- Yetkili Kullanıcılar
DECLARE @YetkiliId1 NVARCHAR(450) = CAST(NEWID() AS NVARCHAR(450))
DECLARE @YetkiliId2 NVARCHAR(450) = CAST(NEWID() AS NVARCHAR(450))

IF NOT EXISTS (SELECT * FROM AspNetUsers WHERE Email = 'yetkili1@test.com')
BEGIN
    INSERT INTO AspNetUsers (Id, FullName, Email, NormalizedEmail, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, IsActive, UserRole, CreatedAt)
    VALUES (
        @YetkiliId1, 
        'Ahmet Yılmaz',
        'yetkili1@test.com',
        'YETKILI1@TEST.COM', 
        'yetkili1@test.com',
        'YETKILI1@TEST.COM',
        1,
        'AQAAAAEAACcQAAAAEDqQpYhm8X8QVXZcJJ7t9gUCCOZ+C6T6Y0XlvKQGJL7C2L8Y1D3K5P9N0M4A9Z1T4S==', -- Test123!
        NEWID(),
        NEWID(),
        1,
        'Yetkili',
        DATEADD(day, -10, GETDATE())
    )
END

IF NOT EXISTS (SELECT * FROM AspNetUsers WHERE Email = 'yetkili2@test.com')
BEGIN
    INSERT INTO AspNetUsers (Id, FullName, Email, NormalizedEmail, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, IsActive, UserRole, CreatedAt)
    VALUES (
        @YetkiliId2, 
        'Fatma Demir',
        'yetkili2@test.com',
        'YETKILI2@TEST.COM', 
        'yetkili2@test.com',
        'YETKILI2@TEST.COM',
        1,
        'AQAAAAEAACcQAAAAEDqQpYhm8X8QVXZcJJ7t9gUCCOZ+C6T6Y0XlvKQGJL7C2L8Y1D3K5P9N0M4A9Z1T4S==', -- Test123!
        NEWID(),
        NEWID(),
        1,
        'Yetkili',
        DATEADD(day, -5, GETDATE())
    )
END

-- Standard Kullanıcılar
DECLARE @StandardId1 NVARCHAR(450) = CAST(NEWID() AS NVARCHAR(450))
DECLARE @StandardId2 NVARCHAR(450) = CAST(NEWID() AS NVARCHAR(450))
DECLARE @StandardId3 NVARCHAR(450) = CAST(NEWID() AS NVARCHAR(450))

INSERT INTO AspNetUsers (Id, FullName, Email, NormalizedEmail, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, IsActive, UserRole, CreatedAt)
SELECT @StandardId1, 'Mehmet Kaya', 'mehmet@test.com', 'MEHMET@TEST.COM', 'mehmet@test.com', 'MEHMET@TEST.COM', 1, 'AQAAAAEAACcQAAAAEDqQpYhm8X8QVXZcJJ7t9gUCCOZ+C6T6Y0XlvKQGJL7C2L8Y1D3K5P9N0M4A9Z1T4S==', NEWID(), NEWID(), 1, 'Standard', DATEADD(day, -15, GETDATE())
WHERE NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE Email = 'mehmet@test.com')

INSERT INTO AspNetUsers (Id, FullName, Email, NormalizedEmail, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, IsActive, UserRole, CreatedAt)
SELECT @StandardId2, 'Ayşe Öztürk', 'ayse@test.com', 'AYSE@TEST.COM', 'ayse@test.com', 'AYSE@TEST.COM', 1, 'AQAAAAEAACcQAAAAEDqQpYhm8X8QVXZcJJ7t9gUCCOZ+C6T6Y0XlvKQGJL7C2L8Y1D3K5P9N0M4A9Z1T4S==', NEWID(), NEWID(), 1, 'Standard', DATEADD(day, -20, GETDATE())
WHERE NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE Email = 'ayse@test.com')

INSERT INTO AspNetUsers (Id, FullName, Email, NormalizedEmail, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, IsActive, UserRole, CreatedAt)
SELECT @StandardId3, 'Can Polat', 'can@test.com', 'CAN@TEST.COM', 'can@test.com', 'CAN@TEST.COM', 1, 'AQAAAAEAACcQAAAAEDqQpYhm8X8QVXZcJJ7t9gUCCOZ+C6T6Y0XlvKQGJL7C2L8Y1D3K5P9N0M4A9Z1T4S==', NEWID(), NEWID(), 1, 'Standard', DATEADD(day, -7, GETDATE())
WHERE NOT EXISTS (SELECT 1 FROM AspNetUsers WHERE Email = 'can@test.com')

-- ==================================================
-- ÖRNEK TALEPLERİ - SON 60 GÜN İÇİNDE DAĞITILMIŞ
-- ==================================================

-- Değişken tanımlamaları (User ID'lerini al)
DECLARE @AdminUserId NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'admin@test.com')
DECLARE @YetkiliUserId1 NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'yetkili1@test.com')
DECLARE @YetkiliUserId2 NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'yetkili2@test.com')
DECLARE @StandardUserId1 NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'mehmet@test.com')
DECLARE @StandardUserId2 NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'ayse@test.com')
DECLARE @StandardUserId3 NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'can@test.com')

-- Son 60 günde toplam 50 talep oluşturalım (günlük dağıtılmış)

-- BU AYKİ TALEPLERİ (15 adet) - Priority int değerleri: 1=Düşük, 2=Normal, 3=Yüksek, 4=Kritik
INSERT INTO Requests (Title, Message, CreatedById, AssignedToId, Status, CreateDate, Priority, ExpirationDate, EstimatedDuration) VALUES
('Bilgisayar arızası', 'Ofis bilgisayarında mavi ekran hatası alınıyor', @StandardUserId1, @YetkiliUserId1, 'Bitti', DATEADD(day, -1, GETDATE()), 3, DATEADD(day, 2, GETDATE()), 4),
('Yazıcı problemi', 'Yazıcı kağıt sıkışması yapıyor sürekli', @StandardUserId2, @YetkiliUserId2, 'IslemeAlindi', DATEADD(day, -2, GETDATE()), 2, DATEADD(day, 3, GETDATE()), 2),
('İnternet bağlantısı yok', 'İnternet sürekli kopuyor, çalışamıyorum', @StandardUserId3, @YetkiliUserId1, 'Bekliyor', DATEADD(day, -3, GETDATE()), 4, DATEADD(day, 1, GETDATE()), 6),
('Sistem güncelleme isteği', 'Muhasebe yazılımı güncellemesi gerekli', @StandardUserId1, NULL, 'Bekliyor', DATEADD(day, -4, GETDATE()), 2, DATEADD(day, 10, GETDATE()), 8),
('Yeni kullanıcı hesabı', 'Yeni başlayan personel için sistem hesabı', @StandardUserId2, @YetkiliUserId2, 'Bitti', DATEADD(day, -5, GETDATE()), 1, DATEADD(day, 7, GETDATE()), 1),
('Email sorunu', 'Gelen maillerden bazıları spam olarak işaretleniyor', @StandardUserId3, @YetkiliUserId1, 'IslemeAlindi', DATEADD(day, -6, GETDATE()), 2, DATEADD(day, 4, GETDATE()), 3),
('Sunucu yavaşlığı', 'ERP sistemi çok yavaş çalışıyor', @StandardUserId1, @YetkiliUserId2, 'Onaylandi', DATEADD(day, -7, GETDATE()), 3, DATEADD(day, 5, GETDATE()), 12),
('Güvenlik duvarı ayarları', 'Yeni web sitesine erişim için port açma', @StandardUserId2, NULL, 'Bekliyor', DATEADD(day, -8, GETDATE()), 2, DATEADD(day, 6, GETDATE()), 4),
('Veri yedekleme sorunu', 'Otomatik yedekleme çalışmıyor', @StandardUserId3, @YetkiliUserId1, 'Bitti', DATEADD(day, -9, GETDATE()), 4, DATEADD(day, 2, GETDATE()), 6),
('Mobil uygulama problemi', 'Şirket uygulaması açılmıyor telefonda', @StandardUserId1, @YetkiliUserId2, 'IslemeAlindi', DATEADD(day, -10, GETDATE()), 2, DATEADD(day, 8, GETDATE()), 5),
('Dosya paylaşım izni', 'Network klasörüne erişim yetkisi istiyorum', @StandardUserId2, @YetkiliUserId1, 'Bitti', DATEADD(day, -11, GETDATE()), 1, DATEADD(day, 5, GETDATE()), 2),
('Ekran kartı arızası', 'İkinci monitör çalışmıyor', @StandardUserId3, NULL, 'Iptal', DATEADD(day, -12, GETDATE()), 2, DATEADD(day, 3, GETDATE()), 3),
('Lisans yenileme', 'Office lisansı süresinin uzatılması', @StandardUserId1, @YetkiliUserId2, 'Onaylandi', DATEADD(day, -13, GETDATE()), 2, DATEADD(day, 15, GETDATE()), 1),
('VPN bağlantı sorunu', 'Evden çalışırken VPN bağlanamıyorum', @StandardUserId2, @YetkiliUserId1, 'IslemeAlindi', DATEADD(day, -14, GETDATE()), 3, DATEADD(day, 2, GETDATE()), 4),
('Klavye değişim isteği', 'Klavyede bazı tuşlar çalışmıyor', @StandardUserId3, NULL, 'Bekliyor', DATEADD(day, -15, GETDATE()), 1, DATEADD(day, 7, GETDATE()), 1);

-- GEÇEN AYKI TALEPLERİ (20 adet)  
INSERT INTO Requests (Title, Message, CreatedById, AssignedToId, Status, CreateDate, CompletionDate, Priority, ExpirationDate, EstimatedDuration) VALUES
('Firewall konfigürasyonu', 'Yeni güvenlik kuralları eklenmesi', @StandardUserId1, @YetkiliUserId1, 'Bitti', DATEADD(day, -20, GETDATE()), DATEADD(day, -18, GETDATE()), 3, DATEADD(day, -10, GETDATE()), 8),
('Database optimizasyonu', 'Sorgu hızları çok yavaş', @StandardUserId2, @YetkiliUserId2, 'Bitti', DATEADD(day, -22, GETDATE()), DATEADD(day, -19, GETDATE()), 4, DATEADD(day, -15, GETDATE()), 12),
('Antivirüs güncelleme', 'Antivirüs tanımları güncellenmiyor', @StandardUserId3, @YetkiliUserId1, 'Bitti', DATEADD(day, -25, GETDATE()), DATEADD(day, -23, GETDATE()), 2, DATEADD(day, -20, GETDATE()), 2),
('Mouse problemi', 'Mouse sürekli donuyor', @StandardUserId1, @YetkiliUserId2, 'Bitti', DATEADD(day, -27, GETDATE()), DATEADD(day, -26, GETDATE()), 1, DATEADD(day, -22, GETDATE()), 1),
('Network switch arızası', 'Kat switchinde bağlantı sorunu', @StandardUserId2, @YetkiliUserId1, 'Bitti', DATEADD(day, -29, GETDATE()), DATEADD(day, -27, GETDATE()), 4, DATEADD(day, -25, GETDATE()), 6),
('Yazılım kurulum', 'AutoCAD programının kurulması', @StandardUserId3, @YetkiliUserId2, 'Bitti', DATEADD(day, -31, GETDATE()), DATEADD(day, -30, GETDATE()), 2, DATEADD(day, -25, GETDATE()), 4),
('Hesap şifresi sıfırlama', 'Domain şifremi unuttum', @StandardUserId1, @YetkiliUserId1, 'Bitti', DATEADD(day, -33, GETDATE()), DATEADD(day, -33, GETDATE()), 1, DATEADD(day, -30, GETDATE()), 1),
('Sunucu bakımı', 'Aylık sunucu bakımı ve kontrolleri', @StandardUserId2, @YetkiliUserId2, 'Bitti', DATEADD(day, -35, GETDATE()), DATEADD(day, -32, GETDATE()), 3, DATEADD(day, -28, GETDATE()), 8),
('Printer driver kurulumu', 'Yeni yazıcı için driver yüklenmesi', @StandardUserId3, @YetkiliUserId1, 'Bitti', DATEADD(day, -37, GETDATE()), DATEADD(day, -36, GETDATE()), 2, DATEADD(day, -32, GETDATE()), 2),
('Webcam kurulumu', 'Video konferans için webcam ayarları', @StandardUserId1, @YetkiliUserId2, 'Bitti', DATEADD(day, -39, GETDATE()), DATEADD(day, -37, GETDATE()), 2, DATEADD(day, -35, GETDATE()), 3),
('Excel makro hatası', 'Excel dosyasında makro çalışmıyor', @StandardUserId2, @YetkiliUserId1, 'Bitti', DATEADD(day, -41, GETDATE()), DATEADD(day, -39, GETDATE()), 2, DATEADD(day, -36, GETDATE()), 4),
('PDF okuyucu problemi', 'PDF dosyaları açılmıyor', @StandardUserId3, @YetkiliUserId2, 'Bitti', DATEADD(day, -43, GETDATE()), DATEADD(day, -42, GETDATE()), 1, DATEADD(day, -40, GETDATE()), 1),
('RAM artırma isteği', 'Bilgisayar yavaş çalışıyor, RAM yetmiyor', @StandardUserId1, @YetkiliUserId1, 'Iptal', DATEADD(day, -45, GETDATE()), NULL, 3, DATEADD(day, -40, GETDATE()), 2),
('Mobil hotspot kurulumu', 'İnternet çekmeyen alanda mobil internet', @StandardUserId2, @YetkiliUserId2, 'Bitti', DATEADD(day, -47, GETDATE()), DATEADD(day, -45, GETDATE()), 2, DATEADD(day, -42, GETDATE()), 3),
('Logo tasarım desteği', 'Yeni şirket logosu için grafik desteği', @StandardUserId3, @YetkiliUserId1, 'Iptal', DATEADD(day, -49, GETDATE()), NULL, 1, DATEADD(day, -45, GETDATE()), 8),
('Dosya kurtarma', 'Silinmiş önemli dökümanların kurtarılması', @StandardUserId1, @YetkiliUserId2, 'Bitti', DATEADD(day, -51, GETDATE()), DATEADD(day, -48, GETDATE()), 4, DATEADD(day, -46, GETDATE()), 6),
('Email imza ayarlama', 'Otomatik email imzası oluşturma', @StandardUserId2, @YetkiliUserId1, 'Bitti', DATEADD(day, -53, GETDATE()), DATEADD(day, -52, GETDATE()), 1, DATEADD(day, -50, GETDATE()), 1),
('Cloud yedekleme', 'Önemli dosyaların bulut yedeklemesi', @StandardUserId3, @YetkiliUserId2, 'Bitti', DATEADD(day, -55, GETDATE()), DATEADD(day, -50, GETDATE()), 3, DATEADD(day, -48, GETDATE()), 10),
('Bluetooth sorunu', 'Bluetooth kulaklık bağlanamıyor', @StandardUserId1, @YetkiliUserId1, 'Bitti', DATEADD(day, -57, GETDATE()), DATEADD(day, -55, GETDATE()), 1, DATEADD(day, -52, GETDATE()), 2),
('Sistem performans kontrolü', 'Bilgisayar genel performans analizi', @StandardUserId2, @YetkiliUserId2, 'Bitti', DATEADD(day, -59, GETDATE()), DATEADD(day, -56, GETDATE()), 2, DATEADD(day, -54, GETDATE()), 4);

-- ÇOK ESKİ TALEPLERİ (15 adet) - 2-3 ay önce
INSERT INTO Requests (Title, Message, CreatedById, AssignedToId, Status, CreateDate, CompletionDate, Priority, ExpirationDate, EstimatedDuration) VALUES
('Server kurulumu', 'Yeni file server kurulumu', @StandardUserId1, @YetkiliUserId1, 'Bitti', DATEADD(day, -70, GETDATE()), DATEADD(day, -65, GETDATE()), 4, DATEADD(day, -60, GETDATE()), 20),
('Network altyapısı', 'Ofis network kablolaması yenileme', @StandardUserId2, @YetkiliUserId2, 'Bitti', DATEADD(day, -75, GETDATE()), DATEADD(day, -70, GETDATE()), 4, DATEADD(day, -65, GETDATE()), 24),
('Güvenlik kameraları', 'IP kamera sistemi kurulumu', @StandardUserId3, @YetkiliUserId1, 'Bitti', DATEADD(day, -80, GETDATE()), DATEADD(day, -75, GETDATE()), 3, DATEADD(day, -70, GETDATE()), 16),
('Telefon santrali', 'IP telefon sistemine geçiş', @StandardUserId1, @YetkiliUserId2, 'Bitti', DATEADD(day, -85, GETDATE()), DATEADD(day, -80, GETDATE()), 3, DATEADD(day, -75, GETDATE()), 18),
('UPS sistemi', 'Kesintisiz güç kaynağı kurulumu', @StandardUserId2, @YetkiliUserId1, 'Bitti', DATEADD(day, -90, GETDATE()), DATEADD(day, -85, GETDATE()), 4, DATEADD(day, -80, GETDATE()), 12),
('Klimatizasyon', 'Sunucu odasında klima arızası', @StandardUserId3, @YetkiliUserId2, 'Bitti', DATEADD(day, -95, GETDATE()), DATEADD(day, -90, GETDATE()), 4, DATEADD(day, -85, GETDATE()), 8),
('Wifi ağı genişletme', 'Tüm katlarda wifi kapsama alanı', @StandardUserId1, @YetkiliUserId1, 'Bitti', DATEADD(day, -100, GETDATE()), DATEADD(day, -95, GETDATE()), 2, DATEADD(day, -90, GETDATE()), 10),
('Backup sistemi', 'Otomatik yedekleme sisteminin kurulumu', @StandardUserId2, @YetkiliUserId2, 'Bitti', DATEADD(day, -105, GETDATE()), DATEADD(day, -100, GETDATE()), 4, DATEADD(day, -95, GETDATE()), 14),
('Domain controller', 'Active Directory yapılandırması', @StandardUserId3, @YetkiliUserId1, 'Bitti', DATEADD(day, -110, GETDATE()), DATEADD(day, -105, GETDATE()), 4, DATEADD(day, -100, GETDATE()), 16),
('Email server', 'Exchange server kurulumu ve yapılandırması', @StandardUserId1, @YetkiliUserId2, 'Bitti', DATEADD(day, -115, GETDATE()), DATEADD(day, -110, GETDATE()), 4, DATEADD(day, -105, GETDATE()), 20),
('SSL sertifikası', 'Web siteleri için SSL sertifika kurulumu', @StandardUserId2, @YetkiliUserId1, 'Bitti', DATEADD(day, -120, GETDATE()), DATEADD(day, -115, GETDATE()), 3, DATEADD(day, -110, GETDATE()), 6),
('Monitoring sistemi', 'Sistem izleme yazılımı kurulumu', @StandardUserId3, @YetkiliUserId2, 'Bitti', DATEADD(day, -125, GETDATE()), DATEADD(day, -120, GETDATE()), 3, DATEADD(day, -115, GETDATE()), 12),
('Asset management', 'Envanter yönetim sistemi kurulumu', @StandardUserId1, @YetkiliUserId1, 'Bitti', DATEADD(day, -130, GETDATE()), DATEADD(day, -125, GETDATE()), 2, DATEADD(day, -120, GETDATE()), 8),
('Help desk sistemi', 'Ticket sistemi kurulumu ve eğitimi', @StandardUserId2, @YetkiliUserId2, 'Bitti', DATEADD(day, -135, GETDATE()), DATEADD(day, -130, GETDATE()), 3, DATEADD(day, -125, GETDATE()), 10),
('Cybersecurity eğitimi', 'Personel güvenlik farkındalık eğitimi', @StandardUserId3, @YetkiliUserId1, 'Bitti', DATEADD(day, -140, GETDATE()), DATEADD(day, -135, GETDATE()), 2, DATEADD(day, -130, GETDATE()), 4);

-- ==================================================
-- ÖRNEK NOTLAR
-- ==================================================

-- Son taleplere notlar ekleyelim
DECLARE @LatestRequestId INT = (SELECT TOP 1 RequestId FROM Requests ORDER BY CreateDate DESC)

INSERT INTO RequestNotes (RequestId, AddedById, NoteText, CreatedAt, NoteType, IsPublic) VALUES
(@LatestRequestId, @YetkiliUserId1, 'Talep alındı, inceleme başlatıldı.', GETDATE(), 'Bilgi', 1),
(@LatestRequestId-1, @YetkiliUserId2, 'Teknik ekip görevlendirildi.', DATEADD(hour, -2, GETDATE()), 'Durum', 1),
(@LatestRequestId-2, @StandardUserId1, 'Ek bilgi: Problem sadece sabah saatlerinde oluyor.', DATEADD(hour, -3, GETDATE()), 'Ek Bilgi', 1),
(@LatestRequestId-3, @YetkiliUserId1, 'Malzeme temin ediliyor, yarın başlanacak.', DATEADD(hour, -4, GETDATE()), 'Durum', 1),
(@LatestRequestId-4, @YetkiliUserId2, 'Çözüm tamamlandı, test yapılıyor.', DATEADD(hour, -5, GETDATE()), 'Çözüm', 1);

-- ==================================================
-- BİLDİRİMLERİ - Test bildirimleri kaldırıldı
-- ==================================================

-- Bildirimler gerçek kullanım sırasında otomatik olarak oluşturulacak

-- ==================================================
-- İSTATİSTİK VERİLERİNİ KONTROL ET
-- ==================================================

-- Oluşturulan veri istatistikleri
SELECT 
    'KULLANICILAR' as Tablo,
    COUNT(*) as Sayı,
    MIN(CreatedAt) as EnEski,
    MAX(CreatedAt) as EnYeni
FROM AspNetUsers 
WHERE Email LIKE '%@test.com'

UNION ALL

SELECT 
    'TALEPLER' as Tablo,
    COUNT(*) as Sayı,
    MIN(CreateDate) as EnEski,
    MAX(CreateDate) as EnYeni
FROM Requests

UNION ALL

SELECT 
    'NOTLAR' as Tablo,
    COUNT(*) as Sayí,
    MIN(CreatedAt) as EnEski,
    MAX(CreatedAt) as EnYeni
FROM RequestNotes

UNION ALL

SELECT 
    'BİLDİRİMLER' as Tablo,
    COUNT(*) as Sayı,
    MIN(CreatedAt) as EnEski,
    MAX(CreatedAt) as EnYeni  
FROM Notifications

-- Talep durumlarına göre dağılım
SELECT 
    Status as Durum,
    COUNT(*) as Sayı,
    ROUND(COUNT(*) * 100.0 / (SELECT COUNT(*) FROM Requests), 1) as Yuzde
FROM Requests 
GROUP BY Status
ORDER BY Sayı DESC

-- Öncelik dağılımı
SELECT 
    CASE Priority
        WHEN 1 THEN 'Düşük'
        WHEN 2 THEN 'Normal'  
        WHEN 3 THEN 'Yüksek'
        WHEN 4 THEN 'Kritik'
        ELSE 'Bilinmiyor'
    END as Öncelik,
    COUNT(*) as Sayı
FROM Requests
GROUP BY Priority  
ORDER BY Priority

-- Aylık dağılım (son 6 ay)
SELECT 
    YEAR(CreateDate) as Yıl,
    MONTH(CreateDate) as Ay,
    DATENAME(MONTH, CreateDate) as AyAdı,
    COUNT(*) as TalepSayısı
FROM Requests 
WHERE CreateDate >= DATEADD(MONTH, -6, GETDATE())
GROUP BY YEAR(CreateDate), MONTH(CreateDate), DATENAME(MONTH, CreateDate)
ORDER BY Yıl DESC, Ay DESC

PRINT '✅ Test verileri başarıyla oluşturuldu!'
PRINT '📊 Chart ve raporlar artık veri gösterecektir.'
PRINT '🔑 Test kullanıcı şifreleri: Test123!'
