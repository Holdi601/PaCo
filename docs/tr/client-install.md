<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Çocuk bilgisayarını kurma (Ebeveynler için rehber)

Süre: yaklaşık 5 dakika. Çocuğun PC'sine ve bu PC üzerindeki **Yönetici Hesabı**na ihtiyacın var.

## Öncesinde kontrol et

- **Çocuğun kendi Windows hesabı var** ve bu hesap **yönetici değil**. Kurulum programında, işaretli bir yönetici çocuk hesabını standart hesaba dönüştürebilirsin.
- PC üzerindeki bir **Yönetici Hesabı**nın şifresini biliyorsun (örneğin kendi hesabın). Çocuğun bu şifreyi bilmemeli.
- Önerilen: Windows ayarlarında, iki sistemin çakışmaması için çocuğa ait Microsoft Aile kısıtlamalarını kaldır.

## Kurulum

1. Çocuk PC'sinde **Yönetici Hesabı** ile oturum aç, çocuğun hesabıyla değil.
2. PaCo web sitesini aç → **Cihazlar** → **Kurulum programını indir**.
   Dosya zaten sunucu adresini ve tek kullanımlık bir eşleştirme kodu (24 saat geçerli) içeriyor.
3. `PaCo-Setup.exe` dosyasını başlat ve Windows'un „Değişikliklere izin verilsin mi?“ sorusuna **Evet** yanıtını ver.
   Eğer „Bilgisayar Windows tarafından korundu“ mesajı görünürse: **Daha fazla bilgi → Yine de çalıştır** seçeneğini kullan.
4. **Bağlan** butonuna tıkla.
5. Her Windows hesabının hangi çocuğa ait olduğunu seç veya yetişkinler için „çocuk yok“ seçeneğini işaretle.
6. **Güvenlik Kontrolü**: PaCo, çocuk hesabının standart hesap olup olmadığını, yönetici hesaplarının şifrelerinin bulunup bulunmadığını,
   antivirüs, güvenlik duvarı ve SmartScreen'in çalışıp çalışmadığını vb. kontrol eder. „Önerilen düzeltmeleri otomatik olarak uygula“ kutucuğu işaretlendiğinde
   PaCo kendi başına düzeltebildiği şeyleri düzeltir. **Otomatik olmayan kırmızı noktaları lütfen kendin hallet**, özellikle her yönetici hesabı için bir şifre belirle.
7. **Yükle**. Bitti.

Ardından web sitesinde **Telefon Bildirimleri** altında ntfy uygulamasını kur, böylece uyarılar anında telefonuna gelir.

Kurallar oturum açmış tüm çocuklar için hemen geçerlidir ve diğer herkes için bir sonraki oturum açma sırasında geçerli olur.

## Çocuğun gördüğü şeyler

- Sağ alttaki bilgi alanında bir kalkan simgesi. Fareyi üzerine getirince kalan süreyi gösterir.
- Süre dolmadan 10, 5 ve 1 dakika önce uyarılar.
- Süre dolduğunda, ayara göre:
  - **Kilit Ekranı**: Ses kapanır ve siyah bir ekran belirir. Devam etmek yalnızca ebeveynlerin verdiği bir açma koduyla veya web sitesi üzerinden ek süre alarak mümkündür. Çocuk oradan oturumu kapatabilir de.
  - **Oturumu Kapat**: Ses kapanır ve çocuğun oturumu kapatılır. Tekrar oturum açtığında, bir açma kodu girmek için 60 saniyesi vardır.

## Açma Kodu

Web sitesinde çocuk için: **Açma Kodu → Süre seç → Oluştur**. 10 haneli kodu çocuğa söylersin,
örneğin telefonla. Kod yalnızca bugün, yalnızca bu çocuk ve yalnızca bir kez geçerlidir ve PC üzerinde
**internetsiz olarak da çalışır**. 5 yanlış girişten sonra giriş birkaç dakikalığına engellenir.

## Güncelleme / Kaldırma

- **Güncelleme**: Yeni kurulum programını yönetici hesabında başlat ve **Güncelle** seçeneğini seç. Tüm
  ayarlar korunur.
- **Kaldırma**: Önce web sitesinde **Cihazlar → Cihazı kaldır** seçeneğini seç. Ardından PC'de yönetici hesabında
  *Ayarlar → Uygulamalar → PaCo Çocuk Koruma → Kaldır* yoluyla kaldır.

## Daha fazla güvenlik için ipuçları

- Bir **BIOS/UEFI şifresi** belirle ve USB'den önyüklemeyi devre dışı bırak. Aksi takdirde, teknik açıdan yetkin bir çocuk
  BIOS'taki saati değiştirebilir veya başka bir sistem başlatabilir.
- Hiçbir çocuk yönetici hesabının şifresini bilmez.
- Web sitesinde **Kurallar → İnternet** altında „Diğer tarayıcıları engelle“ seçeneğini aç.
