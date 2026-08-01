# ⚠️ UYARI: SQL SCRIPTLERI KULLANICI VERILERINI SILER!

## Tehlikeli SQL Dosyaları

Bu klasörde bulunan aşağıdaki SQL dosyaları **TÜM KULLANICI VERILERINI** siler:

- `clear-users.sql` - Tüm kullanıcıları siler
- `reset-users.sql` - Tüm kullanıcıları siler ve varsayılan admin/yetkili kullanıcılarını yeniden oluşturur

## ⛔ ÇALIŞTIRMAYIN!

Bu dosyaları **KESİNLİKLE** çalıştırmayın:
- Üretim ortamında
- Gerçek kullanıcı verileri varken
- Test edilmemiş ortamlarda

## Güvenlik Önerileri

1. Bu dosyaları güvenli bir yere taşıyın
2. Yalnızca development ortamında kullanın
3. Çalıştırmadan önce veritabanını yedekleyin
4. Admin ile konuşmadan kullanmayın

## Sorun Giderme

Eğer kullanıcılar gözükmüyorsa:

1. UserManagement sayfasında "Tanılama" butonuna tıklayın
2. "Yenile" butonunu kullanın  
3. Log dosyalarını kontrol edin
4. Bu SQL scriptlerinin çalıştırılıp çalıştırılmadığını kontrol edin

---
**Bu uyarıyı ciddiye alın! Veri kaybı geri alınamaz.**
