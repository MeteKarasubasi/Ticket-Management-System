@echo off
echo ================================================
echo TICKET MANAGEMENT SYSTEM - TEST SETUP
echo ================================================

echo.
echo 1. Projeyi derleniyor...
echo.

cd TicketManagementSystem
dotnet build

if %ERRORLEVEL% neq 0 (
    echo HATA: Proje derlenemedi!
    pause
    exit /b 1
)

echo.
echo 2. Veritabanı güncelleniyor...
echo.

dotnet ef database update --project TicketManagement.UI

if %ERRORLEVEL% neq 0 (
    echo UYARI: Migration sorunu olabilir. El ile SQL script çalıştırın.
)

echo.
echo 3. Test verilerini yüklemek için sample-data.sql dosyasını SQL Server'da çalıştırın.
echo.

echo ================================================
echo KURULUM TALİMATLARI:
echo ================================================
echo.
echo 1. SQL Server Management Studio'yu açın
echo 2. sample-data.sql dosyasını açın
echo 3. Script'i TicketManagement database'inde çalıştırın
echo 4. Projeyi çalıştırın: dotnet run --project TicketManagement.UI
echo.
echo TEST KULLANICILARI:
echo - admin@test.com (Şifre: Test123!)
echo - yetkili1@test.com (Şifre: Test123!)
echo - mehmet@test.com (Şifre: Test123!)
echo.
echo ================================================

pause
