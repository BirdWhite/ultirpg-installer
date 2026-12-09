# 배포 및 운영 가이드

## 1. 서버 주소 및 매니페스트 초기 설정

1. `manifest/mods.json`의 `server.address` 값(`"play.example.com"`)을 실제 서버 도메인 또는 `IP:포트`로 변경합니다.
2. 필요 시 `scripts/update-manifest.ps1`을 실행해 최신 호환 버전/해시를 다시 수집할 수 있습니다. (생성 후에는 해당 버전으로 고정됨)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\update-manifest.ps1
```

---

## 2. 테스트 후 모드 추가·교체·삭제 (`.exe` 재빌드 불필요)

이미 유저에게 배포된 `UltiRpgInstaller.exe`는 실행할 때마다 `main` 브랜치의 `manifest/mods.json`을 원격으로 불러옵니다.

1. `manifest/mods.json`에서 모드를 추가·수정·제거합니다. (또는 `scripts/update-manifest.ps1`의 모드 목록을 수정 후 실행)
2. 변경된 `manifest/mods.json`을 `main` 브랜치에 커밋하고 푸시합니다.
3. 유저가 설치기를 다시 실행하면 자동으로 갱신된 모드 구성을 받아 설치합니다.

> **주의:** `mods/` 안의 구버전 `.jar`를 직접 교체한 경우, 기존에 설치했던 유저에게 안내하거나 `scripts/update-manifest.ps1`로 새 버전을 등록한 뒤 안내해 주세요.

---

## 3. 설치기 `.exe` 빌드 및 GitHub Releases 배포

### 자동 배포 (GitHub Actions)
`.github/workflows/release.yml`이 태그 푸시(`v*`)를 감지해 자동으로 테스트, 단일 `.exe` 빌드, `SHA256SUMS.txt` 생성 및 GitHub Releases 업로드를 수행합니다.

```powershell
git add .
git commit -m "chore: prepare v1.0.0 release"
git push origin main

git tag v1.0.0
git push origin v1.0.0
```

릴리즈가 완료되면 `https://github.com/BirdWhite/ultirpg-installer/releases/latest`에서 `UltiRpgInstaller.exe`를 내려받을 수 있습니다.

### 로컬 단일 `.exe` 수동 퍼블리시 (검증용)

```powershell
dotnet publish src/UltiRpgInstaller/UltiRpgInstaller.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=none -p:DebugSymbols=false -o publish/win-x64
```

생성된 `publish/win-x64/UltiRpgInstaller.exe`는 `.NET` 런타임이 설치되지 않은 Windows 10/11 PC에서도 바로 실행됩니다.

---

## 4. 로컬 매니페스트 테스트

원격 저장소에 푸시하기 전 로컬 `manifest/mods.json`으로 설치기를 테스트하려면 CLI 인자 또는 환경 변수를 사용합니다.

```powershell
.\UltiRpgInstaller.exe --manifest .\manifest\mods.json
```
또는
```powershell
$env:ULTIRPG_MANIFEST_PATH = "C:\path\to\manifest\mods.json"
.\UltiRpgInstaller.exe
```
