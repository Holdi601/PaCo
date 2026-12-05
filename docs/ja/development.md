<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# 開発

## 前提条件

- .NET SDK 10（`global.json`を参照）
- クライアントにはWindowsが必要。サーバーはLinuxおよびmacOSでも動作します。

## ビルドとテスト

```bash
dotnet build PaCo.slnx
dotnet test
```

テストには以下が含まれます：

- **コア**: 時間ルール（クォータ、時間帯、追加時間、コード）、解放コード（改ざん、誤った日付/子）、
  署名検証、ブルートフォースロック
- **サーバー/API**: ペアリング（ワンタイムコード）、アカウント割り当て、署名検証付き同期、他の子や
  不正なトークンの拒否、**テナント分離**
- **エンドツーエンドWebインターフェース**: TOTPによる管理者ログイン → 招待 → パスワード + 2FA → 子の作成 → ルール →
  追加時間、解放コード、ロック → すべてのページ。これに加え、失敗試行後のアカウントロック。

Windowsクライアントには追加でVMテスト（インストール、時間経過、ロック、ログアウト）があります。
`tests/e2e-vm/`を参照してください（準備中）。

## サーバーのローカル起動

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

データは `src/PaCo.Server/paco-data/` に保存されます（gitで無視されています）。

## クライアント

複数のロールを持つ単一の `PaCo.exe`：

| 呼び出し | ロール |
|---|---|
| `PaCo.exe` | インストールウィザード（ダブルクリック、管理者権限を要求） |
| `PaCo.exe --service` | Windowsサービス（LocalSystem） |
| `PaCo.exe --agent <pipe>` | セッションエージェント、サービスによりSYSTEMとして子のセッションで起動 |
| `PaCo.exe --uninstall` | アンインストール |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | 無人インストール |

スタンドアロンの単一ファイルとして公開（.NETランタイムを含む）：

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Dockerビルドではこれが自動的に行われ、ファイルをサーバーイメージ内の `PaCo-Setup.exe` に配置します。ダウンロード時、
サーバーはサーバーアドレスとペアリングコードをファイルに添付します（`SetupPayload`）。

## 翻訳

ソース言語はドイツ語です。ドイツ語テキストが同時にキーとなります（gettextと同様）：

- Webサイト: Razor内の `@T("…")` / `@F("… {0}", x)`、C#内の `Ui.T` / `Ui.F` → `src/PaCo.Server/I18n/server.{lang}.json`
- クライアント: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- 共通テキスト（イベント、セキュリティチェック、アラームカテゴリ、ヘルプ提供）: `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- 言語別アラームキーワード: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- ラベルのテーブルは `// i18n-keys:start <katalog>` と `// i18n-keys:end` の間に配置されます。

クライアントはテンプレートと引数付きでイベントを保存します（`LocText`）。これにより、Webサイトが各親の言語で表示できます。プッシュ通知は、その家族の大多数の親が選択した言語で送信されます。

テキストの変更または追加後：

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests` は、ある言語でテキストが翻訳されていない場合、プレースホルダー `{0}` が一致しない場合、またはキーリストが古い場合に失敗します。新しい言語は `Languages.All`（`src/PaCo.Shared/I18n/Languages.cs`）に追加されます。

## データベースマイグレーション

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## シークレットとGit

クローン後、一度シークレットガードを有効化してください：

```bash
git config core.hooksPath .githooks
```

フック `.githooks/pre-commit` は以下を含むコミットをブロックします：

- データベース、鍵、証明書、`.env`ファイル、Exeファイル
- 典型的なシークレットパターン（秘密鍵、GitHub-/AWSトークン、DuckDNSトークン、パスワード割り当て）
- `.git/secret-envvars.txt` に名前が記載されている環境変数の**値**（例：サーバーパスワード）
- `.git/secret-patterns.txt` 内の個人パターン（独自ドメイン、名前、自宅IPなど）

両方の `.git/…` ファイルはローカルにのみ存在し、コミットされることはありません。
