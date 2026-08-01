-- Eski JSON formatındaki audit log verilerini human-readable format'a dönüştür
-- Bu script veritabanındaki mevcut audit log kayıtlarını güncelleyecek

USE TicketManagementDB;
GO

BEGIN TRANSACTION;

-- Geçici yedek tablo oluştur (güvenlik için)
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='RequestAuditLog_Backup' AND xtype='U')
BEGIN
    SELECT * INTO RequestAuditLog_Backup FROM RequestAuditLog;
    PRINT 'Backup tablo oluşturuldu: RequestAuditLog_Backup';
END

-- 1. RequestCreated action'ları için JSON'dan human-readable'a çevir
UPDATE RequestAuditLog 
SET 
    NewValue = CASE 
        WHEN NewValue LIKE '%"Title"%' AND NewValue LIKE '%"Message"%' THEN
            'Talep başlığı: ' + 
            SUBSTRING(NewValue, CHARINDEX('"Title":"', NewValue) + 9, 
                     CHARINDEX('","', NewValue, CHARINDEX('"Title":"', NewValue)) - CHARINDEX('"Title":"', NewValue) - 9) +
            ', Öncelik: ' + 
            SUBSTRING(NewValue, CHARINDEX('"Priority":"', NewValue) + 12, 
                     CHARINDEX('"', NewValue, CHARINDEX('"Priority":"', NewValue) + 12) - CHARINDEX('"Priority":"', NewValue) - 12)
        ELSE NewValue
    END
WHERE ActionType = 'RequestCreated' 
  AND NewValue IS NOT NULL 
  AND NewValue LIKE '{%}%';

-- 2. StatusChanged action'ları için JSON'dan human-readable'a çevir  
UPDATE RequestAuditLog 
SET 
    OldValue = CASE 
        WHEN OldValue LIKE '%"Status"%' THEN
            'Durum: ' + 
            SUBSTRING(OldValue, CHARINDEX('"Status":"', OldValue) + 10, 
                     CHARINDEX('"', OldValue, CHARINDEX('"Status":"', OldValue) + 10) - CHARINDEX('"Status":"', OldValue) - 10)
        ELSE OldValue
    END,
    NewValue = CASE 
        WHEN NewValue LIKE '%"Status"%' THEN
            'Durum: ' + 
            SUBSTRING(NewValue, CHARINDEX('"Status":"', NewValue) + 10, 
                     CHARINDEX('"', NewValue, CHARINDEX('"Status":"', NewValue) + 10) - CHARINDEX('"Status":"', NewValue) - 10)
        ELSE NewValue
    END
WHERE ActionType = 'StatusChanged' 
  AND (OldValue LIKE '{%}%' OR NewValue LIKE '{%}%');

-- 3. RequestAssigned action'ları için JSON'dan human-readable'a çevir
UPDATE RequestAuditLog 
SET 
    OldValue = CASE 
        WHEN OldValue LIKE '%"AssignedToId"%' THEN
            'Atanan kişi: ' + 
            CASE 
                WHEN CHARINDEX('"AssignedToId":null', OldValue) > 0 THEN 'Atanmamış'
                ELSE SUBSTRING(OldValue, CHARINDEX('"AssignedToId":"', OldValue) + 16, 36)
            END
        ELSE OldValue
    END,
    NewValue = CASE 
        WHEN NewValue LIKE '%"AssignedToId"%' THEN
            'Atanan kişi: ' + 
            CASE 
                WHEN CHARINDEX('"AssignedToId":null', NewValue) > 0 THEN 'Atanmamış'
                ELSE SUBSTRING(NewValue, CHARINDEX('"AssignedToId":"', NewValue) + 16, 36)
            END
        ELSE NewValue
    END
WHERE ActionType = 'RequestAssigned' 
  AND (OldValue LIKE '{%}%' OR NewValue LIKE '{%}%');

-- 4. RequestUpdated action'ları için genel temizlik
UPDATE RequestAuditLog 
SET 
    OldValue = CASE 
        WHEN OldValue LIKE '{%}%' THEN 'Eski değerler kaydedildi'
        ELSE OldValue
    END,
    NewValue = CASE 
        WHEN NewValue LIKE '{%}%' THEN 'Yeni değerler uygulandı'
        ELSE NewValue
    END
WHERE ActionType = 'RequestUpdated' 
  AND (OldValue LIKE '{%}%' OR NewValue LIKE '{%}%');

-- 5. RequestCanceled action'ları için JSON temizliği
UPDATE RequestAuditLog 
SET 
    NewValue = CASE 
        WHEN NewValue LIKE '%"Status":"Iptal"%' THEN 'Durum: İptal Edildi'
        WHEN NewValue LIKE '{%}%' THEN 'Talep iptal edildi'
        ELSE NewValue
    END
WHERE ActionType = 'RequestCanceled' 
  AND NewValue LIKE '{%}%';

-- Güncellenme istatistikleri
DECLARE @updatedCount INT;
SELECT @updatedCount = COUNT(*) 
FROM RequestAuditLog 
WHERE (OldValue NOT LIKE '{%}%' OR OldValue IS NULL) 
  AND (NewValue NOT LIKE '{%}%' OR NewValue IS NULL);

PRINT 'Güncellenen kayıt sayısı: ' + CAST(@updatedCount AS VARCHAR(10));

-- Hala JSON formatında kalan kayıtları kontrol et
SELECT ActionType, COUNT(*) as JSONCount
FROM RequestAuditLog 
WHERE OldValue LIKE '{%}%' OR NewValue LIKE '{%}%'
GROUP BY ActionType;

COMMIT TRANSACTION;

PRINT 'Audit log güncellemesi tamamlandı!';
PRINT 'Backup tablo: RequestAuditLog_Backup (gerektiğinde geri yüklemek için)';
