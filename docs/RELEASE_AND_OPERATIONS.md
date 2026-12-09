# 배포 및 운영 가이드

## 1. 서버 주소 및 매니페스트 초기 설정

1. `manifest/mods.json`의 `server.address` 값(`"play.example.com"`)을 실제 서버 도메인 또는 `IP:포트`로 변경합니다.
2. 필요 시 `scripts/update-manifest.ps1`을 실행해 최신 호환 버전/해시를 다시 수집할 수 있습니다. (생성 후에는 해당 버전으로 고정됨)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\update-manifest.ps1
```

---

## 2. 모드 구성이나 서버 주소 변경 후 재배포

`manifest/mods.json`은 빌드 시 `.exe` 내부에 내장됩니다.

1. `manifest/mods.json`에서 서버 주소(`server.address`)나 모드를 수정합니다. (또는 `scripts/update-manifest.ps1` 실행)
2. 변경된 `manifest/mods.json`을 `main` 브랜치에 커밋하고 푸시합니다.
3. 새 태그(`v1.0.1` 등)를 푸시해 GitHub Releases에서 새 `UltiRpgInstaller.exe`를 발급받거나 로컬에서 다시 빌드합니다.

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

### 로컬 단일 `.exe` 수동 빌드 (검증용)

```powershell
dotnet build src/UltiRpgInstaller.sln -c Release -p:DebugType=none -p:DebugSymbols=false
```

빌드 후 `src/UltiRpgInstaller/bin/Release/net48/UltiRpgInstaller.exe`는 `Costura.Fody`로 의존 DLL이 모두 통합되어 있으므로, 별도 `.NET` 런타임이나 옆의 `.dll`/`.config` 파일 없이 **이 `.exe` 파일 하나만** Windows 10/11 PC에서 바로 실행할 수 있습니다.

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
