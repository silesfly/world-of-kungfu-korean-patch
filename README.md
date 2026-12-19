# 대강호: 창룡과 백조 (大江湖之苍龙与白鸟 / The World of Kungfu) 한국어 패치 v1.0.1

Steam 정식판 **《대강호: 창룡과 백조 (AppID 1407450, v1.0.6 / Build 17602089)》**용 무수정 BepInEx 5 한국어 패치입니다.
원본 게임 실행·리소스 파일을 일절 덮어쓰지 않고 메모리 후킹 방식으로 동작합니다.

## 배포본과 현재 작업본

| 구분 | 번역 행 수 | 상태 |
| --- | --- | --- |
| `v1.0.1` ZIP (`WorldOfKungfuKoreanPatch_v1.0.1.zip`) | `30,992`행 | 패키징 완료. `translations.tsv` 7행 추가 + `install.cmd` 필수 페이로드 사전 검증 + 플러그인 버전 `1.0.1` 정렬 |
| 기배포 `v1.0.0` ZIP (`WorldOfKungfuKoreanPatch_v1.0.0.zip`) | `30,985`행 | 기배포 이력 (`RELEASE_NOTES_v1.0.0.md` 기준) |

## 수록 내역
- **게임 텍스트 전수 번역 (v1.0.1 30,992행 / 기배포 v1.0.0 ZIP 30,985행)**: 2단계 전문 무협 번역·퇴고 파이프라인 + 고유명사(무공·인물·별호·문파·장비·특성·지명·업적) 표준 한자 음독 전수 검수 완료 (잔존 한자 0건, 가나 0건, 포맷 오류 0건)
- **무수정 BepInEx 5.4.23.2 플러그인 (`WorldOfKungfuKoreanPatch.dll`)**: `SelectLangObject.Start` 및 UGUI/TMP 동적 폰트 폴백 후킹(경고·오류 0건)
- **한국어 폰트 (SIL OFL 1.1)**: `NotoSansKR-Medium.ttf` + `SongMyung-Regular.ttf`

## 설치 방법
1. 기존에 타 비공식 번역 플러그인(`TWOKF_Sirius_Mod.dll` 등)을 설치한 적이 있다면 충돌 방지를 위해 먼저 제거하거나 백업 폴더로 옮겨 주세요.
2. `WorldOfKungfuKoreanPatch_v1.0.1.zip` 압축을 풉니다. 이전 배포본 `WorldOfKungfuKoreanPatch_v1.0.0.zip`(30,985행 기준)은 `RELEASE_NOTES_v1.0.0.md`에 기록되어 있습니다.
3. `install.cmd`를 실행하거나, 압축 안의 파일들을 `TheWorldOfKongfu.exe`가 있는 폴더(`Steam\steamapps\common\TWOKF\`)에 그대로 복사합니다.
4. Steam에서 게임을 실행합니다.

## 제거 방법
- `uninstall.cmd`를 실행하면 `BepInEx\plugins\WorldOfKungfuKoreanPatch`와 설정 파일이 즉시 제거됩니다. (세이브 파일 및 원본 게임 파일 무손상)

## 저작권 및 라이선스
- 본 배포물에는 원작 게임의 바이너리·에셋 파일이나 제3자 패치 파일이 일절 포함되지 않습니다.
- 동봉된 BepInEx 5는 LGPL-2.1(`LICENSE-BepInEx.txt`), 한국어 폰트(`NotoSansKR-Medium.ttf`, `SongMyung-Regular.ttf`)는 SIL Open Font License 1.1(`BepInEx/plugins/WorldOfKungfuKoreanPatch/fonts/OFL.txt`)을 따릅니다.
