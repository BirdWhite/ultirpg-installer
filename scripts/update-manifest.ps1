param(
    [string]$MinecraftVersion = "1.21.1",
    [string]$OutputPath = ""
)

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$RepoRoot = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputPath)) {
    $OutputPath = Join-Path $RepoRoot "manifest\mods.json"
}

$Headers = @{
    "User-Agent" = "UltiRPG/ultirpg-installer/1.1.0 (https://github.com/UltiRPG/ultirpg-installer)"
}

$existingGameOptions = [ordered]@{
    lang     = "ko_kr"
    guiScale = "4"
}
$existingFiles = @()
if (Test-Path $OutputPath) {
    try {
        $existingManifest = Get-Content -Path $OutputPath -Raw -Encoding UTF8 | ConvertFrom-Json
        if ($existingManifest.gameOptions) {
            foreach ($prop in $existingManifest.gameOptions.PSObject.Properties) {
                $existingGameOptions[$prop.Name] = [string]$prop.Value
            }
        }
        $existingGameOptions["lang"] = "ko_kr"
        $existingGameOptions["guiScale"] = "4"
        if ($existingManifest.files) {
            $existingFiles = @($existingManifest.files)
        }
    } catch {
        Write-Warning "Failed to read existing manifest options/files from ${OutputPath}: $_"
    }
}

Write-Host "[1/3] Querying Fabric Meta API for Minecraft $MinecraftVersion..."
$fabricUrl = "https://meta.fabricmc.net/v2/versions/loader/$MinecraftVersion"
$fabricEntries = Invoke-RestMethod -Uri $fabricUrl -Headers $Headers -Method Get
$stableFabric = $fabricEntries | Where-Object { $_.loader.stable -eq $true } | Select-Object -First 1
if (-not $stableFabric) {
    $stableFabric = $fabricEntries | Select-Object -First 1
}
if (-not $stableFabric) {
    throw "No Fabric Loader version found for Minecraft $MinecraftVersion."
}
$fabricLoaderVersion = [string]$stableFabric.loader.version
Write-Host "  Pinned Fabric Loader: $fabricLoaderVersion"

$modDefinitions = @(
    @{ id = "fabric-api"; name = "Fabric API"; description = "모드 실행 필수 라이브러리"; category = "required"; defaultEnabled = $true },
    @{ id = "simple-voice-chat"; name = "Simple Voice Chat"; description = "인게임 근접 음성 채팅"; category = "required"; defaultEnabled = $true },
    @{ id = "korean-chat-patch"; name = "Korean Chat Patch"; description = "한글 채팅 입력 지원"; category = "required"; defaultEnabled = $true },

    @{ id = "sodium"; name = "Sodium"; description = "프레임 향상 및 그래픽 최적화"; category = "optimization"; defaultEnabled = $true },
    @{ id = "immediatelyfast"; name = "ImmediatelyFast"; description = "화면·엔티티 렌더링 최적화"; category = "optimization"; defaultEnabled = $true },
    @{ id = "entityculling"; name = "Entity Culling"; description = "시야 밖 오브젝트 렌더링 생략"; category = "optimization"; defaultEnabled = $true },
    @{ id = "ferrite-core"; name = "FerriteCore"; description = "메모리 사용량 절감"; category = "optimization"; defaultEnabled = $true },
    @{ id = "modmenu"; name = "Mod Menu"; description = "인게임 모드 목록 및 설정 메뉴"; category = "optimization"; defaultEnabled = $true },

    @{ id = "iris"; name = "Iris Shaders"; description = "셰이더 사용 지원"; category = "optional"; defaultEnabled = $true },
    @{ id = "journeymap"; name = "JourneyMap"; description = "실시간 미니맵 및 월드맵"; category = "optional"; defaultEnabled = $true }
)

$tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("ultirpg-manifest-" + [System.Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $tempDir -Force | Out-Null

$modsResult = New-Object System.Collections.Generic.List[object]

try {
    Write-Host "[2/3] Querying Modrinth API v2 and computing SHA-256 hashes..."
    $loadersJson = '["fabric"]'
    $gameVersionsJson = '["' + $MinecraftVersion + '"]'
    $loadersEncoded = [System.Uri]::EscapeDataString($loadersJson)
    $gameVersionsEncoded = [System.Uri]::EscapeDataString($gameVersionsJson)

    $ultiClientUrl = "https://github.com/UltiRPG/ultirpg-client/releases/latest/download/ultirpg-client.jar"
    $ultiClientFile = Join-Path $tempDir "ultirpg-client.jar"
    Write-Host "  - ultirpg-client (release) -> ultirpg-client.jar"
    Invoke-WebRequest -Uri $ultiClientUrl -Headers $Headers -OutFile $ultiClientFile -UseBasicParsing
    $ultiClientSha256 = (Get-FileHash -Path $ultiClientFile -Algorithm SHA256).Hash.ToLowerInvariant()
    $ultiClientSize = (Get-Item -Path $ultiClientFile).Length
    Remove-Item -Path $ultiClientFile -Force

    $modsResult.Add([ordered]@{
        id             = "ultirpg-client"
        name           = "UltiRPG Client"
        description    = "전용 스킬·메뉴 단축키 모드"
        category       = "required"
        defaultEnabled = $true
        version        = "0.1.0"
        filename       = "ultirpg-client.jar"
        url            = $ultiClientUrl
        size           = [int64]$ultiClientSize
        sha256         = $ultiClientSha256
        sha512         = ""
    })

    foreach ($mod in $modDefinitions) {
        $slug = $mod.id
        $apiUrl = "https://api.modrinth.com/v2/project/$slug/version?loaders=$loadersEncoded&game_versions=$gameVersionsEncoded"
        $versions = Invoke-RestMethod -Uri $apiUrl -Headers $Headers -Method Get

        if (-not $versions -or $versions.Count -eq 0) {
            throw "No compatible 1.21.1 Fabric version found on Modrinth for '$slug'."
        }

        $selectedVersion = $versions | Where-Object { $_.version_type -eq "release" } | Select-Object -First 1
        if (-not $selectedVersion) {
            $selectedVersion = $versions | Select-Object -First 1
        }

        $fileObj = $selectedVersion.files | Where-Object { $_.primary -eq $true -and $_.filename -like "*.jar" } | Select-Object -First 1
        if (-not $fileObj) {
            $fileObj = $selectedVersion.files | Where-Object { $_.filename -like "*.jar" } | Select-Object -First 1
        }
        if (-not $fileObj) {
            throw "No .jar file found for '$slug' version '$($selectedVersion.version_number)'."
        }

        $tempFile = Join-Path $tempDir $fileObj.filename
        Write-Host "  - $slug ($($selectedVersion.version_number)) -> $($fileObj.filename)"
        Invoke-WebRequest -Uri $fileObj.url -Headers $Headers -OutFile $tempFile -UseBasicParsing

        $expectedSha512 = ""
        if ($fileObj.hashes -and $fileObj.hashes.sha512) {
            $expectedSha512 = ([string]$fileObj.hashes.sha512).ToLowerInvariant()
            $actualSha512 = (Get-FileHash -Path $tempFile -Algorithm SHA512).Hash.ToLowerInvariant()
            if ($actualSha512 -ne $expectedSha512) {
                throw "SHA-512 mismatch while downloading '$($fileObj.filename)': expected $expectedSha512, got $actualSha512"
            }
        }

        $actualSha256 = (Get-FileHash -Path $tempFile -Algorithm SHA256).Hash.ToLowerInvariant()
        $fileSize = (Get-Item -Path $tempFile).Length
        Remove-Item -Path $tempFile -Force

        $modsResult.Add([ordered]@{
            id             = $mod.id
            name           = $mod.name
            description    = $mod.description
            category       = $mod.category
            defaultEnabled = [bool]$mod.defaultEnabled
            version        = [string]$selectedVersion.version_number
            filename       = [string]$fileObj.filename
            url            = [string]$fileObj.url
            size           = [int64]$fileSize
            sha256         = $actualSha256
            sha512         = $expectedSha512
        })
    }
}
finally {
    if (Test-Path $tempDir) {
        Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host "[3/3] Writing manifest to $OutputPath..."
$manifest = [ordered]@{
    schemaVersion       = 1
    generatedAt         = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    minecraftVersion    = $MinecraftVersion
    fabricLoaderVersion = $fabricLoaderVersion
    profile             = [ordered]@{
        id           = "ultirpg"
        name         = "얼티메이트 RPG"
        gameDirName  = "UltiRPG"
        defaultRamGb = 8
        icon         = "Enchanting_Table"
    }
    gameOptions         = $existingGameOptions
    mods                = $modsResult
    files               = $existingFiles
}

$outputDir = Split-Path -Parent $OutputPath
if (-not (Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}

$json = $manifest | ConvertTo-Json -Depth 10
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
[System.IO.File]::WriteAllText($OutputPath, $json + "`n", $utf8NoBom)

Write-Host "Done! Generated $($modsResult.Count) mods in $OutputPath."
