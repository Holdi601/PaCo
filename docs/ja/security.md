<!-- translated from docs/security.md @ 386ae9145f463b4d – edit the German source, not this file -->

# セキュリティコンセプト

PaCo geht von zwei Gegnern aus: **Angreifern aus dem Internet** (der Server ist öffentlich erreichbar) und
**dem Kind am PC** (Standard-Windows-Konto, technisch neugierig, physischer Zugriff auf den PC).

## サーバー

| 対策 | 実装 |
|---|---|
| 通信 | HTTPS のみ (Kestrel TLS と Let's Encrypt 証明書の独自設定、更新時の自動再読み込み)、HSTS |
| ログイン | ASP.NET Core Identity、PBKDF2 パスワードハッシュ、パスワードは 12 文字以上 |
| 2FA | TOTP (RFC 6238、例: Google Authenticator)、すべてのアカウントで**必須**、緊急用コード 8 個 |
| ブルートフォース攻撃 | 5 回の失敗後にアカウントロック (15 分間)、ログインページとデバイス API に対する IP レート制限 |
| アカウント | セルフ登録なし。アカウントは CLI (スーパー管理者) または招待リンク (7 日間有効、一度限り) でのみ作成可能。 |
| セッション | クッキー `__Host-`、`Secure`、`HttpOnly`、`SameSite=Strict`; すべてのフォームに対するアンチフォージェリートークン; 「すべてのデバイスからログアウト」 |
| マルチテナント分離 | すべてのファミリーテーブルに対するグローバルな EF Core クエリフィルター (`FamilyId`) (デフォルト: 何も表示されない)、さらに `SaveChanges` での書き込み保護、テスト付き |
| ブラウザ保護 | 厳格な Content-Security-Policy (インラインスクリプト禁止)、`X-Frame-Options: DENY`、`nosniff`、`no-referrer` |
| デバイス | デバイスごとに独自ランダムトークン (256 ビット)、SHA-256 ハッシュのみ保存。ペアリングコードは一度限り、24 時間有効。 |
| コンテナ | 非 root で実行、読み取り専用ファイルシステム、`no-new-privileges`、すべてのケイパビリティを削除 |

## アラーム、スクリーンショット、プッシュ通知

| 項目 | 実装 |
|---|---|
| データ最小化 | キーワードは **PC上** でチェックされます。サーバーに送信されるのは、最大300文字の抜粋を含む一致結果のみで、チャット全体が送られることはありません。キーロガーはありません。 |
| スクリーンショット | 保護者が明示的にクリックした場合のみ取得されます。ASP.NET Data Protection を使用して **暗号化** され、`wwwroot` の外に保存された後、7日後に削除されます。取得は家族フィルター付きのログイン済みページ経由でのみ可能です。他人のIDや推測したIDでは「見つかりません」と表示されます。 |
| ID | ランダムなGUID（122ビット）。既知のIDでもアクセス権限はありません（家族フィルターで検証済み）。 |
| アップロード | デバイスは、自分の家族からの未処理のリクエストに対して、自分の子供用としてのみアップロードできます。形式はJPEGのみ、最大6MBです。 |
| プッシュ通知 | 独自のntfyサーバー：匿名では読み取りのみ可能、送信にはPaCoのトークンが必要です。各家族用のトピックは秘密（128ビット）で、ローテーション可能です。iPhoneへのアラート通知をntfy.sh経由で行う場合、内容は含まれません。 |

## 子どものPC

| Angriff durch das Kind | Gegenmaßnahme |
|---|---|
| Programm beenden (Task-Manager) | Dienst und Sitzungs-Agent laufen als **SYSTEM**; ein Standardkonto kann sie nicht beenden. Der Dienst startet nach Absturz automatisch neu. |
| Dienst stoppen / deinstallieren | Erfordert Administratorrechte. Bei einer Deinstallation werden die Eltern informiert. Meldet sich ein PC gar nicht mehr (z. B. PaCo abgeschaltet), bekommen die Eltern nach einer einstellbaren Zahl von Tagen eine Push-Nachricht (Standard 7, pro Gerät), und eine weitere, sobald er wieder da ist. Steht der PC im Netzwerk des Servers, erkennt der optionale Wächter im Heimnetz schon nach 15 Minuten, dass der PC eingeschaltet ist, PaCo aber schweigt. |
| Regeldatei bearbeiten | Ordner `C:\ProgramData\PaCo` ist nur für SYSTEM/Administratoren lesbar. Regeln sind zusätzlich **vom Server signiert** (ECDSA P-256); manipulierte oder fremde Regeln werden abgelehnt. |
| Gerätedaten kopieren | `device.bin` ist mit DPAPI an diesen PC gebunden verschlüsselt. |
| Internet trennen | Regeln gelten **offline** weiter. Die Zeit wird lokal gezählt und später nachgemeldet. Offline gibt es **keine** zusätzliche Zeit, außer über einen Freischaltcode der Eltern. |
| Uhr / Zeitzone verstellen | Standardkonten dürfen die Uhr nicht stellen. Die Zeitzone wird ignoriert (es gilt die Zeitzone der Familie). Zurückgestellte Uhren werden gemeldet; online wird die Serverzeit verwendet. |
| Falscher Server (DNS-/hosts-Umleitung, eigener Proxy, „Platzhalter-Server“ mit mehr Zeit) | Die Verbindung ist TLS mit normaler Zertifikatsprüfung; die Serveradresse liegt geschützt in `C:\ProgramData\PaCo`, die hosts-Datei ist nur für Admins änderbar. Zusätzlich gilt: Regeln, Zusatzzeit und Updates sind mit dem beim Koppeln gespeicherten **Server-Schlüssel signiert**, und auch die **Serverzeit** zählt nur signiert, gebunden an Gerät und eine Zufallszahl (Nonce) der jeweiligen Anfrage – ein falscher Server kann weder Regeln noch Zeit fälschen oder alte Antworten wiederholen. Unsignierte Zeit wird verworfen und den Eltern gemeldet. |
| Freischaltcode raten | 100.000 Möglichkeiten, nach 5 Fehlversuchen exponentielle Sperre bis 60 min. Codes gelten nur für ein Kind, einen Tag und einmal. |
| Sperrbildschirm umgehen (Alt+Tab, Win-Taste, Task-Manager) | Der Sperrbildschirm läuft auf einem **eigenen Windows-Desktop**. Die Programme des Kindes sind dort nicht erreichbar, und ein Wächter schaltet sofort zurück. |
| Sitzungs-Agent sabotieren | Lässt sich der Sperrbildschirm nicht anzeigen, wird das Kind **abgemeldet** (fail closed). |
| Abgesicherter Modus (z. B. Umschalt + Neustart → Problembehandlung → Starteinstellungen, geht ohne Admin-Passwort) | Der Dienst ist für den abgesicherten Modus (mit und ohne Netzwerk) registriert und sperrt dort genauso – in der Test-VM geprüft. Den Eltern wird gemeldet, dass der PC im abgesicherten Modus gestartet wurde. |
| Systemwerkzeuge (Registry-Editor, Eingabeaufforderung, PowerShell, Skript-Hosts, winget) | Windows-Benutzerrichtlinien im Konto des Kindes (wie im Gruppenrichtlinien-Editor): `DisableRegistryTools`, `DisableCMD` (Batchdateien laufen weiter), PowerShell-Skripte aus, Windows Script Host aus, dazu `DisallowRun` mit allen gesperrten Programmen – Windows verweigert den Start mit einer Meldung. Was trotzdem startet, beendet PaCo. Jedes Werkzeug ist auf der Website einzeln sperr- und wieder freigebbar; die passende Richtlinie folgt automatisch. Die Schlüssel sind für das Kind nur lesbar; PaCo entfernt genau seine Werte wieder, wenn das Konto kein Kinderkonto mehr ist oder PaCo deinstalliert wird. |
| Apps selbst installieren (Microsoft Store, winget) | Der Store und winget sind standardmäßig gesperrt (auf der Website pro Kind abschaltbar). Die Windows-Richtlinie „Store deaktivieren“ wirkt nur in Enterprise/Education, deshalb sperrt PaCo die Store-App selbst. |
| Gesperrtes Programm umbenennen | Zusätzlich wird der Original-Dateiname aus den Versionsinformationen der Exe geprüft. |
| Anderer Browser / Inkognito | Browser-Richtlinien für Edge, Chrome und Firefox (Sperrlisten, SafeSearch, kein InPrivate). Andere Browser können gesperrt werden. Die Registry-Schlüssel sind für das Kind nur lesbar. |
| Mehrere Konten / Benutzerwechsel | Jede Sitzung wird einzeln überwacht. Neue Windows-Konten erscheinen auf der Website. |

## Sicherheitsprüfung (November 2026)

サーバーのペネトレーションテスト（ウェブサイト、アカウント、家族間の分離、デバイスインターフェース）とWindowsクライアントのハードニングチェックを実施した結果、重大な脆弱性は見つかりませんでした。家族間の分離、CSRF対策、XSS対策、セキュリティヘッダーはすべてのテストを通過しました。修正された主な項目は以下の通りです：

- クライアントのネイティブライブラリは、すべてのユーザーが書き込み可能な `C:\Windows\Temp` ではなく、保護された `C:\ProgramData\PaCo\bundle` に展開されます（以前は SYSTEM プロセスへの DLL インジェクションが可能でした）。
- ランダムな名前のデスクトップ上にロック画面を表示し、SYSTEM のみがアクセスできるようにします。サービスが確認を要求し、応答がない場合はユーザーをログアウトさせます。ロック中に接続が切断された場合も同様にログアウトされます。
- データフォルダー：初回インストール時に新規作成され、起動のたびにクリーンアップされます（外部所有者、独自権限、ショートカット）。アップデート：ショートカットの追跡なし、サイズ制限あり、ファイルは起動までロックされます。
- 署名付きドキュメントにはタイプ（ルール、アップデート、時刻）があり、互換性がないため交換できません。
- 解除コード：家族単位ではなく子ども単位のキーを使用します。各 PC はその子どものキーのみを受け取ります。
- サーバー：デバイステンプレートは、シンプルなプレースホルダーを含む既知のテキストとしてのみ受け入れられます（以前はページをクラッシュさせることが可能でした）。デバイスデータの量制限と保持期間、認証コードは一度のみ有効、セッションはサーバー側で管理（ログアウトで確実に終了）、既存アカウントへの推測防止、サーバー管理者が誰かを招待したりアクセスリンクを作成した際の家族へのプッシュ通知、データ読み取り前のデバイス認証。
- 定期的：CodeQL 分析および脆弱なパッケージのチェック（GitHub Actions、週次）、Dependabot。

Ebenfalls umgesetzt (November 2026):

- **リリース署名**はオフライン鍵（開発者PCのみ）で行い、サーバーは署名済みリリースのみを受け取ります。
- **暗号化された秘密情報**: 2FA鍵、緊急コード、ファミリー鍵、署名鍵はすべて
  暗号化されて保存されます。キーリングは`.env`内のマスター鍵で暗号化されています（データフォルダには含まれません）。
  パスワードはもともと不可逆ハッシュとしてのみ保存されるため、サーバー管理者でも読み取ることができません。
- 新しい緊急コードの生成や認証アプリの再設定を行う前に**パスワードの再入力**を求めます。
- スーパー管理者は**パスワードのみ**、**2FAのみ**、または**両方**をリセットできます。パスワードリンクを開いても
  アカウントが単独で開かれることはなく（2FAは常に必要です）、家族にはそれぞれプッシュ通知が届きます。
- **暗号化された夜間バックアップ**を別のNASに保存します（docs/operations.md参照）。

## 既知の制限

- **管理者権限やBIOSの知識を用いた物理的なアクセス**（USBからの起動、BIOS時計の操作）により、あらゆる
  ソフトウェアソリューションを回避できます。そのため、BIOSパスワードと秘密の管理者パスワードを設定することが重要です。
- **学習時間**は、アプリ名とプログラム説明から学習アプリを検出し、ブラウザのアドレスバーから学習用Webサイトを認識します。
  ゲームのプログラム説明を意図的に書き換えることで、それを学習アプリとして偽装できる可能性があります。
- **学習モード**: PaCoは、子供アカウントに属するウィンドウを持つプログラムのみを閉じます。これには、情報領域にある既知の音楽および
  オーディオブックプレイヤーと、起動時に一度すべてのブラウザが含まれます。ウィンドウを持たずバックグラウンドで再生を続ける未知のプレイヤーは
  検出されません。Firefoxは「学習用ページのみ」の設定を再起動後に適用します（PaCoは学習モード開始時に再起動を実行します）。個別のページはアドレスバーで認識されます。
  ページが内部的に他のコンテンツへ遷移した場合（例：別のYouTube動画）、そのタブは閉じられます。
- **複数のPCが同時にオフラインの場合**: 各PCは、最後に通信した時点までの他PCの利用状況のみを把握しています。
- **Webフィルター**はEdge、Chrome、Firefoxで動作します。ネットワーク全体のフィルター（すべてのデバイス、スマートフォンを含む）を実現するために、
  AdGuard HomeなどのDNSフィルターを追加で運用できます。
- **PCの使用性を維持するため、あえてブロックしていない項目**: タスクマネージャー、設定/コントロールパネル、ファイル名を指定して実行ダイアログ、およびユーザーフォルダ内のプログラム（AppLockerやソフトウェア制限機能ではRoblox、Minecraft、Discordなどのゲームがブロックされてしまいます）。子供はタスクマネージャーで自分のプログラムのみを終了でき、PaCoは終了できません。
- インストーラーはコード署名されていないため、Windows SmartScreenが警告を表示します。

## セキュリティ脆弱性の報告

公開のIssueではなく、リポジトリの管理者に直接連絡してください。
