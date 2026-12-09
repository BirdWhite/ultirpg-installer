# ultirpg-installer 아키텍처

Minecraft 1.21.1 (`얼티메이트 RPG` · Fabric) 서버 유저를 위한 Windows용 클라이언트 간편 설치기의 아키텍처 기준 문서입니다.

---

## 1. 핵심 구조: 내장 매니페스트 + Modrinth 실시간 다운로드

- **설치기 `.exe` 내부에 `.jar` 모드를 포함하지 않습니다.**
- `manifest/mods.json`은 빌드 시 설치기 `.exe` 내부 리소스(`EmbeddedResource`)로 함께 포함되며, 설치 시 이 목록을 바탕으로 **Modrinth 공식 CDN**에서 모드를 직접 다운로드합니다.
- 일회성 시즌 서버 운영에 맞춰 **Fabric Loader 및 모든 모드 버전을 안정 버전으로 고정(pin)**하며, 실행 중 원격 매니페스트를 별도로 조회하지 않아 네트워크 오류나 버전 불일치 없이 즉시 실행됩니다.
- 단순하고 견고한 **다운로드 + SHA-256 무결성 검증** 흐름을 유지합니다.

---

## 2. 저장소 디렉터리 구조

```text
ultirpg-installer/
├── docs/                           # 프로젝트 기준 문서 (아키텍처, 스키마, 운영 가이드)
├── manifest/mods.json              # 버전 고정 모드 매니페스트 (.exe 빌드 시 내장됨)
├── scripts/update-manifest.ps1     # Fabric Meta + Modrinth API 조회 및 SHA-256 계산 스크립트
└── src/
    ├── UltiRpgInstaller.sln
    ├── UltiRpgInstaller/           # C# WPF (.NET Framework 4.8 + WPF-UI + Costura.Fody) 설치기
    │   ├── Compatibility/          # net48 호환성 헬퍼
    │   ├── Constants/AppConstants.cs
    │   ├── Models/                 # 매니페스트/옵션/진행률/UI 아이템 모델
    │   ├── Services/               # 매니페스트, 경로, 해시, Fabric, 프로필, 모드, NBT 서비스
    │   ├── ViewModels/             # MainViewModel (CommunityToolkit.Mvvm)
    │   └── Views/                  # MainWindow.xaml (FluentWindow 다크모드)
    └── UltiRpgInstaller.Tests/     # xUnit 단위 테스트
```

---

## 3. 매니페스트 로드 우선순위 (로컬 테스트 오버라이드 지원)

`ManifestService`는 다음 순서로 매니페스트를 로드합니다.

1. **CLI 인자 (`--manifest <파일 경로>`)**: 로컬 개발/테스트 시 특정 `mods.json` 지정
2. **환경 변수 (`ULTIRPG_MANIFEST_PATH`)**: 환경 변수 기반 로컬 파일 오버라이드
3. **내장 리소스 (`UltiRpgInstaller.manifest.mods.json`)**: 기본값. `.exe` 빌드 시 `manifest/mods.json`이 어셈블리에 직접 내장되어 별도 통신 없이 즉시 로드됩니다.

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
6. **게임 기본 설정 강제 적용 (`GameOptionsService`)**
   - `<gameDir>\options.txt`에 매니페스트의 `gameOptions`(`lang:ko_kr`, `guiScale:4`)를 UTF-8(BOM 없음)으로 강제 적용하고, 기존 유저의 다른 옵션 줄은 그대로 보존합니다.
