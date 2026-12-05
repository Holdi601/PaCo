<!-- translated from docs/development.md @ 2f631f0a407a4704 – edit the German source, not this file -->

# 개발

## 요구 사항

- .NET SDK 10 (참조: `global.json`)
- 클라이언트는 Windows에서 실행됩니다. 서버는 Linux 및 macOS에서도 실행할 수 있습니다.

## 빌드 및 테스트

```bash
dotnet build PaCo.slnx
dotnet test
```

테스트 범위:

- **핵심**: 시간 규칙(쿼터, 시간 창, 추가 시간, 코드), 잠금 해제 코드(조작, 잘못된 날짜/자녀),
  서명 검증, 무차별 대입 차단
- **서버/API**: 페어링(일회용 코드), 계정 매핑, 서명 검증을 포함한 동기화, 타인의 자녀 및 잘못된 토큰 거부, **테넌트 격리**
- **엔드 투 엔드 웹 인터페이스**: 관리자 로그인(TOTP 사용) → 초대 → 비밀번호 + 2FA → 자녀 생성 → 규칙 →
  추가 시간, 잠금 해제 코드, 차단 → 모든 페이지. 또한 실패 시도 후 계정 차단을 포함합니다.

Windows 클라이언트의 경우 VM 테스트(설치, 시간 경과, 차단, 로그아웃)가 추가로 제공됩니다. `tests/e2e-vm/` 참조 (준비 중).

## 서버 로컬 시작

```bash
dotnet run --project src/PaCo.Server --launch-profile https
dotnet run --project src/PaCo.Server -- admin-create dev@example.org
```

데이터는 `src/PaCo.Server/paco-data/`에 저장됩니다(git에서 무시됨).

## 클라이언트

여러 역할을 수행하는 단일 `PaCo.exe`:

| 호출 | 역할 |
|---|---|
| `PaCo.exe` | 설치 마법사(더블 클릭, 관리자 권한 요청) |
| `PaCo.exe --service` | Windows 서비스(LocalSystem) |
| `PaCo.exe --agent <pipe>` | 세션 에이전트, 서비스가 SYSTEM으로 자녀 세션에서 실행 |
| `PaCo.exe --uninstall` | 제거 |
| `PaCo.exe --install --server URL --code CODE --child kind1=Lena [--make-standard kind1]` | 무인 설치 |

.NET 런타임을 포함하는 독립형 단일 파일로 게시:

```bash
dotnet publish src/PaCo.Client -c Release -o out/client
```

Docker 빌드는 이를 자동으로 수행하고 파일을 서버 이미지에 `PaCo-Setup.exe`로 배치합니다. 다운로드 시
서버는 파일에 서버 주소와 페어링 코드를 연결합니다(`SetupPayload`).

## 번역

원본 언어는 독일어입니다. 독일어 텍스트가 키로도 사용됩니다(gettext 방식과 유사):

- 웹사이트: Razor에서 `@T("…")` / `@F("… {0}", x)`, C#에서 `Ui.T` / `Ui.F` → `src/PaCo.Server/I18n/server.{lang}.json`
- 클라이언트: `L.T` / `L.F` / `L.In(lang, …)` → `src/PaCo.Client/I18n/client.{lang}.json`
- 공통 텍스트(이벤트, 보안 점검, 알림 카테고리, 도움 제공): `LocText.Of("…", args)`,
  `SharedText.T` → `src/PaCo.Shared/I18n/shared.{lang}.json`
- 언어별 알림 키워드: `src/PaCo.Shared/I18n/keywords.{lang}.json`
- 레이블 테이블은 `// i18n-keys:start <katalog>`와 `// i18n-keys:end` 사이에 위치합니다.

클라이언트는 템플릿과 인수를 사용하여 이벤트를 저장하므로(`LocText`), 웹사이트는 각 부모의 언어로 이를 표시할 수 있습니다. 푸시 알림은 해당 가족의 대부분의 부모가 선택한 언어로 전송됩니다.

텍스트를 변경하거나 추가한 후:

```
python tools/i18n/extract.py      # aktualisiert tools/i18n/keys/*.json
python tools/i18n/check.py        # zeigt fehlende Übersetzungen und Platzhalterfehler
```

`I18nTests`는 특정 언어에서 텍스트가 번역되지 않았거나, 자리 표시자 `{0}`가 다르거나, 키 목록이 최신 상태가 아닌 경우 실패합니다. 새로운 언어는 `Languages.All`(`src/PaCo.Shared/I18n/Languages.cs`)에 추가됩니다.

## 데이터베이스 마이그레이션

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/PaCo.Server --output-dir Data/Migrations
```

## 비밀 정보 및 Git

클론 후 한 번 시크릿 가드(guard)를 활성화하세요:

```bash
git config core.hooksPath .githooks
```

`.githooks/pre-commit` 훅은 다음 항목이 포함된 커밋을 차단합니다:

- 데이터베이스, 키, 인증서, `.env` 파일, Exe 파일
- 일반적인 비밀 정보 패턴(개인 키, GitHub/AWS 토큰, DuckDNS 토큰, 비밀번호 할당)
- `.git/secret-envvars.txt`에 이름이 나열된 환경 변수의 **값**(예: 서버 비밀번호)
- `.git/secret-patterns.txt`의 개인 패턴(자체 도메인, 이름, 가정 IP 등)

두 개의 `.git/…` 파일은 로컬에만 존재하며 절대 커밋되지 않습니다.
