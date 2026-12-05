<!-- translated from deploy/easy/LIESMICH.md @ f542a21dfcf88222 – edit the German source, not this file -->

# PaCo-Server – 간단한 설정

기술 지식이 없는 부모님을 위해: 서버는 PC나 작은 홈 서버에서 실행되며, 가급적 항상 켜져 있어야 합니다
(Windows PC, Linux 컴퓨터, Raspberry Pi 4/5, Docker가 지원되는 NAS). 스크립트가 필요한 모든 정보를 묻습니다. 주소, 인증서,
포트 포워딩 및 푸시 알림을 자동으로 설정합니다.

## 준비물

- **Docker**: Windows에서는 [Docker Desktop](https://www.docker.com/products/docker-desktop/), Linux에서는 Compose가 포함된 Docker
- **무료 DuckDNS 계정**: [duckdns.org](https://www.duckdns.org), Google이나 GitHub 등으로 로그인하세요.
  거기서 이름을 하나 만드세요. 예: `familie-mueller-paco`, 그리고 **토큰**을 복사하세요.
  - **이미 Home Assistant용 DuckDNS를 사용 중인가요?** 같은 토큰을 사용하고 PaCo용으로 *두 번째* 이름을 추가하기만 하면 됩니다
    (최대 5개 이름까지 무료). Home Assistant는 변경 없이 계속 실행됩니다.
- **UPnP를 지원하는 라우터**, 또는 두 개의 포트를 수동으로 열어야 합니다(아래 참조).

## 설정 방법

1. 이 폴더를 영구적으로 저장할 위치에 놓으세요. 예: `C:\PaCo-Server` 또는 `~/paco-server`.
2. 실행:
   - **Windows**: **`setup.cmd`**를 두 번 클릭
   - **Linux**: `sh setup.sh`
3. DuckDNS 이름, 토큰 및 이메일 주소를 입력하세요. 2~5분 후 스크립트가 PaCo 페이지 주소와
   임시 비밀번호를 표시합니다.
4. **중요:** `.env` 파일의 내용을 비밀번호 관리기에 복사하세요. 여기에 마스터 키가 포함되어 있습니다.

그런 다음 PaCo 페이지에 로그인하여 자녀 계정을 만들고, 자녀 PC에 PaCo를 설치하세요.

## 라우터

스크립트가 UPnP를 통해 포트 **8790**(PaCo)과 **8792**(Push)을 자동으로 엽니다. 실패할 경우:

- **FRITZ!Box**: *홈 네트워크 → 네트워크 → 네트워크 설정 →* “UPnP 상태 정보 전송”을 켜고,
  *인터넷 → 공유 →* 에서 서버 PC에 대해 “이 장치의 독립적인 포트 공유 허용”을 선택하세요.
  또는 거기서 이 PC를 위해 두 개의 포트 공유(TCP 8790 및 8792)를 수동으로 설정하세요.
- **다른 라우터**: 매뉴얼에서 “UPnP” 또는 “포트 포워딩”을 검색하세요.
- 스크립트가 **“자체 공개 IPv4 없음”**이라고 보고하면(DS-Lite/CGNAT, 예: 일부 케이블 및 광섬유 연결),
  서버가 외부에서 접근할 수 없습니다. 인터넷 서비스 제공업체에 공개 IPv4 주소를 요청하세요. 보통 무료입니다.

## 참고 사항

- **업데이트**: `setup.cmd` 또는 `setup.sh`를 다시 실행하세요. 새 이미지가 다운로드되며, 설정은 유지됩니다.
- **서버 PC는 계속 켜져 있어야 합니다.** 꺼져 있으면 자녀 PC에는 마지막으로 알려진 규칙이 적용됩니다.
  변경 사항과 알림은 서버가 다시 실행될 때만 전달됩니다. Windows에서는 전원 관리 옵션에서 절전 모드를
  끄세요. Docker Desktop은 Windows 로그인 후 자동으로 시작합니다.
- **데이터**는 Docker 볼륨(`paco-server_paco-data` 등)에 저장되며, 이 폴더에는 없습니다. 삭제하려면 `docker compose down -v`를 사용하세요.
- **문제 해결**: `docker compose logs duckdns`로 주소와 인증서를 확인하고, `docker compose logs paco`로 서버 로그를 확인하세요.
