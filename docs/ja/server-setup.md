<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# サーバーのセットアップ

PaCoサーバーは、Linuxを搭載したホームサーバー/NAS上のDockerコンテナとして動作します。HTTPS通信を直接処理するため、リバースプロキシは不要です。

> **もっと簡単に:** Windows (Docker Desktop) と Linux には、完成済みのイメージとセットアップスクリプトが用意されています。これらは DuckDNS アドレス、Let's Encrypt 証明書、UPnP ポート転送、プッシュ通知、および最初のアクセス権限を自動的に設定します:
> [deploy/easy](easy-setup.md) (各リリースで `PaCo-Server-Einfach.zip` として提供)。ここでの手順は手動で行う場合のもので、例えば独自証明書を使用する場合などです。

## 前提条件

- DockerおよびDocker Composeを使用するLinuxサーバー
- サーバーがインターネットからアクセス可能なアドレス（例：DuckDNSなどのDynDNS）
- このアドレスに対する有効なTLS証明書（PEMファイル形式の証明書チェーンと秘密鍵）。例：`acme.sh`によるDNSチャレンジ経由でLet's Encryptから取得
- ルーターでサーバーへ転送された空きTCPポート（デフォルト：`8790`）

> 証明書は**名前**に対して有効であり、ポートに対してではありません。すでにドメイン用の証明書（例えば他のサービス用など）をお持ちの場合、PaCo は同じファイルを**読み取り専用**で利用できます。

## 1. コードを取得して設定する

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| 変数 | 意味 |
|---|---|
| `PACO_PUBLIC_URL` | キッズPCがサーバーに接続するためのアドレス（例: `https://meinname.duckdns.org:8790`） |
| `PACO_PORT` | ホスト側のポート（ルーターのポート転送はこのポートへ向ける） |
| `PACO_TLS_DIR` | PEMファイルを含むフォルダ（読み取り専用でマウントされる） |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | このフォルダ内の証明書チェーンと鍵のファイル名 |
| `PACO_DATA_DIR` | データフォルダ（データベース、署名鍵）。**バックアップを取ろう！** |
| `PACO_UID` / `PACO_GID` | データフォルダの所有者であり、TLSファイルを読み取れるユーザー（`id -u`, `id -g`） |
| `PACO_MASTER_KEY` | **マスターキー**（`openssl rand -base64 32`）。保存されるすべての秘密情報（2FA、緊急コード、ファミリーキー、署名鍵）を暗号化する。データフォルダにはあえて置かない – これによりデータフォルダのコピーだけでは価値がなくなる。パスワードマネージャーにも保管しておこう。 |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. 起動

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

最初のビルドには数分かかります。サーバー**と**Windowsインストーラーの両方をビルドします。

初回起動時に、サーバーはデータフォルダ内に**署名鍵** `policy-signing-key.pem` を生成します。すべてのキッズPCはこの鍵のみを信頼します。この鍵が失われると、すべてのデバイスを再ペアリングする必要があるため、バックアップに含めてください（[運用](operations.md)を参照）。

## プッシュ通知 (ntfy)

Compose スタックでは、独自の [ntfy](https://ntfy.sh) サーバー（コンテナ `paco-ntfy`）も同時に起動します。一度だけ:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

匿名ユーザーは**読み取りのみ**が可能で、送信にはPaCoのトークンのみが使用されます。各家庭には秘密のランダムな
トピックが割り当てられます。親はWebサイト上の**モバイル通知**を通じてアプリを設定します（QRコード付きの手順）。

## オプション：ホームネットワーク内の見張り役

子供用PCが（少なくとも時々）**サーバーと同じネットワーク内**にある場合、小さな追加コンテナ（`paco-lan-watch`）は、そのPCが電源オンになっているのにPaCoが反応しないことを通知できます。これは例えば、PaCoが無効化されたか、別のOSが起動しているためです。その場合、15分後にプッシュ通知が届きます（デバイスごとに無効化可能）。他のネットワークにあるPCにはこのウォッチャーは機能しませんが、代わりに数日間通信がない場合に警告が表示されます。

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

動作方法：ウォッチャーはARPを使って毎分、ネットワーク内で応答するハードウェアアドレス（MAC）を確認します。Windowsファイアウォールの背後にあるデバイスであっても、電源が入っていればARPに応答するためです。そのため、ホストネットワーク上で実行され、`NET_RAW`という単一の権限のみを持ち、アドレステーブル（トークン付き）だけをPaCoに送信します。PaCoはこれらのアドレスを、各PCが報告するアドレスと比較し、他のデバイスに関する情報は一切保存しません。スリープモードに入る前にPCは一時的にネットワークから離脱するため、スリープ中も応答を続けるネットワークカードによる誤検知を防ぎます。`PaCo__LanSilentMinutes`を使用すると、待機時間を変更できます。

## 3. ルーター

TCPポート `PACO_PORT`（Webサイト、デフォルト 8790）と `PACO_NTFY_PORT`（プッシュ通知、デフォルト 8792）をサーバーに転送してください。外部からのテスト、例えばWi-Fiなしのスマホから：
`https://<adresse>:8790` でログインページが表示され、有効な鍵マークが表示されることを確認してください。

## 4. スーパー管理者を作成

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

出力には**仮のパスワード**が含まれています。初回ログイン時には、以下を行う必要があります：

1. 独自パスワードを設定する（最低12文字）
2. 認証アプリ（Google Authenticator、Microsoft Authenticator、Aegis など）をセットアップし、緊急コードを書き留めておく。

アクセス権限を失いましたか？ `admin-reset` でパスワードと2FAをリセットできます:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. 保護者を招待する

**管理 → 親を招待**: 名前、メールアドレス、家族（新規または既存）を入力し、生成されたリンクを
例えばメッセンジャーで送信します。リンクの有効期間は7日間であり、一度しか使用できません。これにより、親はパスワードを設定し、2FAを設定できます。

## アップデート

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

データベースの変更は起動時に自動的に適用されます。新しいインストールプログラムをPCで起動し、**更新**を選択することでキッズPCを更新できます（[キッズPC](client-install.md)を参照）。
