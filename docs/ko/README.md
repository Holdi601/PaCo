<!-- translated from README.md @ 6658ee1b224a9388 – edit the German source, not this file -->

# PaCo – Windows용 셀프 호스팅 자녀 보호

**➡ 이미지 및 설정 가이드가 포함된 프로젝트 웹사이트: https://holdi601.github.io/PaCo/** ([English](https://holdi601.github.io/PaCo/) · [Deutsch](https://holdi601.github.io/PaCo/de/))

PaCo는 Windows PC에서 자녀의 **화면 사용 시간**을 제한하고, **웹사이트 및 프로그램**을 필터링하며, 부모에게 누가 현재 얼마나 오래 PC를 사용하는지 **실시간**으로 보여줍니다. 서버는 가정용 홈 서버(Docker)에서 실행됩니다. 클라우드나 구독은 없으며, 자녀 데이터는 자체 네트워크 밖으로 나가지 않습니다.

> 몇 주 후 Microsoft Family Safety가 시간 제한을 지속적으로 적용하지 못하게 되어 이를 대체하기 위해 개발되었습니다.

## 기능

**부모용 (웹 인터페이스, 모바일에서도 사용 가능)**
- 자녀별 개요: 오늘 사용량, 남은 시간, *현재 PC 사용 중 여부*, 현재 실행 중인 프로그램, 기기 상태(온라인/오프라인)
- **+15 / +30 / +60분** 또는 "오늘 무제한" 팁. PC가 온라인이면 몇 초 내에 적용됩니다.
- **지금 차단** (개별 또는 모든 자녀)
- **해제 코드** (예: "30분"). 자녀 PC가 **오프라인**일 때도 작동하며, 해당 자녀에게만, 오늘 하루에만, 한 번만 유효합니다.
- 주간 계획표: 일별 분 및 허용 시간대(예: 14:00–19:00), 다른 요일로 복사 가능
- 여러 PC: 모든 PC 합산 또는 PC별 일일 사용 시간; 개별 PC(예: 학교 노트북)는 시간 제한 없음
- **앱, 웹사이트 및 카테고리별 시간 제한** (예: "게임 60분", "비디오 30분") – 포그라운드에서 실행 중인 것만 카운트되며, 초과 시 프로그램이 종료되고 자정까지 웹사이트가 차단됩니다
- **학습 시간**: 학습 앱과 학습 웹사이트가 포그라운드에 있으면 PC 시간을 소비하지 않음
- **학습 모드** (선택 사항): 시간이 소진되면 학습 앱, 학습 웹사이트 및 **도구**(예: 계산기)는 계속 사용할 수 있습니다 – 또한 **개별 페이지 또는 비디오**(예: 특정 YouTube 영상 하나만 허용, 그 외 YouTube 차단). 다른 모든 것은 종료되며, 임베디드 외부 페이지는 차단되고 백그라운드 음악은 중지됩니다.
- **추가 시간을 위한 연습 문제** (독일어 및 수학, KMK 표준에 따른 초등학교 수준): 각 문제는 새로 생성되며, 예를 들어 항상 새로운 이야기로 읽기 이해력 테스트; 난이도 1–10 고정 또는 자동; 해결된 연습 문제당 X분; 선택 사항으로 "먼저 연습 후 PC 시간"; 어떤 유형의 문제가 어려운지 통계
  다른 언어: 읽기 및 수학 문제는 무료 AI(로컬 Ollama 또는 DeepL Free 사용)로 번역 및 검증 – `python tools/exercises/build_bank.py --lang fr`; 인터페이스 텍스트도 동일하게 처리 – `python tools/i18n/ai_translate.py`; 전체 프로세스를 하루 종일 실행: `python tools/ai/run_all.py`
- 시간 초과 시 선택적으로 **차단 화면** 또는 **즉시 로그아웃**, 각각 사전에 소리 끔; 5분 및 1분 전 경고
- 차단된 프로그램, 차단된 웹사이트(템플릿 포함), SafeSearch, YouTube 청소년 보호, 시크릿 브라우징 금지, 다른 브라우저 차단
- 통계: 14일 이력, 일별 프로그램, 이벤트(차단, 로그아웃, 잘못된 코드 등)
- 경고: 관리자 권한이 있는 자녀 계정, 장치가 오래 오프라인 상태, 시계 변경, 제거
- **알림**: 검색어(자살, 약물, 폭력, 성적인 콘텐츠, 괴롭힘, 그루밍, 극단주의, 사용자 정의)를 검색, 창 제목 및 채팅에서 **로컬**로 감지합니다. 짧은 발췌문과 함께 일치 항목만 보고되며, 셀프 호스팅된 [ntfy](https://ntfy.sh)를 통해 **즉시 모바일 푸시로 전송**됩니다. 자살 관련 키워드의 경우 자녀에게 도움 제공 정보가 표시됩니다.
- **버튼 클릭으로 스크린샷**: 암호화되어 저장되며, 자신의 가족만 볼 수 있고 7일 후 삭제됩니다. 자녀는 선택적으로 알림을 받습니다.
- **가족**: 부모가 다른 부모를 가족에 초대합니다.
- 자녀 PC의 **보안 점검**(설정 시 및 매일): 표준 계정, 관리자 비밀번호, UAC, 바이러스 보호, 방화벽, SmartScreen, 게스트 계정, 자동 로그인. 가능한 경우 자동 수정 포함.
- 버튼 클릭으로 PC의 **자동 업데이트**. 업데이트는 자체 서버를 통해서만 서명된 상태로 제공됩니다.
- Windows 위치 서비스를 통한 기기별 **위치**(사용 중 / 요청 시 / 15분마다), 지도(OpenStreetMap) 및 IP 이력 포함. 로그인 화면에서도 작동하며, 예를 들어 도난 시 유용합니다. 저장 기간은 30일입니다.

- **39개 언어**: 모든 EU 공식 언어, 기타 유럽 언어(노르웨이어, 아이슬란드어, 우크라이나어, 터키어, 세르비아어 등 포함) 및 중국어(간체 및 번체/대만), 일본어, 한국어. 각 부모는 웹사이트에서 자신의 언어를 선택합니다. 자녀 PC에서는 화면 차단 및 알림의 언어를 설정할 수 있습니다. 알림 키워드는 모든 언어로 제공되며, 도움 제공 정보에는 해당 국가의 긴급 연락처가 표시됩니다.

**서버 관리자(슈퍼 관리자)용**
- 가족 생성, **초대 링크**를 통해 부모 초대(7일 유효, 일회용). 공개 등록은 없습니다.
- 계정 차단, 접근 재설정(비밀번호 분실 / 휴대폰 분실), 가족 관리
- 관리자는 자녀 데이터를 **보지 못합니다**. 각 가족은 자신의 자녀와 기기만 볼 수 있습니다.

**자녀 PC에서**
- 내장 .NET 런타임이 포함된 단일 설치 프로그램. 사전 설치가 필요 없습니다(Windows 10/11, x64).
- 웹사이트에서 프로그램을 다운로드하고 관리자 계정으로 실행하여 자녀 계정을 선택합니다. 끝.
- 만료 전 10 / 5 / 1분 전 경고, 정보 영역에 남은 시간 표시

## 구조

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

| 폴더 | 내용 |
|---|---|
| `src/PaCo.Shared` | 공통 코어: 규칙, 시간 로직, 서명, 해제 코드 |
| `src/PaCo.Server` | 웹 서버, 부모 인터페이스, 기기 API |
| `src/PaCo.Client` | Windows: 설치 프로그램, 서비스, 세션 에이전트(단일 `PaCo.exe`) |
| `tests/PaCo.Tests` | 웹 인터페이스의 단위, API 및 엔드 투 엔드 테스트 |
| `deploy/` | Dockerfile, docker-compose, 예제 구성 |
| `docs/` | 가이드 및 보안 개념서 |

## 문서

- [서버 설정](server-setup.md): Docker, HTTPS 인증서, 라우터, 첫 관리자
- [자녀 PC 설정](client-install.md): 부모님을 위한 안내서
- [보안](security.md): 변조 방지, 한계, 위협 모델
- [운영](operations.md): 로그, 오류 해결, 백업, 업데이트
- [개발](development.md): 빌드, 테스트, 아키텍처 세부 사항

## 빠른 시작 (서버)

**기술 지식이 없는 경우:** 최신 릴리스에서 `PaCo-Server-Einfach.zip`을 압축 해제하고 `setup.cmd`(Docker Desktop이 설치된 Windows) 또는 `setup.sh`(Linux)를 실행하세요. 완성된 이미지, DuckDNS, 인증서 및 UPnP를 통한 포트 전달이 자동으로 설정됩니다([안내서](easy-setup.md)).

```bash
cp deploy/.env.example deploy/.env      # Adresse, Zertifikat, Datenordner eintragen
docker compose -f deploy/docker-compose.yml up -d --build
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

그 후 `https://<deine-adresse>:8790`을 열고 표시된 임시 비밀번호로 로그인한 뒤, 본인 비밀번호를 설정하고 인증 앱(Authenticator App)을 설정하세요.

## 개인정보 보호

- 모든 데이터는 자체 서버에 저장됩니다(데이터 폴더의 SQLite 파일).
- 프로그램별 사용 시간, 이벤트 및 규칙이 저장되며, **스크린샷**이나 **키보드 입력**은 저장되지 않습니다.
- 리포지토리에는 **접속 정보**, 키 또는 사용자 데이터가 포함되지 않습니다. Pre-Commit-Hook으로 이를 방지합니다([docs/development.md](development.md) 참조).
