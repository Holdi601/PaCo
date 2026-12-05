<!-- translated from docs/server-setup.md @ 807016604baa73ef – edit the German source, not this file -->

# 서버 설정

PaCo 서버는 Linux 홈 서버/NAS에서 Docker 컨테이너로 실행됩니다. 자체적으로 HTTPS를 지원하므로
리버스 프록시는 필요하지 않습니다.

> **더 쉽게 시작하기:** Windows(Docker Desktop)와 Linux용 완성된 이미지와 설정 스크립트가 있습니다. 이 스크립트는
> DuckDNS 주소, Let's Encrypt 인증서, UPnP 포트 포워딩, 푸시 알림 및 첫 번째 접근 권한을 자동으로 설정합니다:
> [deploy/easy](easy-setup.md) (각 릴리스에 `PaCo-Server-Einfach.zip`으로 포함). 여기 있는 설명서는
> 수동 설정 방법이며, 예를 들어 자체 인증서를 사용하는 경우입니다.

## 요구 사항

- Docker 및 Docker Compose가 설치된 Linux 서버
- 인터넷에서 서버에 접근할 수 있는 주소 (예: DuckDNS와 같은 DynDNS)
- 해당 주소에 대한 유효한 TLS 인증서(PEM 파일 형식, 인증서 체인 및 개인 키), 예:
  DNS 챌린지를 통해 `acme.sh`를 사용하여 Let's Encrypt에서 발급
- 라우터에서 서버로 포트 포워딩된 비어 있는 TCP 포트 (기본값: `8790`)

> 인증서는 **포트**가 아닌 **이름**에 적용됩니다. 이미 도메인에 대한 인증서가 있다면, 예를 들어 다른 서비스를 위한
> 인증서라면 PaCo는 동일한 파일을 **읽기 전용**으로 사용할 수 있습니다.

## 1. 코드 가져오기 및 구성

```bash
git clone <repo-url> paco && cd paco
cp deploy/.env.example deploy/.env
nano deploy/.env
```

| 변수 | 의미 |
|---|---|
| `PACO_PUBLIC_URL` | 자녀 PC가 서버에 접속하는 주소, 예: `https://meinname.duckdns.org:8790` |
| `PACO_PORT` | 호스트의 포트 (라우터에서 이 포트로 포트 포워딩) |
| `PACO_TLS_DIR` | PEM 파일이 포함된 폴더 (읽기 전용으로 마운트됨) |
| `PACO_TLS_CERT` / `PACO_TLS_KEY` | 해당 폴더 내 인증서 체인 및 키의 파일 이름 |
| `PACO_DATA_DIR` | 데이터 폴더(데이터베이스, 서명 키). **백업하세요!** |
| `PACO_UID` / `PACO_GID` | 데이터 폴더의 소유자이며 TLS 파일을 읽을 수 있는 사용자 (`id -u`, `id -g`) |
| `PACO_MASTER_KEY` | **마스터 키** (`openssl rand -base64 32`). 저장된 모든 비밀 정보(2FA, 비상 코드, 가족 키, 서명 키)를 암호화합니다. 데이터 폴더에 의도적으로 포함되지 않습니다 – 따라서 데이터 폴더의 사본만으로는 가치가 없습니다. 추가로 비밀번호 관리자에 보관하세요. |

```bash
mkdir -p /pfad/zu/paco-data        # muss PACO_UID gehören
```

## 2. 시작하기

```bash
docker compose -f deploy/docker-compose.yml up -d --build
docker logs -f paco
```

첫 번째 빌드는 몇 분 정도 걸립니다. 서버 **및** Windows 설치 프로그램이 함께 빌드됩니다.

첫 번째 실행 시 서버는 데이터 폴더에 **서명 키** `policy-signing-key.pem`을 생성합니다. 모든 자녀 PC는
정확히 이 키를 신뢰합니다. 이 키가 손실되면 모든 기기를 다시 페어링해야 하므로 백업에 포함해야 합니다
(자세한 내용은 [운영](operations.md) 참조).

## 푸시 알림 (ntfy)

Compose 스택은 추가로 자체 [ntfy](https://ntfy.sh) 서버(컨테이너 `paco-ntfy`)를 시작합니다. 한 번만 설정하면 됩니다:

```bash
# in deploy/.env: PACO_NTFY_PUBLIC_URL=https://<adresse>:8792, PACO_NTFY_DIR=/pfad/zu/paco-ntfy
docker compose -f deploy/docker-compose.yml up -d ntfy
docker exec -it paco-ntfy ntfy user add --role=admin paco     # Passwort vergeben (wird nicht weiter gebraucht)
docker exec paco-ntfy ntfy token add paco                     # Token → PACO_NTFY_TOKEN in deploy/.env
docker compose -f deploy/docker-compose.yml up -d
```

익명 사용자는 **읽기**만 가능하며, PaCo의 토큰으로만 전송할 수 있습니다. 각 가족은 비밀스러운 랜덤
주제를 할당받습니다. 부모는 웹사이트에서 **모바일 알림**을 통해 앱을 설정합니다(QR 코드가 포함된 안내).

## 선택 사항: 홈 네트워크 감시자

자녀 PC가 (최소한 가끔) 서버와 **동일한 네트워크**에 있다면, 작은 추가 컨테이너(`paco-lan-watch`)는
PC가 해당 네트워크에서 켜져 있지만 PaCo가 응답하지 않는 경우(예: 전원이 꺼졌거나 다른 운영체제가 부팅된 경우)
알릴 수 있습니다. 부모는 15분 후 푸시 메시지를 받습니다(기기별로 비활성화 가능). 다른 네트워크의 PC에는
감시자가 도움이 되지 않습니다 – 대신 며칠간 연락이 없으면 경고가 발생합니다.

```bash
# in deploy/.env:
PACO_LAN_TOKEN=$(openssl rand -hex 32)     # Wert eintragen, nicht den Befehl
COMPOSE_PROFILES=lan
# optional: PACO_LAN_INTERFACE=eth0         (Standard: Netzwerkkarte mit der Standardroute)
docker compose -f deploy/docker-compose.yml up -d --build
docker logs paco-lan-watch                 # „PaCo-LAN-Wächter gestartet: Netzwerk an …“
```

작동 방식: 감시자는 매 분마다 ARP를 통해 네트워크에서 응답하는 하드웨어 주소(MAC)를 확인합니다 – ARP는
Windows 방화벽 뒤에서도 모든 켜진 기기가 응답합니다. 따라서 호스트 네트워크에서 유일한 권한인 `NET_RAW`로 실행되며,
주소 목록(토큰 포함)만 PaCo로 전송합니다. PaCo는 이 목록을 자체 PC가 보고하는 주소와 비교하며, 다른 기기에 대해서는
아무것도 저장하지 않습니다. 절전 모드 전에 PC가 잠시 네트워크에서 연결을 끊어, 절전 중에도 응답하는 네트워크 카드가
오작동을 일으키지 않도록 합니다. `PaCo__LanSilentMinutes`를 사용하여 대기 시간을 변경할 수 있습니다.

## 3. 라우터

TCP 포트 `PACO_PORT`(웹사이트, 기본값 8790)와 `PACO_NTFY_PORT`(푸시, 기본값 8792)를 서버로 포트 포워딩하세요.
외부에서 테스트하세요. 예를 들어 Wi-Fi가 없는 모바일 기기에서:
`https://<adresse>:8790`에 접속하면 잠금 아이콘과 함께 로그인 페이지가 표시되어야 합니다.

## 4. 슈퍼 관리자 생성

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-create du@example.org
```

출력에는 **임시 비밀번호**가 포함됩니다. 첫 번째 로그인 시 다음을 수행해야 합니다:

1. 자체 비밀번호 설정(최소 12자) 및
2. 인증 앱(Google Authenticator, Microsoft Authenticator, Aegis 등) 설정 및 비상 코드 기록.

접근 권한을 잃어버렸나요? `admin-reset`은 비밀번호와 2FA를 재설정합니다:

```bash
docker exec -it paco dotnet PaCo.Server.dll admin-reset du@example.org
```

## 5. 부모 초대하기

**관리 → 부모 초대**: 이름, 이메일 및 가족(새롭거나 기존)을 입력하고 생성된 링크를
예: 메신저로 보내세요. 링크는 7일 동안 유효하며 한 번만 사용할 수 있습니다. 이를 통해 부모는 비밀번호를 설정하고
2FA를 설정합니다.

## 업데이트

```bash
git pull
docker compose -f deploy/docker-compose.yml up -d --build
```

데이터베이스 변경 사항은 시작 시 자동으로 적용됩니다. 자녀 PC는 새 설치 프로그램을 실행하고 **업데이트**를
선택하여 업데이트하세요(자세한 내용은 [자녀 PC](client-install.md) 참조).
