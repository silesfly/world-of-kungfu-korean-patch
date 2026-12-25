# 대강호: 창룡과 백조 (大江湖之苍龙与白鸟 / The World of Kungfu) 한국어 패치 v1.0.3

Steam 정식판 **《대강호: 창룡과 백조 (AppID 1407450)》**용 무수정 BepInEx 5 한국어 패치입니다.
원본 게임 실행·리소스 파일을 덮어쓰지 않고 메모리 후킹 방식으로 동작합니다.

## 배포본

| 구분 | 번역 행 수 | 상태 |
| --- | --- | --- |
| `v1.0.3` ZIP (`WorldOfKungfuKoreanPatch_v1.0.3.zip`) | `31,105`행 | **최신 공개본.** 공용 설치기 연결(게임 시작 시 자동 업데이트 확인), 설치기 창에서 설치·자동 업데이트 끄기·제거, BepInEx 5.4.23.6. 번역 내용은 v1.0.2와 같습니다. |
| `v1.0.2` ZIP (`WorldOfKungfuKoreanPatch_v1.0.2.zip`) | `31,105`행 | 이전 배포본. 화면 문구 조각·한자 숫자·채팅 표시 수정, `密道` 오역 교정, 장면 내장 문구 113행 추가, 무공 단자 셀 `유/무`, 특성 글리프 음독표, `已使用` 도장 전환과 위치 이동, 번역 6행 교정. |
| `v1.0.1` ZIP (`WorldOfKungfuKoreanPatch_v1.0.1.zip`) | `30,992`행 | 이전 배포본. `translations.tsv` 7행 추가. |
| `v1.0.0` ZIP (`WorldOfKungfuKoreanPatch_v1.0.0.zip`) | `30,985`행 | 기배포 이력. |

## 수록 내역
- **게임 텍스트 전수 번역 (`31,105`행)**: 2단계 전문 무협 번역·퇴고 파이프라인 + 고유명사(무공·인물·별호·문파·장비·특성·지명·업적) 표준 한자 음독 전수 검수. 자동 검사 기준 번역 TSV 한자 0건, 가나 0건(원문과 동일한 카오모지 `ﾉ` 1건은 오류 아님), 자리표시자·태그 오류 0건.
- **화면에 도달하는 중국어 상수**: `docs/display-literal-audit.tsv` 분류표 기준 '남음' 0건 · '미확인' 0건.
- **장면·프리팹에 미리 박힌 문구**: `data.unity3d`에서 읽어 낸 표시 445종과 불확실 10종을 번역 대상으로 정리했고 자리표시 77종은 원문을 유지했습니다(`docs/scene-text-audit.tsv`).
- **특성 글리프 음독표**: 특성 구도 표의 이름 첫 글자 332종에 한글 음절 1자(`docs/trait-glyph-map.tsv`, `src/TraitGlyphMap.cs`).
- **무수정 BepInEx 5.4.23.6 플러그인 (`WorldOfKungfuKoreanPatch.dll`, 버전 `1.0.3`)**: UGUI/TMP 번역·글꼴 폴백 후킹, 게임 업데이트로 대상 형식·필드가 사라져도 그 훅만 경고 한 줄을 남기고 꺼짐.
- **한국어 폰트 (SIL OFL 1.1)**: `NotoSansKR-Medium.ttf`, `SongMyung-Regular.ttf`, `OFL.txt`.

## v1.0.3 변경 내역
- **공용 설치기 연결**: 게임이 시작될 때 `HyupPatch\hyup-patcher.exe`가 있으면 백그라운드에서 한 번 실행해 자동 업데이트를 확인합니다. 교체가 중단돼 `hyup-patcher.old.exe`만 남으면 원래 이름으로 복구합니다. 이 실행은 게임 시작을 기다리게 하지 않으며, 파일이 없거나 실행에 실패해도 번역과 게임 실행에는 영향을 주지 않습니다.
- **설치·제거·자동 업데이트 관리**: 설치기 창에서 게임 폴더를 자동으로 찾아 설치하고 설치 상태를 기록합니다. 설치가 끝나면 `HyupPatch` 폴더에 설치기가 놓여 자동 업데이트에 쓰입니다. 설치 창에서 **자동 업데이트** 스위치를 끌 수 있고, **제거**를 고르면 패치를 되돌립니다.
- **배포 구성 정리**: 이전 배포본에 있던 `install.cmd`와 `uninstall.cmd`를 넣지 않았습니다. 설치는 `hyup-patcher.exe` 설치 창 하나로 진행합니다.
- **BepInEx 5.4.23.6**: 공용 런타임을 최신 안정판으로 올렸습니다. 공용 설정 파일 `BepInEx/config/BepInEx.cfg`는 배포 구성에 넣지 않습니다.
- **플러그인 버전 `1.0.3`**: 번역표와 번역 동작은 `v1.0.2`와 같습니다.

## 설치 방법
1. 기존에 타 비공식 번역 플러그인(`TWOKF_Sirius_Mod.dll` 등)을 설치한 적이 있다면 충돌 방지를 위해 먼저 제거하거나 백업 폴더로 옮겨 주세요.
2. `WorldOfKungfuKoreanPatch_v1.0.3.zip` 압축을 **새 빈 폴더**에 풉니다. 압축 안의 파일을 게임 폴더에 바로 덮어쓰지 마세요.
3. `hyup-patcher.exe`를 실행합니다. 설치 창이 Steam 게임 폴더를 자동으로 찾고 현재 상태를 보여 줍니다.
   - 자동으로 찾지 못하면 창의 **게임 폴더 선택**으로 `TheWorldOfKongfu.exe`가 있는 폴더를 지정합니다.
   - **설치**를 누르면 패치 파일을 설치하고, 바꾸기 전의 게임 파일은 백업해 둡니다.
4. Steam에서 게임을 실행합니다.

## 자동 업데이트
- 설치를 마치면 설치기가 게임 폴더의 `HyupPatch\hyup-patcher.exe`에 놓입니다. 게임을 시작할 때 플러그인이 이 설치기를 조용히 호출해 새 판을 확인합니다.
- 새 판 확인과 내려받기는 게임 실행 중 백그라운드에서 이뤄지며, 게임 파일을 바꾸는 적용은 **게임을 완전히 끈 뒤에만** 진행합니다. 확인이나 다운로드에 실패해도 게임 실행과 번역은 그대로 동작하고, 설치 창에는 "새 버전은 확인하지 못했습니다"라고만 나옵니다.
- 설치 창을 열면 설치된 상태에서 **자동 업데이트** 스위치를 켜거나 끌 수 있습니다(켜짐/꺼짐으로 표시). 끄면 게임 시작 시 새 판을 확인하지 않습니다.

## 제거 방법
- `hyup-patcher.exe`를 실행해 설치 창에서 **제거**를 누릅니다. 설치기가 바꾸기 전에 백업해 둔 원본 파일을 되돌리고 패치 파일과 `HyupPatch` 폴더를 정리합니다. 세이브 파일과 원본 게임 파일은 그대로 보존됩니다. BepInEx가 만든 설정 파일(`BepInEx\config\BepInEx.cfg`)은 남겨 둡니다.
- 게임이 켜져 있으면 설치·제거는 게임을 끌 때까지 기다렸다가 이어집니다. 기다리는 동안 **취소**를 누르면 아무 파일도 바뀌지 않습니다.
- 설치 도중 중단된 기록이 있으면 창에서 **되돌리기**를 안내합니다. 안내에 따라 되돌리기를 누르면 작업 전 파일로 복구합니다.

## `payload` 내용을 직접 복사하는 수동 설치 (설치기를 실행할 수 없을 때만)
설치기 없이 패치 파일만 게임 폴더에 직접 넣는 방법입니다. 이 방법으로 설치하면 자동 업데이트와 설치 창의 제거·되돌리기 기록이 남지 않으므로, 가능하면 위 설치 방법을 사용해 주세요.
1. 게임을 끄고 게임 폴더를 백업해 둡니다.
2. ZIP 압축을 빈 폴더에 풉니다.
3. 압축 안의 `hyup-patch.json`을 열어 `components` 목록을 확인합니다. 각 항목의 `asset`은 `payload` 폴더 안의 파일 이름이고, `path`는 그 파일이 들어가야 할 게임 폴더 기준 위치입니다.
4. `payload` 폴더의 각 파일을 게임 폴더의 해당 `path` 위치에 복사합니다(없는 하위 폴더는 만듭니다). 예: `payload\BepInEx-core-BepInEx.dll` → `BepInEx\core\BepInEx.dll`, `payload\winhttp.dll` → `winhttp.dll`.
5. 수동 설치를 되돌리려면 4번에서 복사한 파일과 새로 만든 폴더를 지우고, 백업해 둔 게임 폴더 파일을 되돌립니다.

### `payload`에 들어가는 파일 (설치 위치 기준)
- `BepInEx/core/` — BepInEx 5.4.23.6 런타임 18개 파일
- `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` — BepInEx 5.4.23.6 로더 파일
- `BepInEx/plugins/WorldOfKungfuKoreanPatch/WorldOfKungfuKoreanPatch.dll` — 플러그인 `1.0.3`
- `BepInEx/plugins/WorldOfKungfuKoreanPatch/data/translations.tsv` — 번역표 `31,105`행
- `BepInEx/plugins/WorldOfKungfuKoreanPatch/fonts/` — 한국어 폰트 2종과 `OFL.txt`

`BepInEx/config/BepInEx.cfg`는 들어가지 않습니다.

## 저작권 및 라이선스
- 본 배포물에는 원작 게임의 바이너리·에셋 파일이나 제3자 패치 파일이 일절 포함되지 않습니다.
- [BepInEx 5.4.23.6](https://github.com/BepInEx/BepInEx/blob/v5.4.23.6/LICENSE)과 공용 설치기는 MIT(`licenses/BepInEx.txt`, `licenses/hyup-patcher.txt`), 한국어 폰트(`NotoSansKR-Medium.ttf`, `SongMyung-Regular.ttf`)는 SIL Open Font License 1.1(`BepInEx/plugins/WorldOfKungfuKoreanPatch/fonts/OFL.txt`)을 따릅니다.
