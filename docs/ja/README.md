<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Windows向けセルフホスト型ペアレンタルコントロール

**➡ 画像とセットアップガイド付きプロジェクトウェブサイト: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCoは、Windows PCでの**スクリーンタイム**を制限し、**ウェブサイトやプログラム**をフィルタリングして、誰がどのくらいの時間PCを使っているかを保護者に**リアルタイム**で表示します。サーバーは自宅のホームサーバー（Docker）上で動作します。クラウドサービスやサブスクリプションはなく、子どものデータは自分のネットワーク外に出ることはありません。

> Microsoft Family Safetyの代替として生まれました。数週間後、時間制限を適用しなくなるようになったためです。

## 機能

**Für Eltern (Weboberfläche, auch am Handy)**
- Übersicht pro Kind: heute genutzt, Restzeit, *ist gerade am PC*, aktuelles Programm, Status je Gerät (online/offline)
- Ein Tipp für **+15 / +30 / +60 Minuten** oder „heute unbegrenzt“. Ist der PC online, wirkt das nach wenigen Sekunden.
- **Jetzt sperren** (einzeln oder alle Kinder)
- **Freischaltcodes** (z. B. „30 Minuten“). Sie funktionieren auch, wenn der Kinder-PC **offline** ist, und gelten nur
  für dieses Kind, nur heute und nur einmal.
- Wochenplan: Minuten pro Tag und erlaubter Zeitraum (z. B. 14:00–19:00), mit Kopieren auf andere Tage
- Mehrere PCs: Tageszeit für alle PCs zusammen oder pro PC; einzelne PCs (z. B. Schul-Laptop) ohne Zeitlimit
- **Zeitlimits für Apps, Webseiten und Kategorien** (z. B. „Spiele 60 Min“, „Videos 30 Min“) – gezählt wird nur, was im
  Vordergrund ist; danach werden Programme geschlossen und Webseiten bis Mitternacht gesperrt
- **Lernzeit**: Lern-Apps und Lern-Webseiten im Vordergrund verbrauchen keine PC-Zeit
- **Lernmodus** (optional): Ist die Zeit aufgebraucht, bleiben Lern-Apps, Lern-Webseiten und **Hilfsmittel** (z. B.
  Taschenrechner) nutzbar – auch **einzelne Seiten oder Videos** (z. B. genau ein YouTube-Video, sonst kein YouTube).
  Alles andere wird geschlossen, eingebettete fremde Seiten bleiben gesperrt, Musik im Hintergrund hört auf.
- **Übungen gegen Zusatzzeit** (Deutsch und Mathe, Grundschule nach KMK-Standards): jede Aufgabe neu erzeugt, z. B.
  Leseverständnis mit immer neuen Geschichten; Schwierigkeit 1–10 fest oder automatisch; X Minuten pro gelöster Übung;
  optional „erst üben, dann PC-Zeit“; Statistik, welche Fragearten schwerfallen
  Andere Sprachen: Lese- und Matheaufgaben werden mit einer kostenlosen KI (lokal mit Ollama oder DeepL Free)
  übersetzt und geprüft – `python tools/exercises/build_bank.py --lang fr`; Oberflächentexte genauso mit
  `python tools/i18n/ai_translate.py`; alles zusammen rund um die Uhr: `python tools/ai/run_all.py`
- Bei Zeitablauf wahlweise **Sperrbildschirm** oder **sofortiges Abmelden**, jeweils vorher Ton aus; Warnung 5 und 1 Minute vorher
- Gesperrte Programme, gesperrte Webseiten (mit Vorlagen), SafeSearch, YouTube-Jugendschutz, kein privates Surfen,
  andere Browser sperren
- Statistik: 14-Tage-Verlauf, Programme pro Tag, Ereignisse (gesperrt, abgemeldet, falscher Code …)
- Warnungen: Kinderkonto mit Admin-Rechten, Gerät lange offline, Uhr verstellt, Deinstallation
- **Alarme**: Stichwörter (Suizid, Drogen, Gewalt, sexuelle Inhalte, Mobbing, Grooming, Extremismus, eigene) in
  Suchen, Fenstertiteln und Chats werden **lokal** erkannt. Gemeldet wird nur der Treffer mit kurzem Ausschnitt,
  **sofort als Push aufs Handy** über ein selbst gehostetes [ntfy](https://ntfy.sh). Bei Suizid-Stichwörtern sieht das
  Kind ein Hilfsangebot.
- **Bildschirmfoto auf Knopfdruck**: verschlüsselt gespeichert, nur für die eigene Familie sichtbar, nach 7 Tagen gelöscht.
  Das Kind wird optional informiert.
- **Familie**: Eltern laden weitere Elternteile in ihre Familie ein.
- **Sicherheits-Check** des Kinder-PCs (beim Einrichten und täglich): Standardkonto, Admin-Passwort, UAC,
  Virenschutz, Firewall, SmartScreen, Gastkonto, Auto-Login. Wo möglich mit automatischer Korrektur.
- **Auto-Update** der PCs auf Knopfdruck. Updates kommen nur über den eigenen Server und nur signiert.
- **Standort** pro Gerät (aus / auf Anforderung / alle 15 Minuten) über den Windows-Ortungsdienst, mit Karte
  (OpenStreetMap) und IP-Verlauf. Funktioniert auch am Anmeldebildschirm, z. B. bei Diebstahl. Speicherung 30 Tage.

- **39言語**: EUの公式言語すべて、その他のヨーロッパ諸語（ノルウェー語、アイスランド語、ウクライナ語、
  トルコ語、セルビア語など）、中国語（簡体字と繁体字/台湾）、日本語、韓国語。
  保護者はウェブサイトで自分の言語を選択します。PCでは子どもごとに言語を設定できます（ロック画面、
  通知）。アラートキーワードはすべての言語で利用可能で、ヘルプ情報にはその国の緊急電話番号が記載されています。

**Für den Server-Betreiber (Super-Admin)**
- Familien anlegen, Eltern per **Einladungslink** einladen (7 Tage gültig, einmalig). Es gibt keine offene Registrierung.
- Konten sperren, Zugang zurücksetzen (Passwort vergessen / Handy verloren), Familien verwalten
- Der Admin sieht **keine** Kinderdaten. Jede Familie sieht nur ihre eigenen Kinder und Geräte.

**キッズPC側**
- .NETランタイムを内蔵した単一のインストーラー。事前インストールは不要です（Windows 10/11、x64）。
- Webサイトからプログラムをダウンロードし、管理者アカウントで起動して、キッズアカウントにチェックを入れます。それだけで完了です。
- 残り時間に対して10分前 / 5分前 / 1分前に警告を表示し、インフォトレイに残り時間を表示

## 構成

```
 Eltern (Browser) ──HTTPS + Login + 2FA──▶  PaCo-Server (ASP.NET Core, SQLite, Docker)
                                              │  signiert Regeln (ECDSA P-256)
 Kinder-PC                                    │
 ┌──────────────────────────────┐   HTTPS     │
 │ PaCo-Dienst (LocalSystem)    │◀───────────▶┘  Geräte-Token, alle 15–30 s
 │  • Zeit zählen & durchsetzen │
 │  • Regeln signiert gecacht   │  → funktioniert offline weiter
 │  • Browser-/App-Sperren      │
 ├──────────────────────────────┤
 │ Sitzungs-Agent (SYSTEM, in   │  Sperrbildschirm auf eigenem Desktop,
 │ der Kinder-Sitzung)          │  Ton aus, Warnungen, Programm-Statistik
 └──────────────────────────────┘
```

| Ordner | Inhalt |
|---|---|
| `src/PaCo.Shared` | Gemeinsamer Kern: Regeln, Zeitlogik, Signaturen, Freischaltcodes |
| `src/PaCo.Server` | Webserver, Eltern-Oberfläche, Geräte-API |
| `src/PaCo.Client` | Windows: Installer, Dienst, Sitzungs-Agent (eine einzige `PaCo.exe`) |
| `tests/PaCo.Tests` | Unit-, API- und Ende-zu-Ende-Tests der Weboberfläche |
| `deploy/` | Dockerfile, docker-compose, Beispiel-Konfiguration |
| `docs/` | Anleitungen und Sicherheitskonzept |

## ドキュメント

- [サーバーのセットアップ](server-setup.md): Docker、HTTPS証明書、ルーター、最初の管理者
- [キッズPCのセットアップ](client-install.md): 保護者向けガイド
- [セキュリティ](security.md): 改ざん防止、制限、脅威モデル
- [運用](operations.md): ログ、トラブルシューティング、バックアップ、アップデート
- [開発](development.md): ビルド、テスト、アーキテクチャ詳細

## クイックスタート（サーバー）

**技術知識が不要:** 最新リリースから `PaCo-Server-Einfach.zip` を解凍し、`setup.cmd`（Docker Desktop がインストールされた Windows）または `setup.sh`（Linux）を実行します。完成済みのイメージ、DuckDNS、証明書、UPnP によるポート開放が自動的に設定されます（[ガイド](easy-setup.md)）。

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

その後、`https://<あなたのアドレス>:8790` を開き、表示される仮パスワードでログインし、独自のパスワードを設定して認証アプリをセットアップします。

## プライバシーポリシー

- すべてのデータは自分のサーバー上に保存されます（データフォルダ内の SQLite ファイル）。
- 保存されるのは、プログラムごとの使用時間、イベント、ルールのみです。**スクリーンショット**や**キーボード入力**は保存されません。
- リポジトリには**認証情報**、鍵、ユーザーデータが含まれていません。Pre-Commit フックによりこれらが防止されます（[docs/development.md](development.md) を参照）。
