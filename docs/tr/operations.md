<!-- translated from docs/operations.md @ 9dff23a287b2e854 – edit the German source, not this file -->

# İşletim, Hata Ayıklama, Yedekleme

## Günlükler

**Sunucu**

```bash
docker logs --tail 200 -f paco
```

Girişler (başarısız olanlar ve IP adresleriyle birlikte), hesap kilitleri, davetler, eşleştirmeler ve hatalar kaydedilir.
Günlükler otomatik olarak döner (5 × 10 MB).

**Çocuk PC'si**

`C:\ProgramData\PaCo\paco.log` (yalnızca yönetici olarak okunabilir, 2 MB'ta döner). İçinde şunlar bulunur:

- Servis başlangıcı ve sürüm, algılanan çocuk oturumları, ajan başlangıcı ve bağlantısı
- Her kilit, izin verme, çıkış yapma ve uyarı, nedeni ile birlikte
- Senkronizasyon hataları (sunucuya ulaşılamıyor …)
- Devralınan veya reddedilen kurallar

Önemli olaylar (kilitlendi, çıkış yapıldı, yanlış kod, saat değiştirildi, ajan hatası) ayrıca sunucuya
bildirilir. Çocuk için **İstatistik** sayfasında ve **Genel Bakış**'ta uyarı olarak görünürler.

**Web sitesinde:**

- **Cihazlar → 📋 Günlük** (Ebeveynler): PC'nin tüm olayları, *olası kaçınma girişimleri* saat değiştirme,
yanlış kod, kilitli program başlatma, güvenli mod, internetsiz kullanım,
oturum programını sonlandırma …) ve *teknik hatalar* için filtrelenebilir. **„Teşhis günlüğünü al“** ile PC,
`paco.log` dosyasının son girişlerini yükler (şifrelenmiş olarak saklanır, son 3 tanesi korunur).
- **Yönetim → 🩺 Cihaz Durumu** (Süper Yönetici): Tüm cihazların sürümü, son teması ve teknik hataları,
çocuk verileri olmadan.

İstemci hataları otomatik olarak sunucuya bildirilir, saatte ve cihaz başına en fazla 20 kez.

PC'de servis durumu (Yönetici PowerShell):

```powershell
Get-Service PaCo
Get-Content C:\ProgramData\PaCo\paco.log -Tail 50
```

## Sık Karşılaşılan Sorunlar

| Sorun | Neden / Çözüm |
|---|---|
| Web sitesinde cihaz „çevrimdışı“ | PC kapalı veya internet yok. Günlükte „Senkronizasyon başarısız“ ifadesini ara. Kurallar yine de geçerlidir. |
| „+15 Dk“ işe yaramıyor | PC çevrimdışı. Bunun yerine çocuğa bir **Açılış Kodu** ver. |
| Çocuk izlenmiyor | Web sitesi → Cihazlar: Windows hesabı çocuğa atanmış mı? |
| „Yönetici hakları“ uyarısı | Çocuk hesabını standart hesaba dönüştür (Ayarlar → Hesaplar → Aile ve diğer kullanıcılar). |
| Eşleştirme kodu geçersiz | 24 saat geçerlidir ve yalnızca bir kez kullanılabilir. Web sitesinden yeni bir kurulum programı indir. |
| Kurulumda SmartScreen uyarısı | Program imzalanmamış: *Daha fazla bilgi → Yine de çalıştır*. |

## İstemci Güncellemeleri

1. **Yeni sürümü yayınla** (Geliştirici): `Directory.Build.props` içinde `<Sürüm>` numarasını artır, commit yap,
etiket oluştur ve push et (`git tag v1.2.0 && git push --tags`). GitHub Actions test eder, `PaCo-Setup.exe` dosyasını
oluşturur ve SHA-256 kontrol toplamı ile birlikte bir sürüm olarak kaydeder.
Ardından geliştirici PC'sinde **imzala**: `dotnet run tools/release/sign.cs -- release 1.2.0`. Özel anahtar
yalnızca orada bulunur (Windows kullanıcısı için şifrelenmiştir); sunucu yalnızca imzalı sürümleri kabul eder –
kompromize edilmiş bir GitHub hesabı tek başına çocuk PC'lerine yazılım yükleyemez.
2. **Sunucuya çek** (Süper Yönetici): *Yönetim → GitHub'da güncellemeleri ara*. Sunucu sürümü indirir,
kontrol toplamını doğrular ve sürümü yeni kurulumlar dahil olmak üzere hemen sunar.
3. **Dağıt**: *Yönetim → Tüm cihazları güncelle* veya ebeveynler tarafından cihaz bazında
*Cihazlar → Güncellemeyi yükle* üzerinden.

Güvenlik: Çocuk PC'leri güncellemeleri **yalnızca senin sunucundan** indirir. Her güncelleme, bir manifest ile gelir
(sürüm, SHA-256, boyut), bu manifest sunucu tarafından imzalama anahtarıyla imzalanır. PC, imzayı ve kontrol
toplamını doğrular, programı atomik olarak değiştirir ve servisi yeniden başlatır. Yeni sürüm başlamazsa,
önceki sürüm otomatik olarak geri yüklenir.

## Yedekleme

`deploy/backup/backup.sh` her gece **tam kurulumu** şifreli olarak bir SMB paylaşımına (örn. ikinci bir NAS) yedekler:
PaCo dizini (`deploy/.env` dahil, tüm erişim bilgileri ve ana anahtar), veri klasörü (veritabanı – çalışır durumda
tutarlı şekilde kopyalanır –, anahtarlık, şifrelenmiş imzalama anahtarı,
ekran görüntüleri) ve ntfy verileri.

- Şifreleme: **Yedekleme Anahtarı** `~/.paco-backup-key` ile AES-256 (GPG, simetrik). Bu anahtar
  paylaşım kopyasına **asla** eklenmez. **Parola yöneticisinde sakla** – onsuz yedek geri yüklenemez.
  Açık bir misafir paylaşımı bile bu sayede yalnızca okunamaz verileri görür.
- `~/.paco-backup.conf` içindeki ayarlar, örn. `SMB_SHARE=//nas2/backup`, `SMB_DIR=PaCo-Yedek`, `KEEP_DAYS=14`.
- SMB aktarımı küçük bir Docker imajı (`deploy/backup/Dockerfile`) içinde çalışır, ana makineye hiçbir şey kurulmaz.
- Zamanlama `crontab -e` ile: `30 3 * * * /home/<kullanıcı>/paco/deploy/backup/backup.sh >> /home/<kullanıcı>/paco-yedek.log 2>&1`

## Geri Yükleme

```bash
# Backup-Datei von der Freigabe holen, dann:
gpg --batch --pinentry-mode loopback --passphrase-file ~/.paco-backup-key -d paco-2026-11-22_0330.tar.gz.gpg | tar -xzf -
# Ergebnis: paco/ (Code + deploy/.env), paco-data/, paco-ntfy/ – an ihren Platz legen, dann:
cd paco && docker compose -f deploy/docker-compose.yml up -d --build
```
