# 배포 및 운영 가이드

## 1. 모드 매니페스트 갱신 (`scripts/update-manifest.ps1`)

모드 버전/해시를 새로 수집하려면 아래 스크립트를 실행합니다. (생성 후에는 해당 버전으로 고정됨)

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\update-manifest.ps1
```

---

## 2. 모드 구성이나 설정 변경 후 재빌드

`manifest/mods.json`은 빌드 시 `.exe` 내부에 내장됩니다.

1. `manifest/mods.json`에서 모드 목록이나 `gameOptions` / `defaultGameOptions`를 수정합니다. (또는 `scripts/update-manifest.ps1` 실행)
2. 아래 명령으로 로컬에서 테스트 및 단일 `.exe`를 빌드합니다.
3. 단일 `release` 태그 자산을 덮어쓰기 업로드해 고정 다운로드 URL을 유지합니다.

---

## 3. 설치기 `.exe` 로컬 빌드 및 배포

```powershell
dotnet build src/UltiRpgInstaller.sln -c Release -p:DebugType=none -p:DebugSymbols=false
dotnet test src/UltiRpgInstaller.sln -c Release --no-build
gh release upload release src/UltiRpgInstaller/bin/Release/net48/UltiRpgInstaller.exe --repo UltiRPG/ultirpg-installer --clobber
```

- 고정 다운로드 URL: `https://github.com/UltiRPG/ultirpg-installer/releases/latest/download/UltiRpgInstaller.exe`

빌드 후 `src/UltiRpgInstaller/bin/Release/net48/UltiRpgInstaller.exe`는 `Costura.Fody`로 의존 DLL이 모두 통합되어 있으므로, 별도 `.NET` 런타임이나 옆의 `.dll`/`.config` 파일 없이 **이 `.exe` 파일 하나만** Windows 10/11 PC에서 바로 실행할 수 있습니다.

---

## 4. 로컬 매니페스트 테스트

`.exe`를 다시 빌드하지 않고 외부 `manifest/mods.json`으로 테스트하려면 CLI 인자 또는 환경 변수를 사용합니다.

```powershell
.\UltiRpgInstaller.exe --manifest .\manifest\mods.json
```
또는
```powershell
$env:ULTIRPG_MANIFEST_PATH = "C:\path\to\manifest\mods.json"
.\UltiRpgInstaller.exe
```
