-- BASIT TEST VERİLERİ OLUŞTURMA SCRIPT'İ
-- Bu script'i SQL Server Management Studio'da manuel olarak çalıştırın

USE TicketManagementDB
GO

-- Önce mevcut test verilerini temizle
DELETE FROM RequestNotes;
DELETE FROM Notifications; 
DELETE FROM Requests;

-- Test kullanıcısı var mı kontrol et
IF NOT EXISTS (SELECT * FROM AspNetUsers WHERE Email = 'admin@test.com')
BEGIN
    INSERT INTO AspNetUsers (Id, FullName, Email, NormalizedEmail, UserName, NormalizedUserName, EmailConfirmed, PasswordHash, SecurityStamp, ConcurrencyStamp, IsActive, UserRole, CreatedAt)
    VALUES (
        NEWID(), 
        'Test Admin',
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

-- Test taleplerim (Priority int değerleri ile)
DECLARE @UserId NVARCHAR(450) = (SELECT TOP 1 Id FROM AspNetUsers WHERE Email = 'admin@test.com')

INSERT INTO Requests (Title, Message, CreatedById, Status, CreateDate, Priority) VALUES
('Test Talep 1', 'İlk test talebi', @UserId, 'Bekliyor', DATEADD(day, -1, GETDATE()), 2),
('Test Talep 2', 'İkinci test talebi', @UserId, 'IslemeAlindi', DATEADD(day, -2, GETDATE()), 3),
('Test Talep 3', 'Üçüncü test talebi', @UserId, 'Bitti', DATEADD(day, -3, GETDATE()), 1),
('Test Talep 4', 'Dördüncü test talebi', @UserId, 'Bekliyor', DATEADD(day, -4, GETDATE()), 4),
('Test Talep 5', 'Beşinci test talebi', @UserId, 'Bitti', DATEADD(day, -5, GETDATE()), 2),
('Test Talep 6', 'Altıncı test talebi', @UserId, 'IslemeAlindi', DATEADD(day, -6, GETDATE()), 3),
('Test Talep 7', 'Yedinci test talebi', @UserId, 'Bekliyor', DATEADD(day, -7, GETDATE()), 1),
('Test Talep 8', 'Sekizinci test talebi', @UserId, 'Bitti', DATEADD(day, -8, GETDATE()), 2),
('Test Talep 9', 'Dokuzuncu test talebi', @UserId, 'IslemeAlindi', DATEADD(day, -9, GETDATE()), 4),
('Test Talep 10', 'Onuncu test talebi', @UserId, 'Bitti', DATEADD(day, -10, GETDATE()), 2);

-- Geçen aya ait talepler
INSERT INTO Requests (Title, Message, CreatedById, Status, CreateDate, Priority, CompletionDate) VALUES
('Geçen Ay Talep 1', 'Geçen ayın ilk talebi', @UserId, 'Bitti', DATEADD(day, -15, GETDATE()), 2, DATEADD(day, -13, GETDATE())),
('Geçen Ay Talep 2', 'Geçen ayın ikinci talebi', @UserId, 'Bitti', DATEADD(day, -20, GETDATE()), 3, DATEADD(day, -18, GETDATE())),
('Geçen Ay Talep 3', 'Geçen ayın üçüncü talebi', @UserId, 'Bitti', DATEADD(day, -25, GETDATE()), 1, DATEADD(day, -23, GETDATE())),
('Geçen Ay Talep 4', 'Geçen ayın dördüncü talebi', @UserId, 'Bitti', DATEADD(day, -30, GETDATE()), 4, DATEADD(day, -28, GETDATE()));

-- Daha eski talepler (60 gün önce)
INSERT INTO Requests (Title, Message, CreatedById, Status, CreateDate, Priority, CompletionDate) VALUES
('Eski Talep 1', 'Eski talep 1', @UserId, 'Bitti', DATEADD(day, -45, GETDATE()), 2, DATEADD(day, -43, GETDATE())),
('Eski Talep 2', 'Eski talep 2', @UserId, 'Bitti', DATEADD(day, -50, GETDATE()), 3, DATEADD(day, -48, GETDATE())),
('Eski Talep 3', 'Eski talep 3', @UserId, 'Bitti', DATEADD(day, -55, GETDATE()), 1, DATEADD(day, -53, GETDATE())),
('Eski Talep 4', 'Eski talep 4', @UserId, 'Bitti', DATEADD(day, -60, GETDATE()), 4, DATEADD(day, -58, GETDATE()));

-- Kontrol sorguları
SELECT 'TOPLAM TALEP SAYISI:' as Info, COUNT(*) as Sayi FROM Requests
UNION ALL
SELECT 'BEKLEYEN:' as Info, COUNT(*) as Sayi FROM Requests WHERE Status = 'Bekliyor'
UNION ALL
SELECT 'İŞLEMDE:' as Info, COUNT(*) as Sayi FROM Requests WHERE Status = 'IslemeAlindi'
UNION ALL
SELECT 'BİTTİ:' as Info, COUNT(*) as Sayi FROM Requests WHERE Status = 'Bitti';

-- Priority dağılımı
SELECT 
    CASE Priority
        WHEN 1 THEN 'Düşük (1)'
        WHEN 2 THEN 'Normal (2)'
        WHEN 3 THEN 'Yüksek (3)'
        WHEN 4 THEN 'Kritik (4)'
        ELSE 'Bilinmiyor'
    END as Öncelik,
    COUNT(*) as Sayı
FROM Requests
GROUP BY Priority
ORDER BY Priority;

-- Son 30 günde oluşturulan talepler
SELECT 
    CONVERT(date, CreateDate) as Tarih,
    COUNT(*) as TalepSayısı
FROM Requests 
WHERE CreateDate >= DATEADD(day, -30, GETDATE())
GROUP BY CONVERT(date, CreateDate)
ORDER BY Tarih DESC;

PRINT '✅ Test verileri başarıyla oluşturuldu!'
PRINT '📊 Chart''lar artık veri gösterecek.'
PRINT '🔑 Test kullanıcı: admin@test.com (Şifre: Test123!)'
