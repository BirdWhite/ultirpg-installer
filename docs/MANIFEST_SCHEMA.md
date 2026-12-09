# `manifest/mods.json` 스키마 명세

설치기가 원격 또는 로컬에서 읽어들이는 매니페스트 파일(`manifest/mods.json`)의 표준 JSON 스키마입니다.

---

## 1. 최상위 필드

| 필드 | 타입 | 필수 | 설명 |
| --- | --- | --- | --- |
| `schemaVersion` | `number` | 예 | 스키마 버전 (현재 `1`) |
| `generatedAt` | `string` (ISO-8601) | 아니오 | 매니페스트 생성/갱신 시각 (UTC) |
| `minecraftVersion` | `string` | 예 | 대상 마인크래프트 버전 (예: `"1.21.1"`) |
| `fabricLoaderVersion` | `string` | 예 | 고정(pinned) Fabric Loader 버전 (예: `"0.16.10"`) |
| `profile` | `object` | 예 | 런처 프로필 및 독립 `gameDir` 설정 |
| `server` | `object` | 예 | `servers.dat` 자동 등록용 서버 정보 |
| `gameOptions` | `object` | 아니오 | `<gameDir>\options.txt`에 강제 적용할 키-값 맵 (`lang: "ko_kr"`, `guiScale: "4"`) |
| `mods` | `array` | 예 | Modrinth 기반 설치 대상 모드 목록 |
| `files` | `array` | 아니오 | 셰이더팩/리소스팩/설정 파일 등 확장 파일 목록 (기본 `[]`) |

---

## 2. `profile` 객체

| 필드 | 타입 | 설명 |
| --- | --- | --- |
| `id` | `string` | `launcher_profiles.json` 내 프로필 키 (기본 `"ultirpg"`) |
| `name` | `string` | 런처에 표시될 프로필 이름 (예: `"얼티메이트 RPG"`) |
| `gameDirName` | `string` | `.minecraft` 하위 독립 폴더명 (예: `"UltiRPG"`) |
| `defaultRamGb` | `number` | UI 기본 선택 RAM(GB) (기본 `8`) |

---

## 3. `server` 및 `gameOptions` 객체

| 필드 | 타입 | 설명 |
| --- | --- | --- |
| `server.name` | `string` | 멀티플레이 목록에 표시될 서버 이름 (`"얼티메이트 RPG"`) |
| `server.address` | `string` | 서버 주소 (`"play.example.com"` — 운영 시 실제 주소로 교체) |
| `gameOptions` | `Record<string, string>` | 설치 시 `options.txt`에 강제 반영할 바닐라 설정 (예: `"lang": "ko_kr"`, `"guiScale": "4"`) |

---

## 4. `mods[]` 항목

| 필드 | 타입 | 필수 | 설명 |
| --- | --- | --- | --- |
| `id` | `string` | 예 | Modrinth 프로젝트 슬러그 또는 고유 ID |
| `name` | `string` | 예 | UI 표시 이름 |
| `description` | `string` | 아니오 | 한 줄 설명 |
| `category` | `string` | 예 | `"required"` \| `"optimization"` \| `"optional"` |
| `defaultEnabled` | `boolean` | 예 | UI 초기 체크 여부 (`required`는 항상 활성화·잠금) |
| `version` | `string` | 예 | 고정된 모드 버전 문자열 |
| `filename` | `string` | 예 | `.minecraft\<gameDirName>\mods\` 아래 저장될 파일명 |
| `url` | `string` | 예 | Modrinth CDN 직접 다운로드 URL (`https://cdn.modrinth.com/...`) |
| `size` | `number` | 아니오 | 파일 바이트 크기 (진행률 표시 보조) |
| `sha256` | `string` | 예 | 소문자 64자리 SHA-256 해시 (주 검증 기준) |
| `sha512` | `string` | 아니오 | Modrinth API 제공 SHA-512 해시 (`sha256` 없을 때 폴백) |

### 카테고리별 동작 규칙
- **`required`**: 필수 모드. 체크박스가 항상 선택 상태로 잠겨 있어 해제할 수 없습니다.
- **`optimization`**: 최적화 권장 모드. 기본 체크(`defaultEnabled: true`) 상태로 표시되며 유저가 원하면 해제할 수 있습니다.
- **`optional`**: 선택 모드. 기본 체크(`defaultEnabled: true`) 상태로 표시되며 유저가 취향에 따라 해제할 수 있습니다.

---

## 5. `files[]` 항목 (셰이더팩·설정 확장용)

추후 셰이더팩이나 서버 권장 설정 파일을 함께 배포할 때 사용합니다.

| 필드 | 타입 | 필수 | 설명 |
| --- | --- | --- | --- |
| `id` | `string` | 예 | 고유 식별자 |
| `name` | `string` | 예 | UI/로그 표시 이름 |
| `description` | `string` | 아니오 | 설명 |
| `targetDir` | `string` | 예 | `<gameDir>` 기준 상대 디렉터리 (예: `"shaderpacks"`, `"config"`, `"resourcepacks"`) |
| `filename` | `string` | 예 | 저장할 파일명 |
| `url` | `string` | 예 | 직접 다운로드 URL |
| `size` | `number` | 아니오 | 파일 바이트 크기 |
| `sha256` | `string` | 예* | 소문자 64자리 SHA-256 해시 (`sha256` 또는 `sha512` 중 하나 이상 권장) |
| `sha512` | `string` | 아니오 | SHA-512 해시 |
| `optional` | `boolean` | 예 | 선택 토글 가능 여부 (`false`면 필수 설치) |
| `defaultEnabled` | `boolean` | 예 | `optional: true`일 때 기본 선택 여부 |
| `overwrite` | `boolean` | 예 | `false`면 이미 파일이 있을 때 유지(유저 커스텀 설정 보호), `true`면 해시 검증 후 덮어쓰기 |
