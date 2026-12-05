<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – かんたんセットアップ

技術知識のない保護者向け：サーバーは、Windows PC、Linuxマシン、Raspberry Pi 4/5、Docker対応NASなど、できるだけ常時稼働しているPCや小型のホームサーバーで動作します。スクリプトが必要な情報をすべて尋ねます。アドレス、証明書、ポート開放、プッシュ通知の設定も自動で行います。

## 必要なもの

- **Docker**: unter Windows [Docker Desktop](https://www.docker.com/products/docker-desktop/), unter Linux Docker mit Compose
- **Ein kostenloses DuckDNS-Konto**: [duckdns.org](https://www.duckdns.org), Anmeldung z. B. mit Google oder GitHub.
  Dort legst du einen Namen an, z. B. `familie-mueller-paco`, und kopierst den **Token**.
  - **Du hast schon DuckDNS für Home Assistant?** Dann nimm denselben Token und lege einfach einen *zweiten* Namen für
    PaCo an (bis zu 5 Namen sind kostenlos). Home Assistant läuft unverändert weiter.
- **Einen Router mit UPnP**, oder du gibst zwei Ports von Hand frei (siehe unten).

## 設定

1. このフォルダを `C:\PaCo-Server` や `~/paco-server` などの永続的な場所に保存してください。
2. 起動:
   - **Windows**: **`setup.cmd`** をダブルクリック
   - **Linux**: `sh setup.sh`
3. DuckDNS の名前、トークン、およびあなたのメールアドレスを入力します。2〜5分後、スクリプトは PaCo ページのアドレスと仮パスワードを表示します。
4. **重要:** `.env` ファイルの内容をパスワードマネージャーにコピーしてください。これにはマスターキーが含まれています。

その後、PaCoのページにログインし、子供たちを登録して、彼らのPCにPaCoをインストールします。

## ルーター

このスクリプトはUPnP経由でポート **8790** (PaCo) と **8792** (Push) を開放します。うまくいかない場合は:

- **FRITZ!Box**: *Heimnetz → Netzwerk → Netzwerkeinstellungen →* „Statusinformationen über UPnP übertragen“ einschalten,
  und unter *Internet → Freigaben →* beim Server-PC „Selbstständige Portfreigaben für dieses Gerät erlauben“ setzen.
  Oder dort von Hand zwei Portfreigaben (TCP 8790 und 8792) für diesen PC anlegen.
- **Andere Router**: im Handbuch nach „UPnP“ oder „Portweiterleitung“ suchen.
- Meldet das Skript **„keine eigene öffentliche IPv4“** (DS-Lite/CGNAT, z. B. bei manchen Kabel- und Glasfaser-Anschlüssen),
  kann der Server von außen nicht erreicht werden. Beim Anbieter eine öffentliche IPv4-Adresse anfragen; das ist oft kostenlos.

## 知っておくと便利なこと

- **アップデート**: `setup.cmd` または `setup.sh` を再度実行してください。新しいイメージが取得され、設定は保持されます。
- **サーバーPCは電源を入れたままにしておいてください。** 電源を切ると、キッズPCでは最後に適用されたルールが継続して有効になります。
  変更や通知は、サーバーが再び稼働するまで届きません。Windowsの場合は、電源オプションでスリープ状態を無効にしてください。Docker DesktopはWindowsのログイン後に自動的に起動します。
- **データ**はDockerボリューム（`paco-server_paco-data` など）に保存されており、このフォルダ内にはありません。削除する場合は `docker compose down -v` を使用してください。
- **問題が発生した場合**: `docker compose logs duckdns` でアドレスと証明書を確認し、`docker compose logs paco` でサーバーのログを確認できます。
