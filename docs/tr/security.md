<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# Güvenlik Konsepti

PaCo iki rakip senaryosunu göz önünde bulundurur: **İnternetten gelen saldırganlar** (sunucu herkese açık erişime sahiptir) ve
**PC başındaki çocuk** (standart Windows hesabı, teknik meraklı, PC'ye fiziksel erişimi var).

## Sunucu

| Önlem | Uygulama |
|---|---|
| İletim | Yalnızca HTTPS (Let's Encrypt sertifikası ile kendi Kestrel-TLS'i, yenilemede otomatik yeniden yükleme), HSTS |
| Giriş | ASP.NET Core Identity, PBKDF2 parola hash'leri, Parola ≥ 12 karakter |
| 2FA | TOTP (RFC 6238, örn. Google Authenticator), tüm hesaplar için **zorunlu**, 8 acil durum kodu |
| Kaba Kuvvet Saldırısı | 5 hatalı denemeden sonra hesap kilidi (15 dk), giriş sayfaları ve cihaz API'sinde IP hız sınırı |
| Hesaplar | Kendi kendine kayıt yok. Hesaplar yalnızca CLI (Süper Yönetici) veya davet bağlantısı (7 gün, tek kullanımlık) ile oluşturulur. |
| Oturumlar | `__Host-`, `Secure`, `HttpOnly`, `SameSite=Strict` çerezleri; tüm formlar için Anti-Forgery-Token; "her yerden çıkış yap" |
| Müşteri Ayrımı | **Her** aile tablosunda `FamilyId` üzerinde global EF-Core sorgu filtresi (varsayılan: hiçbir şey görünmez), ayrıca `SaveChanges` içinde yazma koruması, testlerle birlikte |
| Tarayıcı Koruması | Katı İçerik Güvenliği Politikası (satır içi script yok), `X-Frame-Options: DENY`, `nosniff`, `no-referrer` |
| Cihazlar | Her cihaz için kendi rastgele token'ı (256 bit), yalnızca SHA-256 hash'i saklanır. Eşleştirme kodu tek kullanımlık, 24 saat geçerli. |
| Konteyner | Root olmayan kullanıcı olarak çalışır, salt-okunur dosya sistemi, `no-new-privileges`, tüm yetenekler kaldırılmıştır |

## Alarmlar, Ekran Görüntüleri, Push Bildirimleri

| Konu | Uygulama |
|---|---|
| Veri Tasarrufu | Anahtar kelimeler **PC üzerinde** kontrol edilir. Sunucuya yalnızca en fazla 300 karakterlik kesit içeren eşleşmeler gider, asla tüm sohbetler değil. Keylogger yoktur. |
| Ekran Görüntüleri | Yalnızca ebeveynlerin açıkça tıklaması durumunda alınır. ASP.NET Data Protection ile **şifrelenerek** `wwwroot` dışına kaydedilir ve 7 gün sonra silinir. Erişim yalnızca aile filtresi olan oturum açılmış bir sayfa üzerinden yapılır: Başka birine ait veya tahmin edilen bir ID "bulunamadı" sonucunu verir. |
| ID'ler | Rastgele GUID'ler (122 bit). Bilinen bir ID bile erişim sağlamaz (aile filtresi, test edilmiştir). |
| Yükleme | Cihazlar yalnızca kendi ailesinin açık taleplerine ve kendi çocuğu için yükleyebilir, yalnızca JPEG, maks. 6 MB. |
| Push | Kendi ntfy sunucusu: anonim olarak yalnızca okuma, gönderim yalnızca PaCo'nun token'ı ile yapılır. Her aile için konu gizlidir (128 bit) ve döndürülebilir. iPhone bildirimleri ntfy.sh üzerinden içerik taşımaz. |

## Çocuk PC'si

| Çocuğun saldırısı | Karşı önlem |
|---|---|
| Programı sonlandırma (Görev Yöneticisi) | Hizmet ve oturum ajanı **SYSTEM** olarak çalışır; standart bir hesap bunları sonlandıramaz. Hizmet, çökme durumunda otomatik olarak yeniden başlar. |
| Hizmeti durdurma / kaldırma | Yönetici hakları gerektirir. Kaldırma işlemi sırasında ebeveynler bilgilendirilir. Bir PC hiç açılmazsa (örneğin PaCo kapatılmışsa), ayarlanabilir bir gün sayısından sonra ebeveynlere bir push bildirimi gönderilir (varsayılan 7, cihaz başına) ve PC tekrar göründüğünde ikinci bir bildirim daha gelir. PC sunucunun ağındaysa, ev ağındaki isteğe bağlı bekçi, PC'nin açık olduğunu ancak PaCo'nun sessiz kaldığını zaten 15 dakika içinde algılar. |
| Kural dosyasını düzenleme | `C:\ProgramData\PaCo` klasörü yalnızca SYSTEM/yöneticiler tarafından okunabilir. Kurallar ayrıca **sunucu tarafından imzalanmıştır** (ECDSA P-256); değiştirilmiş veya yabancı kurallar reddedilir. |
| Cihaz verilerini kopyalama | `device.bin`, DPAPI ile bu PC'ye bağlı olarak şifrelenmiştir. |
| İnternet bağlantısını kesme | Kurallar **çevrimdışı** olarak da geçerlidir. Süre yerel olarak sayılır ve daha sonra raporlanır. Çevrimdışıyken, ebeveynlerin bir açma kodu vermesi dışında **ekstra** süre verilmez. |
| Saat / saat dilimi değiştirme | Standart hesaplar saati ayarlayamaz. Saat dilimi göz ardı edilir (aile saat dilimi geçerlidir). Geri alınmış saatler raporlanır; çevrimiçi olduğunda sunucu saati kullanılır. |
| Yanlış sunucu (DNS/hosts yönlendirmesi, kendi proxy'si, daha fazla süre veren "yer tutucu sunucu") | Bağlantı, normal sertifika doğrulamasıyla TLS'dir; sunucu adresi `C:\ProgramData\PaCo` içinde korumalıdır ve hosts dosyası yalnızca yöneticiler tarafından değiştirilebilir. Ayrıca şunlar geçerlidir: Kurallar, ek süre ve güncellemeler eşleştirme sırasında kaydedilen **sunucu anahtarıyla imzalanmıştır** ve **sunucu saati** de yalnızca imzalı olarak, cihaza ve ilgili isteğin rastgele bir sayısına (nonce) bağlı olarak kabul edilir – yanlış bir sunucu ne kuralları ne saati taklit edebilir ne de eski yanıtları tekrarlayabilir. İmzasız saat verileri atılır ve ebeveynlere bildirilir. |
| Açma kodunu tahmin etme | 100.000 olasılık, 5 hatalı denemeden sonra 60 dakikaya kadar üstel kilit. Kodlar yalnızca bir çocuk, bir gün ve bir kez geçerlidir. |
| Kilit ekranını atlama (Alt+Tab, Win tuşu, Görev Yöneticisi) | Kilit ekranı **kendi Windows masaüstünde** çalışır. Çocuğun programları orada erişilemez değildir ve bir bekçi anında geri döner. |
| Oturum ajanını sabotaj etme | Kilit ekranı görüntülenemiyorsa, çocuk **oturumu kapatılır** (fail closed). |
| Güvenli Mod (örneğin Shift + Yeniden Başlat → Sorun Giderme → Başlangıç Ayarları, yönetici şifresi olmadan çalışır) | Hizmet, güvenli mod için (ağlı ve ağsız) kaydedilmiştir ve orada da aynı şekilde kilitler – test VM'sinde doğrulanmıştır. Ebeveynlere PC'nin güvenli modda başlatıldığı bildirilir. |
| Sistem araçları (Kayıt Defteri Düzenleyici, Komut İstemi, PowerShell, Betik Hostları, winget) | Çocuğun hesabındaki Windows kullanıcı ilkeleri (Grup İlkesi Düzenleyicisinde olduğu gibi): `DisableRegistryTools`, `DisableCMD` (toplu iş dosyaları çalışmaya devam eder), PowerShell betikleri kapalı, Windows Script Host kapalı, ayrıca tüm engellenen programlarla `DisallowRun` – Windows başlatmayı bir mesajla reddeder. Yine de başlayan her şeyi PaCo sonlandırır. Her araç web sitesinde tek tek engellenebilir ve tekrar serbest bırakılabilir; ilgili ilke otomatik olarak uygulanır. Anahtarlar çocuk için yalnızca okunabilir durumdadır; hesap artık bir çocuk hesabı olmadığında veya PaCo kaldırıldığında, PaCo tam olarak kendi değerlerini geri alır. |
| Uygulamaları kendin kurma (Microsoft Store, winget) | Store ve winget varsayılan olarak engellenmiştir (web sitesinde çocuk başına devre dışı bırakılabilir). "Store'u devre dışı bırak" Windows ilkesi yalnızca Enterprise/Education sürümlerinde etkili olduğundan, PaCo Store uygulamasını kendisi engeller. |
| Engellenen programın adını değiştirme | Ayrıca Exe'nin sürüm bilgilerinden orijinal dosya adı kontrol edilir. |
| Başka tarayıcı / Gizli mod | Edge, Chrome ve Firefox için tarayıcı ilkeleri (engelleme listeleri, SafeSearch, InPrivate yok). Diğer tarayıcılar engellenebilir. Kayıt defteri anahtarları çocuk için yalnızca okunabilir durumdadır. |
| Birden fazla hesap / kullanıcı değiştirme | Her oturum ayrı ayrı izlenir. Yeni Windows hesapları web sitesinde görünür. |

## Güvenlik Denetimi (Kasım 2026)

Sunucunun bir sızma testi (web sitesi, hesaplar, aile ayrımı, cihaz arayüzü) ve Windows istemcisinin sertleştirme denetimi kritik açıklar ortaya çıkarmadı; aile ayrımı, CSRF koruması, XSS koruması ve güvenlik başlıkları tüm testlere dayanıklı kaldı. Düzeltmeler arasında şunlar yer alır:

- İstemcinin yerel kütüphaneleri, herkes tarafından yazılabilir olan `C:\Windows\Temp` yerine korumalı `C:\ProgramData\PaCo\bundle` dizinine açılır (önceden bir SYSTEM işlemine DLL enjekte edilmesi mümkün olabilirdi).
- Rastgele adlandırılmış ve yalnızca SYSTEM erişimine açık bir masaüstünde kilit ekranı; hizmet onay istemezse çocuk oturumu kapatılır. Kilit sırasında bağlantı koparsa yine oturum kapatılır.
- Veri klasörü: İlk kurulumda oluşturulur ve her başlatmada temizlenir (yabancı sahiplikler, kendi izinleri, kısayollar). Güncellemeler: Kısayollar takip edilmez, boyut sınırlıdır, dosya başlatmaya kadar kilitlidir.
- İmzalı belgelerin bir türü vardır (kurallar, güncelleme, saat) ve birbirleriyle değiştirilemezler.
- Erişim kodları: Aile başına değil, çocuk başına anahtar; bir PC yalnızca kendi çocuklarının anahtarlarını alır.
- Sunucu: Cihaz şablonları yalnızca basit yer tutucular içeren bilinen metinler olarak kabul edilir (önceden sayfaları kilitleyebilirlerdi), cihaz verileri için miktar sınırlamaları ve saklama süreleri, kimlik doğrulayıcı kodları yalnızca bir kez geçerli, oturumlar sunucu tarafında yönetilir (çıkış gerçekten sonlandırır), mevcut hesaplara dair çıkarımlar yapılamaz, sunucu operatörü biri davet ettiğinde veya erişim bağlantısı oluşturduğunda aileye bildirim gönderilir, veri okunmadan önce cihaz kimlik doğrulaması yapılır.
- Düzenli olarak: CodeQL analizi ve savunmasız paket kontrolü (GitHub Actions, haftalık), Dependabot.

Ayrıca uygulandı (Kasım 2026):

- **Yayın imzası** çevrimdışı bir anahtarla (yalnızca geliştirici PC'sinde); sunucu yalnızca imzalı yayınları kabul eder.
- **Şifreli gizli veriler**: 2FA anahtarları, acil durum kodları, aile anahtarları ve imza anahtarları yalnızca şifreli olarak saklanır; anahtarlık `.env` içindeki master anahtarla şifrelenmiştir (veri klasöründe değil).
  Parolalar zaten geri döndürülemez hash olarak saklanır – sunucu operatörü bile bunları okuyamaz.
- Yeni acil durum kodları veya kimlik doğrulayıcı uygulamasının yeniden kurulması için **yeniden parola sorulması**.
- Süper yönetici yalnızca **parolayı**, yalnızca **2FA'yı** veya **her ikisini de** sıfırlayabilir. Bir parola bağlantısı hesabı asla tek başına açmaz (2FA gerekli kalır); aile her seferinde bir anlık bildirim alır.
- İkinci bir NAS'a **şifreli gece yedeklemesi** (bkz. docs/operations.md).

## Bilinen Sınırlamalar

- **Yönetici veya BIOS bilgisiyle fiziksel erişim** (USB'den önyükleme, BIOS saatini ileri alma) her yazılım çözümünü devre dışı bırakabilir. Bu nedenle bir BIOS parolası ve gizli bir yönetici parolası gereklidir.
- **Öğrenme süresi**, öğrenme uygulamalarını program adı ve program açıklamasından, öğrenme web sitelerini tarayıcının adres çubuğundan tanır. Bir oyunun program açıklamasını bilinçli olarak değiştiren biri onu bir öğrenme uygulaması gibi gösterebilir.
- **Öğrenme modu**: PaCo yalnızca çocuk hesabına ait pencereli programları, bilgi alanında bilinen müzik ve sesli kitap oynatıcılarını ve başlangıçta tüm tarayıcıları kapatır. Penceresiz arka planda çalmaya devam eden bilinmeyen bir oynatıcı algılanmaz. Firefox "yalnızca öğrenme sayfaları" ayarını ancak yeniden başlatıldıktan sonra uygular (PaCo, öğrenme modu başladığında bunu tetikler). PaCo tekil sayfaları adres çubuğundan tanır; bir sayfa içsel olarak başka içeriklere geçerse (örneğin farklı bir YouTube videosu), sekme kapatılır.
- **Birden fazla PC aynı anda çevrimdışı**: Her PC diğerlerinin kullanımını yalnızca son bağlantıya kadar bilir.
- **Web filtreleri** Edge, Chrome ve Firefox'ta çalışır. Ağ genelinde bir filtre (tüm cihazlar, telefonlar dahil) için AdGuard Home gibi bir DNS filtresi ayrıca kullanılabilir.
- **Bilinçli olarak engellenmeyen**, PC'nin kullanılabilir kalması için: Görev Yöneticisi, Ayarlar/Kontrol Paneli, Çalıştır iletişim kutusu ve kullanıcı klasöründeki programlar (AppLocker/Yazılım kısıtlaması Roblox, Minecraft veya Discord gibi oyunları engellerdi). Bir çocuk Görev Yöneticisi ile yalnızca kendi programlarını kapatabilir, PaCo'yu değil.
- Kurulum programı kod imzalı değildir, bu nedenle Windows SmartScreen bir uyarı gösterir.

## Güvenlik Açığı Bildirme

Lütfen herkese açık bir Issue olarak değil, doğrudan depo operatörüne bildirin.
