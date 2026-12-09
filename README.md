# 얼티메이트 RPG · 클라이언트 간편 설치기 (`ultirpg-installer`)

Minecraft 1.21.1 (**Fabric**) 기반 **얼티메이트 RPG** 서버 유저를 위한 Windows용 원클릭 클라이언트 모드 설치기입니다.

---

## 유저용 설치 안내

### 1. 다운로드 및 실행
1. [GitHub Releases](https://github.com/BirdWhite/ultirpg-installer/releases/latest)에서 **`UltiRpgInstaller.exe`**를 다운로드합니다. (Windows 10/11 기본 내장 `.NET Framework 4.8` 기반이라 별도 런타임 설치 없이 바로 실행되는 단일 `.exe` 파일입니다.)
2. 실행 시 Windows SmartScreen("Windows의 PC 보호") 창이 뜨면 **추가 정보 → 실행**을 클릭합니다.
3. 설치 전 **공식 마인크래프트 런처가 켜져 있다면 완전히 종료**합니다.

### 2. 설치 방법
1. `.minecraft` 경로를 확인합니다. (기본값 `%APPDATA%\.minecraft` 자동 탐색)
2. **할당 메모리(RAM)**를 선택합니다. (기본 `8 GB (권장)`, 시스템 총 메모리 미만 옵션만 표시)
3. 필요 시 **선택 모드**를 체크합니다. (필수 모드 및 권장 최적화 모드는 기본 포함됩니다.)
4. **설치 시작** 버튼을 누르면 Fabric 1.21.1, 독립 폴더(`.minecraft\UltiRPG`), 전용 런처 프로필, 모드 파일, 서버 목록(`servers.dat`), 기본 게임 설정(`한국어` · `GUI 크기 4`)이 한 번에 구성됩니다.
5. 완료 후 공식 마인크래프트 런처를 실행해 **`얼티메이트 RPG`** 프로필을 선택하고 플레이하세요!

> 기존 `.minecraft\mods` 폴더를 건드리지 않고 `.minecraft\UltiRPG` 독립 폴더를 사용하므로 기존 바닐라/다른 서버 모드와 충돌하지 않습니다.

---

## 포함 모드 목록 (Minecraft 1.21.1 · Fabric)

| 구분 | 모드 | 설명 | 기본 상태 |
| --- | --- | --- | --- |
| **필수** | `Fabric API` | Fabric 모드 실행 필수 기반 라이브러리 | 항상 포함 |
| **필수** | `Simple Voice Chat` | 인게임 근접 음성 채팅 | 항상 포함 |
| **필수** | `Korean Chat Patch` | 마인크래프트 한글 채팅 입력 지원 | 항상 포함 |
| **선택** | `Iris Shaders` | Sodium 호환 셰이더 지원 | 기본 활성화 (해제 가능) |
| **선택** | `JourneyMap` | 실시간 미니맵 및 월드맵 | 기본 활성화 (해제 가능) |
| **최적화** | `Sodium` | 렌더링 엔진 최적화 및 프레임 향상 | 기본 활성화 |
| **최적화** | `ImmediatelyFast` | HUD·엔티티·텍스트 렌더링 최적화 | 기본 활성화 |
| **최적화** | `Entity Culling` | 시야 밖 엔티티 렌더링 생략 | 기본 활성화 |
| **최적화** | `FerriteCore` | 클라이언트 메모리 사용량 절감 | 기본 활성화 |
| **최적화** | `Mod Menu` | 인게임 모드 목록/설정 화면 제공 | 기본 활성화 |

---

## 운영자용 가이드

### 1. 서버 주소 변경 (필수 초기 설정)
[`manifest/mods.json`](manifest/mods.json) 파일의 `server.address` 항목(현재 예시 값 `"play.example.com"`)을 실제 서버 도메인 또는 `IP:포트`로 수정한 뒤 `main` 브랜치에 푸시하세요.

```json
"server": {
  "name": "얼티메이트 RPG",
  "address": "play.your-domain.com"
}
```

### 2. 모드/설정 변경 후 재빌드
`manifest/mods.json`은 빌드 시 `.exe`에 내장되므로, 모드를 바꾸거나 서버 주소를 수정한 뒤에는 로컬에서 다시 빌드해 새 `UltiRpgInstaller.exe`를 배포하세요.
- 상세 스키마와 셰이더팩/설정 파일(`files[]`) 확장은 [`docs/MANIFEST_SCHEMA.md`](docs/MANIFEST_SCHEMA.md)를 참고하세요.

### 3. 로컬 단일 `.exe` 빌드 및 테스트
```powershell
dotnet build src/UltiRpgInstaller.sln -c Release -p:DebugType=none -p:DebugSymbols=false
dotnet test src/UltiRpgInstaller.sln -c Release --no-build
```
빌드 결과물 `src/UltiRpgInstaller/bin/Release/net48/UltiRpgInstaller.exe` 파일 하나만 유저에게 배포하거나 GitHub Releases에 업로드하면 됩니다.

### 4. 외부 매니페스트로 테스트 실행
```powershell
.\UltiRpgInstaller.exe --manifest .\manifest\mods.json
```

---

## 기준 문서
- [아키텍처 문서](docs/ARCHITECTURE.md)
- [매니페스트 스키마](docs/MANIFEST_SCHEMA.md)
- [배포 및 운영 가이드](docs/RELEASE_AND_OPERATIONS.md)
