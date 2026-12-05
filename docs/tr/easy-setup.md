<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Sunucusu – Kolay Kurulum

Teknik bilgisi olmayan ebeveynler için: Sunucu, mümkün olduğunca sürekli açık kalan bir PC veya küçük bir ev sunucusunda çalışır
(Windows PC, Linux bilgisayar, Raspberry Pi 4/5, Docker destekli NAS). Bir betik gerekli tüm bilgileri sorar. Adres, sertifika,
port yönlendirme ve anlık bildirimleri kendisi ayarlar.

## İhtiyacın Olanlar

- **Docker**: Windows'ta [Docker Desktop](https://www.docker.com/products/docker-desktop/), Linux'ta Compose içeren Docker
- **Ücretsiz bir DuckDNS hesabı**: [duckdns.org](https://www.duckdns.org), örneğin Google veya GitHub ile giriş yap.
  Orada bir isim oluştur, örneğin `familie-mueller-paco`, ve **Token**'i kopyala.
  - **Zaten Home Assistant için DuckDNS kullanıyor musun?** O zaman aynı Token'i kullan ve PaCo için kolayca *ikinci* bir isim
    oluştur (ücretsiz olarak en fazla 5 isim). Home Assistant aynen çalışmaya devam eder.
- **UPnP destekli bir router**, ya da iki portu manuel olarak açman gerekir (aşağıya bakın).

## Kurulum

1. Bu klasörü kalıcı olarak bir yere kaydet, örneğin `C:\PaCo-Server` veya `~/paco-server`.
2. Başlat:
   - **Windows**: **`setup.cmd`** dosyasına çift tıkla
   - **Linux**: `sh setup.sh`
3. DuckDNS adını, Token'i ve e-posta adresini gir. 2–5 dakika sonra betik PaCo sayfasının adresini
   ve geçici şifreni gösterir.
4. **Önemli:** `.env` dosyasının içeriğini şifre yöneticine kopyala. Anahtarı içerir.

Ardından PaCo sayfasında oturum aç, çocukları ekle ve PaCo'yu onların PC'lerine kur.

## Router

Betik **8790** (PaCo) ve **8792** (Push) portlarını UPnP üzerinden açar. Bu işe yaramazsa:

- **FRITZ!Box**: *Ev Ağı → Ağ → Ağ Ayarları →* "UPnP üzerinden durum bilgilerini ilet" seçeneğini etkinleştir
  ve *İnternet → Erişim İzinleri →* altında sunucu PC için "Bu cihazın kendi port yönlendirmelerini yapmasına izin ver" seçeneğini işaretle.
  Ya da orada bu PC için iki port yönlendirmesini (TCP 8790 ve 8792) manuel olarak oluştur.
- **Diğer routerlar**: Kullanım kılavuzunda "UPnP" veya "Port Yönlendirme" terimlerini ara.
- Betik **"kendi genel IPv4 adresi yok"** hatası verirse (DS-Lite/CGNAT, örneğin bazı kablo ve fiber bağlantılarında),
  sunucuya dışarıdan erişilemez. Servis sağlayıcıdan genel bir IPv4 adresi talep et; bu genellikle ücretsizdir.

## Bilmende Fayda Var

- **Güncellemeler**: `setup.cmd` veya `setup.sh` dosyasını tekrar çalıştır. Yeni imaj indirilir, ayarlar korunur.
- **Sunucu PC açık kalmalıdır.** Kapalıysa, çocukların PC'lerinde en son bilinen kurallar geçerli olmaya devam eder.
  Değişiklikler ve bildirimler ancak sunucu tekrar çalıştığında ulaşır. Windows'ta güç planında uyku modunu
  kapat. Docker Desktop, Windows oturum açıldıktan sonra otomatik olarak başlar.
- **Veriler** Docker volume'lerinde (`paco-server_paco-data` vb.) bulunur, bu klasörde değil. Yalnızca `docker compose down -v` ile silinir.
- **Sorunlar**: `docker compose logs duckdns` adresi ve sertifikayı gösterir, `docker compose logs paco` sunucuyu gösterir.
