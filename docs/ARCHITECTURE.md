# ultirpg-installer 아키텍처

Minecraft 1.21.1 (`얼티메이트 RPG` · Fabric) 서버 유저를 위한 Windows용 클라이언트 간편 설치기의 아키텍처 기준 문서입니다.

---

## 1. 핵심 구조: 중계기 설치기 + 버전 고정 원격 매니페스트

- **설치기 `.exe` 내부에 `.jar` 모드를 포함하지 않습니다.**
- 설치기는 실행 시 GitHub 원격 매니페스트(`https://raw.githubusercontent.com/BirdWhite/ultirpg-installer/main/manifest/mods.json`)를 읽어 pinned된 Fabric Loader 버전, 모드 목록, Modrinth CDN 다운로드 URL, SHA-256 해시, 서버 주소를 가져옵니다.
- 일회성 시즌 서버 운영에 맞춰 **Fabric Loader 및 모든 모드 버전을 안정 버전으로 고정(pin)**하되, 테스트 후 모드 교체·서버 주소 변경이 필요하면 `manifest/mods.json`만 수정해 커밋하면 설치기 재배포 없이 즉시 반영됩니다.
- 시즌 동안 단일 `.exe` 링크를 그대로 배포하는 운영 모델이므로 설치기 자체 버전 체크/업데이트 안내 및 복잡한 실시간 차분 동기화 상태 추적은 두지 않고, 단순하고 견고한 **다운로드 + SHA-256 무결성 검증** 흐름을 유지합니다.

---

## 2. 저장소 디렉터리 구조

```text
ultirpg-installer/
├── .github/workflows/release.yml   # 태그(v*) 푸시 시 win-x64 단일 .exe 자동 빌드/릴리즈
├── docs/                           # 프로젝트 기준 문서 (아키텍처, 스키마, 운영 가이드)
├── manifest/mods.json              # 버전 고정 원격 모드 매니페스트 (운영 소스)
├── scripts/update-manifest.ps1     # Fabric Meta + Modrinth API 조회 및 SHA-256 계산 스크립트
└── src/
    ├── UltiRpgInstaller.sln
    ├── UltiRpgInstaller/           # C# WPF (.NET 10, WPF-UI) 클라이언트 설치기
    │   ├── Constants/AppConstants.cs
    │   ├── Models/                 # 매니페스트/옵션/진행률/UI 아이템 모델
    │   ├── Services/               # 매니페스트, 경로, 해시, Fabric, 프로필, 모드, NBT 서비스
    │   ├── ViewModels/             # MainViewModel (CommunityToolkit.Mvvm)
    │   └── Views/                  # MainWindow.xaml (FluentWindow 다크모드)
    └── UltiRpgInstaller.Tests/     # xUnit 단위 테스트
```

---

## 3. 매니페스트 로드 우선순위 (로컬/디버그 Fallback 지원)

`ManifestService`는 다음 순서로 매니페스트를 탐색합니다.

1. **CLI 인자 (`--manifest <경로 또는 URL>`)**: 로컬 개발/테스트 시 특정 `mods.json` 지정
2. **환경 변수 (`ULTIRPG_MANIFEST_PATH`)**: 환경 변수 기반 오버라이드
3. **원격 GitHub Raw URL**: `https://raw.githubusercontent.com/BirdWhite/ultirpg-installer/main/manifest/mods.json`
4. **로컬 Fallback**: 원격 조회 실패(오프라인 등) 시 실행 파일 위치(`AppContext.BaseDirectory`)에서 상위로 올라가며 `mods.json` 또는 `manifest/mods.json` 탐색 (UI에 로컬 폴백 사용 안내 표시)

---

## 4. 설치 파이프라인 및 안전 보장

설치 버튼 클릭 시 `MainViewModel`이 아래 단계를 순차 실행합니다.

1. **공식 런처 실행 여부 확인 (`MinecraftPathService`)**
   - `Minecraft`, `MinecraftLauncher`, `Minecraft.Windows` 프로세스가 실행 중이면 설치를 중단하고 종료 안내를 표시합니다. (`launcher_profiles.json` 덮어쓰기/충돌 방지)
2. **Fabric 1.21.1 버전 설치 (`FabricInstallerService`)**
   - `manifest/mods.json`에 고정된 `fabricLoaderVersion`을 사용해 Fabric Meta API(`https://meta.fabricmc.net/v2/versions/loader/1.21.1/{loaderVersion}/profile/json`)에서 버전 JSON을 받아 `.minecraft/versions/{id}/{id}.json`에 저장합니다.
   - 공식 런처 호환을 위해 같은 폴더에 최소 유효 ZIP 구조(`META-INF/MANIFEST.MF`)의 더미 `{id}.jar`를 생성합니다.
   - `javaDir`를 지정하지 않으므로 유저 PC에 별도 Java가 없어도 공식 런처 내장 Java로 실행됩니다.
3. **독립 `gameDir` 전용 프로필 생성/갱신 (`LauncherProfileService`)**
   - `.minecraft/launcher_profiles.json`이 존재하면 수정 전 `launcher_profiles.json.bak.yyyyMMdd_HHmmss` 백업을 생성합니다.
   - `System.Text.Json.Nodes.JsonNode`로 파싱하여 기존 유저 프로필과 런처 설정 필드를 손대지 않고 그대로 보존합니다.
   - `ultirpg` 프로필(독립 폴더 `.minecraft\UltiRPG`, `lastVersionId = fabricVersionId`, 선택한 RAM `-Xmx{N}G` + G1GC 플래그)만 안전하게 upsert하며 임시 파일 후 원자적 교체합니다.
4. **모드 및 추가 파일 설치/검증 (`ModInstallerService`)**
   - 대상 경로: `<mcDir>\UltiRPG\mods\`
   - 선택된 각 모드에 대해 기존 파일의 **SHA-256**(또는 폴백 SHA-512) 해시가 일치하면 다운로드를 건너뜁니다.
   - 새로 받아야 하는 파일은 `.downloading` 임시 파일로 스트리밍 다운로드한 뒤 해시를 검증하고 통과 시에만 원자적으로 최종 파일명으로 이동합니다. (실패/취소 시 `.downloading` 즉시 삭제)
   - 매니페스트에 등록된 선택 모드 중 유저가 체크 해제한 항목의 정확한 파일명이 `mods/`에 존재하면 정리합니다.
   - 향후 셰이더팩/리소스팩/설정 파일 확장을 위해 `files[]` 항목도 동일한 해시 검증 및 `overwrite` 정책으로 `<gameDir>\<targetDir>`에 설치합니다.
5. **서버 목록 자동 등록 (`ServersDatService` + `NbtDocument`)**
   - 옵션 활성화 및 `server.address`가 유효한 경우 `<gameDir>\servers.dat`를 비압축 Big-Endian NBT로 읽거나 생성합니다.
   - 기존 `servers.dat`가 있으면 `servers.dat.bak.yyyyMMdd_HHmmss` 백업을 생성하고, 동일한 IP(대소문자 무시)가 없을 때만 `{ name, ip }` 엔트리를 추가합니다.
