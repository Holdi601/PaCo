<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# Sunucuyu kurma

PaCo sunucusu, Linux tabanlı bir ev sunucusunda/NAS'ta Docker konteyneri olarak çalışır. Kendisi HTTPS konuşur, bir
ters vekil sunucu (reverse proxy) gerekmez.

> **Daha kolay yol:** Windows (Docker Desktop) ve Linux için hazır bir imaj ve DuckDNS adresini, Let's Encrypt sertifikasını,
> UPnP port yönlendirmesini, push bildirimlerini ve ilk erişimi otomatik olarak kuran bir kurulum betiği mevcuttur:
> [deploy/easy](easy-setup.md) (her sürümde `PaCo-Server-Einfach.zip` olarak bulunur). Buradaki rehber,
> örneğin kendi sertifikanızla kullanmak isterseniz, manuel kurulum yoludur.

## Gereksinimler

- Docker ve Docker Compose içeren Linux sunucusu
- Sunucunun internet üzerinden erişilebilir olduğu bir adres, örneğin DuckDNS gibi DynDNS
- Bu adres için PEM dosyaları olarak geçerli bir TLS sertifikası (sertifika zinciri ve özel anahtar), örneğin DNS doğrulaması ile
  `acme.sh` aracılığıyla Let's Encrypt'ten alınmış
- Yönlendiricide sunucuya yönlendirilmiş boşta olan bir TCP portu (varsayılan: `8790`)

> Bir sertifika **isim** için geçerlidir, port için değil. Alan adınız için zaten bir sertifikanız varsa, örneğin başka bir
> hizmet için, PaCo aynı dosyaları **yalnızca okuma** erişimiyle kullanabilir.

## 1. Kodu edinme ve yapılandırma

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| Değişken | Açıklama |
|---|---|
| `PACO_PUBLIC_URL` | Çocuk bilgisayarlarının sunucuya ulaşmak için kullandığı adres, örneğin `https://benimadim.duckdns.org:8790` |
| `PACO_PORT` | Ana makinedeki port (yönlendirici bu porta yönlendirir) |
| `PACO_TLS_DIR` | PEM dosyalarının bulunduğu klasör (salt okunur olarak bağlanır) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | Bu klasördeki sertifika zinciri ve anahtarın dosya adları |
| `PACO_DATA_DIR` | Veri klasörü (veritabanı, imzalama anahtarı). **Yedekleyin!** |
| `PACO_UID` / `PACO_GID` | Veri klasörüne sahip olan ve TLS dosyalarını okuma izni bulunan kullanıcı (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **Ana anahtar** (`openssl rand -base64 32`). Kaydedilen tüm gizli bilgileri şifreler (2FA, acil durum kodları, aile anahtarı, imzalama anahtarı). Bilinçli olarak veri klasöründe **bulunmaz** – bu sayede veri klasörünün tek başına bir kopyası işe yaramaz. Ayrıca bir parola yöneticisinde saklayın. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. Başlatma

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

İlk derleme birkaç dakika sürer. Sunucuyu **ve** Windows kurulum programını derler.

İlk başlatmada sunucu, veri klasöründe **imzalama anahtarını** `policy-signing-key.pem` oluşturur. Tüm çocuk bilgisayarları
tam olarak bu anahtara güvenir. Anahtar kaybolursa tüm cihazların yeniden eşleştirilmesi gerekir, bu yüzden yedeklere
dahil edilmelidir (bkz. [İşletim](operations.md)).

## Push bildirimleri (ntfy)

Compose yığını ayrıca kendi [ntfy](https://ntfy.sh) sunucusunu başlatır (`paco-ntfy` konteyneri). Bir kez:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

Anonim kullanıcılar yalnızca **okuyabilir**, gönderim sadece PaCo'nun token'ı ile yapılır. Her aile gizli, rastgele bir
konu alır. Ebeveynler uygulamayı web sitesindeki **Telefon Bildirimleri** üzerinden kurar (QR kodlu talimat).

## İsteğe bağlı: Ev ağındaki bekçi

Çocuk bilgisayarları (en azından bazen) **sunucuyla aynı ağdaysa**, küçük bir ek konteyner
(`paco-lan-watch`), bir PC'nin orada açık olduğu ancak PaCo'nun sessiz kaldığı durumlarda bildirim gönderebilir – örneğin
cihaz kapatılmışsa veya başka bir işletim sistemi başlatılmışsa. Ebeveynler 15 dakika sonra bir push bildirimi alır
(cihaz bazında devre dışı bırakılabilir). Başka ağlardaki PC'ler için bekçi işe yaramaz – bunun yerine birkaç gün boyunca
iletişim kurulmadığında uyarı verilir.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

Nasıl çalışır: Bekçi, her dakika ARP ile ağda hangi donanım adreslerinin (MAC) yanıt verdiğini sorar – Windows güvenlik
duvarının arkasında bile olsa açık olan her cihaz ARP'ye yanıt verir. Bu nedenle yalnızca `NET_RAW` yetkisiyle ana makine
ağında çalışır ve sadece adres listesini (token ile birlikte) PaCo'ya gönderir. PaCo, bu listeyi kendi PC'lerinin bildirdiği
adreslerle karşılaştırır ve diğer cihazlar hakkında hiçbir şey saklamaz. Uyku moduna geçmeden önce PC kısa süreliğine
ağdan ayrılır; böylece uyku sırasında yanıt vermeye devam eden bir ağ kartı yanlış alarm üretmez.
`PaCo__LanSilentMinutes` ile bekleme süresi değiştirilebilir.

## 3. Yönlendirici

`PACO_PORT` (web sitesi, varsayılan 8790) ve `PACO_NTFY_PORT` (push, varsayılan 8792) TCP portlarını sunucuya yönlendirin.
Dışarıdan test edin, örneğin Wi-Fi olmadan telefondan:
`https://<adres>:8790` giriş sayfasını göstermeli ve geçerli bir kilit simgesi bulunmalıdır.

## 4. Süper yönetici oluşturma

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

Çıktıda **geçici bir parola** yer alır. İlk girişte şunları yapmalısınız:

1. Kendi parolanızı belirleyin (en az 12 karakter) ve
2. Bir kimlik doğrulayıcı uygulaması kurun (Google Authenticator, Microsoft Authenticator, Aegis …) ve acil durum kodlarını not edin.

Erişim mi kayboldu? `admin-reset` parolayı ve 2FA'yı sıfırlar:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. Ebeveynleri davet etme

**Yönetim → Ebeveyn Davet Et**: Ad, e-posta ve aileyi (yeni veya mevcut) girin ve oluşturulan bağlantıyı
örneğin mesajlaşma uygulamasıyla gönderin. Bağlantı 7 gün geçerlidir ve yalnızca bir kez çalışır. Bu sayede ebeveynler
parolalarını belirler ve 2FA'yı kurar.

## Güncellemeler

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

Veritabanı değişiklikleri başlatmada otomatik olarak uygulanır. Çocuk bilgisayarlarını güncellemek için yeni kurulum
programını PC'de çalıştırın ve **Güncelle** seçeneğini seçin (bkz. [Çocuk PC](client-install.md)).
