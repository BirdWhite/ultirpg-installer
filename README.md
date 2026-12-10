# 얼티메이트 마인크래프트 RPG 서버 간편 설치기 (`ultirpg-installer`)

Minecraft 1.21.1 (**Fabric 0.20.1**) 기반 **얼티메이트 RPG** 서버 유저를 위한 Windows용 간편 모드 설치기입니다.

---

## 유저용 설치 안내

### 1. 다운로드 및 실행
1. [UltiRpgInstaller.exe 직접 다운로드](https://github.com/UltiRPG/ultirpg-installer/releases/latest/download/UltiRpgInstaller.exe) 또는 [GitHub Releases](https://github.com/UltiRPG/ultirpg-installer/releases/tag/release)에서 **`UltiRpgInstaller.exe`**를 다운로드합니다. (Windows 10/11 기본 내장 `.NET Framework 4.8` 기반 단일 실행 파일로 별도 런타임이나 Java 설치가 필요 없습니다.)
2. 실행 시 Windows SmartScreen("Windows의 PC 보호") 창이 뜨면 **추가 정보 → 실행**을 클릭합니다.
3. 설치 전 **공식 마인크래프트 런처가 켜져 있다면 완전히 종료**합니다.

### 2. 설치 방법
1. **설치 경로**를 확인합니다. (기본 `%APPDATA%\.minecraft` 자동 탐색, 정상 경로면 초록색 `✓` 표시)
2. **마인크래프트 할당 메모리**를 선택합니다. (12 GB 이상 PC는 `8 GB (권장)` 기본 선택, 8 GB 이하 PC는 안전을 위해 `4 GB` 자동 선택)
3. 필요 시 **선택 / 최적화 모드**를 조정한 뒤 **설치** 버튼을 누릅니다.
4. 완료 후 공식 마인크래프트 런처를 실행해 **`얼티메이트 RPG`** 프로필을 선택하고 플레이하세요!

### 3. 자동 구성 상세 내용
- **독립 폴더 사용:** 기존 `.minecraft\mods`를 건드리지 않고 `.minecraft\UltiRPG` 독립 폴더를 사용하므로 기존 바닐라/다른 서버 모드와 충돌하지 않습니다.
- **기존 런처 프로필 보호:** `launcher_profiles.json` 수정 전 자동 백업(`launcher_profiles.json.bak.*`)을 생성하며 다른 프로필은 변경하지 않습니다.
- **게임 기본 설정 자동 적용:** 설치 시 `.minecraft\UltiRPG\options.txt`에 **한국어(`lang:ko_kr`)** 및 **GUI 크기 `4`(`guiScale:4`)**가 자동 적용됩니다.

---

## 포함 모드 목록 (Minecraft 1.21.1 · Fabric 0.20.1)

| 구분 | 모드 | 고정 버전 | 설명 | 기본 상태 |
| --- | --- | --- | --- | --- |
| **필수** | `Fabric API` | `0.116.19+1.21.1` | 모드 실행 필수 라이브러리 | 항상 포함 |
| **필수** | `Simple Voice Chat` | `fabric-1.21.1-2.6.22` | 인게임 근접 음성 채팅 | 항상 포함 |
| **필수** | `Korean Chat Patch` | `mc1.21-1.9.6-fabric` | 한글 채팅 입력 지원 | 항상 포함 |
| **선택** | `Iris Shaders` | `1.8.14-beta.1+1.21.1-fabric` | 셰이더 사용 지원 | 기본 활성화 |
| **선택** | `JourneyMap` | `1.21.1-6.0.11+fabric` | 실시간 미니맵 및 월드맵 | 기본 활성화 |
| **최적화** | `Sodium` | `mc1.21.1-0.8.15-fabric` | 프레임 향상 및 그래픽 최적화 | 기본 활성화 |
| **최적화** | `ImmediatelyFast` | `1.6.15+1.21.1-fabric` | 화면·엔티티 렌더링 최적화 | 기본 활성화 |
| **최적화** | `Entity Culling` | `1.12.3` | 시야 밖 오브젝트 렌더링 생략 | 기본 활성화 |
| **최적화** | `FerriteCore` | `7.0.3-fabric` | 메모리 사용량 절감 | 기본 활성화 |
| **최적화** | `Mod Menu` | `11.0.5` | 인게임 모드 목록 및 설정 메뉴 | 기본 활성화 |

---

## 운영자용 가이드

### 1. 모드/설정 변경 후 재빌드
`manifest/mods.json`은 빌드 시 `.exe`에 내장되므로, 모드를 바꾸거나 `gameOptions` 설정을 수정한 뒤에는 로컬에서 다시 빌드해 새 `UltiRpgInstaller.exe`를 배포하세요.
- 상세 스키마와 셰이더팩/설정 파일(`files[]`) 확장은 [`docs/MANIFEST_SCHEMA.md`](docs/MANIFEST_SCHEMA.md)를 참고하세요.

### 2. 로컬 단일 `.exe` 빌드 및 테스트
```powershell
dotnet build src/UltiRpgInstaller.sln -c Release -p:DebugType=none -p:DebugSymbols=false
dotnet test src/UltiRpgInstaller.sln -c Release --no-build
```
빌드 결과물 `src/UltiRpgInstaller/bin/Release/net48/UltiRpgInstaller.exe` 파일 하나만 유저에게 배포하거나 GitHub Releases에 업로드하면 됩니다.

### 3. 외부 매니페스트로 테스트 실행
```powershell
.\UltiRpgInstaller.exe --manifest .\manifest\mods.json
```

---

## 기준 문서
- [아키텍처 문서](docs/ARCHITECTURE.md)
- [매니페스트 스키마](docs/MANIFEST_SCHEMA.md)
- [배포 및 운영 가이드](docs/RELEASE_AND_OPERATIONS.md)
