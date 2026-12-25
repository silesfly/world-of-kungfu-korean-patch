# 대강호: 창룡과 백조 한국어 패치 v1.0.3

## 배포 (2026-12-26)
- 플러그인은 2026-12-25 검토 수정본(로더 MIT 고지 분리, 설치기 교체 중단 복구)이고 그 뒤 코드 변경은 없다. 공용 설치기는 hyup-patcher `74d865d` 깨끗한 클론에서 빌드했다.
- 릴리스에는 ZIP 하나가 아니라 **파일 31개를 모두** 올린다. 자동 업데이트가 `hyup-patch.json`을 읽고 개별 파일을 받는다. 다시 빌드하면 설치기 해시가 바뀌므로 매니페스트도 다시 만들어야 한다.

| 파일 | 바이트 | SHA-256 |
| --- | --- | --- |
| `WorldOfKungfuKoreanPatch_v1.0.3.zip` | 17,864,845 | `7f6794709d31dbba0b81592ae414e7b10a4c211d2829b70d0eac655c37cbd8e8` |
| `hyup-patcher.exe` | 19,922,944 | `67d6943f1ebc152749b563433b3fcab1ec582efe8f032e46e475c6b1d0dff8a1` |
| `hyup-patch.json` | 7,558 | `cdfed37dad9519b035c12e8e182d1fee1f77a651f7f1c26213955a3caea16a89` |
| `patch.json` | 2,021 | `97a23208b731b4cb19f7e664197aba18adc104de6770fbc784e320b3e92b0e05` |
| 릴리스 `SHA256SUMS.txt` | 3,000 | `d32992a906b3a59d7a80eb5718771d654f70fd7a5b4d96d536fd63f73635588c` |
| `WorldOfKungfuKoreanPatch.dll` | 46,080 | `65e1285306ec746ea83cbd18a0b9e24747e5bf49e42bbb144bb4af3c47085472` |

- 저장소의 `SHA256SUMS.txt`에는 ZIP·설치기·DLL·번역표와 문서 표 2개를, 릴리스의 `SHA256SUMS.txt`에는 나머지 공개 파일 30개를 적는다.

### 확인한 것 (Windows, Steam 빌드 17602089, 배포 ZIP에서 푼 설치기)
- 플러그인 Release 재빌드가 배포 DLL과 같은 해시(경고·오류 0), RuntimeChecks 83/83, 설치기 저장소의 포장 왕복 시험 통과.
- 새로 설치: 26개 파일 해시 일치, `v1.0.3 ready | Strings=31105, SansTmp=OK, LegacyFont=OK`, 한국어 메인 메뉴.
- v1.0.2 수동 설치본 위에 덮어쓰기: 26개 파일 일치, 한국어 메인 메뉴.
- 게임을 켠 채 다시 설치·제거: 대기 화면이 나오고 **취소**하면 바뀐 파일 0.
- 자동 업데이트 스위치 켜짐/꺼짐 저장. 버전 확인 실패 때 오류 화면 없이 "새 버전은 확인하지 못했습니다"만 표시.
- 제거: 원본 게임 파일과 세이브 변화 없음. `BepInEx\config\BepInEx.cfg`와 빈 `BepInEx\patchers` 폴더는 남는다.

### 공개 뒤 확인 (2026-12-26)
- 로그인 없이 받은 릴리스 파일 31개가 모두 위 산출물과 같은 해시. `releases/latest`의 매니페스트는 1.0.3.
- 공개 ZIP에서 푼 설치기: "최신 한글패치를 쓰고 있습니다", 최신 1.0.3, 오류 표시 없음.
- 마지막 확인 시각을 이틀 전으로 돌리고 게임을 켜면 새로 확인하고 오류 없이 시각을 갱신. 설치된 파일은 그대로.

### NOT_RUN
- 실제 새 판을 GitHub에서 받아 적용하는 교체(v1.0.3 다음 판이 있어야 가능), 마우스 조작, 메뉴 이후 화면과 세이브 불러오기·저장.

## 준비 기록 (2026-12-25)

## v1.0.3 변경 지점 (P1~P3)

| 파일 | 지점 | 결과 |
| --- | --- | --- |
| `src/EngineLauncher.cs` | 새 파일 | 대강호 전용 참조 없는 공용 `HyupPatch.EngineLauncher`(namespace `HyupPatch`). `EnginePath` = `<game root>\HyupPatch\hyup-patcher.exe`, 인자 `-mode auto -quiet -game-dir "<game root>"`, Windows 규칙으로 경로 인용(공백·포함 따옴표·끝 백슬래시 처리). `UseShellExecute=false`, `CreateNoWindow=true`, 백그라운드 스레드에서 `Process.Start`, 종료 대기 없음. exe 없으면 즉시 반환, 전체 try/catch, 실패는 경고 한 줄만. |
| `src/WorldOfKungfuKoreanPatch.cs` | `TwokfKoreanPatchPlugin.Awake` | `HyupPatch.EngineLauncher.Launch(Paths.GameRootPath, Log)` 한 번 호출(TSV 적재 전). 플러그인 설정 토글 없음. `BepInPlugin` 버전과 ready 로그 `1.0.3`. |
| `patch.json` | 새 파일(루트) | 예시를 복사해 `version` `1.0.3`으로 맞추고 `previous`를 실제 공개 ZIP 기준 9개 항목으로 교정. |
| `tools/RuntimeChecks/RuntimeChecks.cs` | `CheckEngineLauncher` | 호출 시험 6개 추가(공백 경로, 끝 백슬래시, 내장 따옴표 인용, exe 경로, 시작 옵션, exe 없음 무동작). |
| `tools/prepare-payload.ps1` | 새 파일 | 공식 BepInEx 5.4.23.6 `win_x64` 압축에서 설치 파일만 골라 `payload/`(hyup-pack `-deploy` 입력)를 만드는 스크립트. `BepInEx/config/BepInEx.cfg`·문서·`install.cmd`·`uninstall.cmd` 제외. |
| `README.md` / `RELEASE_NOTES_v1.0.3.md` | 플레이어 문서 | 설치기 사용법, 자동 업데이트와 끄기, 제거, `payload` 수동 복사, payload 내용, v1.0.3 변경·확인/미확인 범위. `install.cmd`/`uninstall.cmd` 안내 삭제. |
| `.gitignore` | `payload/` | 페이로드 빌드 산출물이 커밋되지 않게 추가. |

### P2 `previous` 해시 근거 (실제 공개 릴리스 ZIP, `gh release download`)

- `v1.0.0` 태그 `v1.0.0-20261218`, 자산 `WorldOfKungfuKoreanPatch_v1.0.0.zip` 6,558,949바이트 SHA-256 `ccef6f6dc0033ed7dbf31f8a48b92b4f37d76a8c95c37f435698bb9e185ca603`: DLL `2a58603a…`, TSV `c922a204…`.
- `v1.0.1`: 자산 6,560,444바이트 SHA-256 `ac1f06fce682fd51dbfa7b543fb80a9e0ad35584634e0c7d838dceabfd9caf22`: DLL `7ba6a4be…`, TSV `56f3e8e4…`.
- `v1.0.2`: 자산 6,578,835바이트 SHA-256 `941a547239c21f9d7a81a5a2f630511a48d33b673e649f3a94ffa409edbd0315`: DLL `8356161d…`, TSV `cc61d71e…`.
- 글꼴 3파일은 세 릴리스 모두 동일: `NotoSansKR-Medium.ttf` `5239a89c…`, `SongMyung-Regular.ttf` `7f90ab20…`, `OFL.txt` `40bd3f35…`.
- 합계 `previous` 9항목(DLL 3 + TSV 3 + 글꼴 3). BepInEx 로더 파일(`BepInEx/core/**`, `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `BepInEx/config/BepInEx.cfg`)은 넣지 않았다. 작업 트리의 `SHA256SUMS.txt`나 이전 예시의 미공개 `4aba8143…` DLL 해시는 쓰지 않았다.
- 현재 `hyup-patcher` 검증기(`internal/patchcfg.Parse`) 실행 결과: `VALID patch_id=world-of-kungfu version=1.0.3 previous=9 targets=4 game=1407450/TheWorldOfKongfu.exe`.

### P3 BepInEx 최신 안정판 확인과 차이

- 공식 GitHub 릴리스 API 확인: 최신 안정판(prerelease=false, draft=false)은 `v5.4.23.6`(2026-10-23 게시). 기존 v1.0.2 페이로드는 `5.4.23.2`였다.
- 바뀐 파일: `.doorstop_version` `4.3.0`→`4.6.0`, `winhttp.dll` `d3b62f4c…`→`0f39399e…`, `BepInEx/core/0Harmony20.dll`, `BepInEx.Harmony.dll`, `BepInEx.Preloader.dll/.xml`, `BepInEx.dll/.xml`, `HarmonyXInterop.dll`. 그대로인 파일: `0Harmony.dll`, `0Harmony.xml`, `BepInEx.Harmony.xml`, `Mono.Cecil*`, `MonoMod*`, `doorstop_config.ini`. 공식 `BepInEx_win_x64_5.4.23.6.zip` SHA-256 `6c57a714a892efb4e9e1fef63d608a3391f30ec984031c465404e4ee381a0755`(642,076바이트, 22파일), 업스트림 changelog 10커밋(UnityDoorstop 4.6.0, macOS arm64, chainloader 로그 콜백 수정 등).
- 공식 ZIP에는 `BepInEx/config/BepInEx.cfg`가 없지만, 배포 구성에 섞이지 않도록 준비 스크립트가 허용 목록만 복사하고 `BepInEx/config/BepInEx.cfg` 존재 시 실패한다. BepInEx 5.4.23.6으로 올린 뒤 게임 실행도 확인했다(위 「확인한 것」).

### ZIP 포장 절차

1. 플러그인 Release 빌드(Windows): `dotnet.exe build src\WorldOfKungfuKoreanPatch.csproj -c Release -p:GameDir="C:\Program Files (x86)\Steam\steamapps\common\TWOKF"` → `src\bin\Release\net472\WorldOfKungfuKoreanPatch.dll`(배포 해시는 위 표).
2. 글꼴 3파일(`NotoSansKR-Medium.ttf`, `SongMyung-Regular.ttf`, `OFL.txt`)을 v1.0.2 공개 ZIP의 `BepInEx\plugins\WorldOfKungfuKoreanPatch\fonts\` 또는 같은 해시가 있는 폴더에서 준비한다.
3. `powershell.exe -WindowStyle Hidden -NoProfile -NonInteractive -InputFormat None -ExecutionPolicy Bypass -File tools\prepare-payload.ps1 -PluginDll <빌드 DLL> -FontsDir <글꼴 폴더> -OutDir payload` 실행. `-BepInExZip`을 주지 않으면 공식 `BepInEx_win_x64_5.4.23.6.zip`을 내려받아 SHA-256을 검증한다. 결과 `payload\`에는 `patch.json` + 설치 파일 26개가 들어가고 `BepInEx/config/BepInEx.cfg`, `install.cmd`, `uninstall.cmd`, 문서·라이선스·changelog는 없다.
4. `hyup-patcher` 저장소에서 공용 설치기(`hyup-pack`과 `hyup-patcher.exe`, Windows 빌드)를 준비한다. 현재 `hyup-pack` CLI는 `-deploy`, `-exe`, `-out`, `-tag`, `-zip-name`, `-installer`를 받는다.
5. `hyup-pack -deploy payload -exe <hyup-patcher.exe> -out <출력 폴더> -zip-name WorldOfKungfuKoreanPatch_v1.0.3.zip` 실행. 결과 ZIP의 `hyup-patcher.exe`·`patch.json`·`hyup-patch.json`·`payload/<asset>`(평탄화 자산) 구조와 `BepInEx/config/BepInEx.cfg` 부재를 확인한다.
6. 루트 `SHA256SUMS.txt`와 릴리스 노트의 크기·해시를 새 산출물로 갱신하고, 출력 폴더의 31개 파일을 릴리스에 모두 올린다.

### 코드·문서 충돌

| 항목 | 내용 | 상태 |
| --- | --- | --- |
| 설치 경로 이중화 | 이전 `README.md`는 `install.cmd`/`uninstall.cmd`를 안내했으나 새 ZIP에서 제외하고 설치기 창 하나로 통일 | **RESOLVED** — README 재작성, 준비 스크립트에서 제외. 저장소의 `install.cmd`/`uninstall.cmd`는 과거 파일로 남아 있고 배포 구성에 들어가지 않음 |
| 버전·BepInEx | 이전 README·문서는 v1.0.2 / BepInEx 5.4.23.2 기준 | **RESOLVED** — README·릴리스 노트를 v1.0.3 / 5.4.23.6으로 갱신 |
| `previous` 예시 | `hyup-patcher/examples/world-of-kungfu/patch.json`이 v1.0.0·v1.0.2 DLL 해시를 빠뜨리고 미공개 해시 `4aba8143…`을 포함 | **RESOLVED** — 이 저장소 루트 `patch.json`은 실제 공개 ZIP 기준 9항목. 다른 저장소 예시는 그대로 둠 |
| `SHA256SUMS.txt` | 저장소 루트 파일이 v1.0.2 항목을 담고 있었음 | **RESOLVED** — v1.0.3 항목으로 갱신 |
| `install.cmd` 문구 | `v1.0.2` 완료 문구가 남은 과거 파일 | **RESOLVED** — 새 배포 구성에서 제외하고 README에서 안내 삭제. 파일 자체는 이력 보존을 위해 삭제하지 않음 |

---

# 대강호: 창룡과 백조 한국어 패치 v1.0.2

- 당시 상태: `v1.0.2` 공개 준비 완료(`release/v1.0.2` 단일 커밋, `fix/display-leaks`와 같은 트리). 5090 Windows 실기(2026-12-24, 1280×720 창)에서 특성 목록 120×120 카드 「사용됨」 겹침 해소·해제/재선택 전환·무공 「범위 증폭」 유/무·메뉴→불러오기→필드 정상·BepInEx 경고·오류·예외 0 확인, 독립 코드 검토 승인. 80×80 작은 카드는 1280×720에서 「사용됨」이 뭉쳐 보이고 1920×1080 실기·동료 화면·실제 장착·저장 왕복·게임 중 언어 전환은 NOT_RUN(아래 절). 공개 전 점검에서 문서와 DLL 디버그 정보의 개인 경로·내부 호스트 이름을 제거하고 DLL 재빌드·재포장 완료(31파일, 아래 「공개 전 점검 정리」·「배포 ZIP」). 2026-12-25 공개했다.
- 번역 행 수 `31,105`행(직전 `30,992`행 + 신규 113행 = 표시 103 + 불확실 7 + 덮임 3). 이번 3·4차 수정은 값 교정 6행만 있어 행 수 불변.

## v1.0.2 변경 지점

| 파일 | 지점 | 원문/이전 | 결과 |
| --- | --- | --- | --- |
| `translations.tsv` | `[teammates]` 13행 | `[동료]`/`[아군]` | `[teammates]` 토큰 복원 |
| `translations.tsv` | `密道`·`密洞` 48행 | `밀도`/`밀로`/`밀동`/`비급 통로` | `비밀 통로`/`비밀 동굴`로 교정(물질의 `密度`=밀도 행은 없고, `密`(빽빽함)에서 나온 정상 `밀도` 3행은 그대로) |
| `src/DisplayFragmentMap.cs` | 새 파일 | — | 조각 표 22리터럴 + 합성문 14 + 표시 시점 리터럴 1 |
| `src/WorldOfKungfuKoreanPatch.cs` | `MapController.Explore` | 중국어 상수 7개 | 한국어 조각으로 `ldstr` 교체 |
| 〃 | `Menu2Controller.Open` | 6개 | 〃 |
| 〃 | `SkillHoverShowInfo.SkillUI` | 8개 | 〃 (현재 빌드에서는 일부가 `""`로 덮여 표시 미도달, 방어적 교체) |
| 〃 | `FormatDynamicText` 대체 문구 | `写死数值` 1개 | 한국어 조각 |
| 〃 | `FormatDynamicText` 닉네임 삽입 | `List<string>.get_Item` 전부에 삽입 | `m_NicknameList`에서 읽은 항목만 삽입(`ReadsNicknameList` 게이트). 그 모양이 없으면 원본 IL 유지 |
| 〃 | `TraitPackageController` 2곳 | `row.Note` | `Note_Trans` 표시(`Note` 폴백) |
| 〃 | `ConvertToChineseNumber`/`Translate2Hanzi` | 한자 숫자 | 아라비아 숫자 Prefix(호출 경로는 표시 전용, `docs/display-call-trace.tsv`) |
| 〃 | `MapController.Chat`/`AddChatList` | CSV 원문 채팅 | 표시 시점 번역(저장 값 불변) |
| 〃 | `PatchClasses` | 속성 조회가 `try` 밖 | 속성 조회·패치 호출을 한 `try`로, 형식이 사라진 훅이 뒤 훅을 막지 못함 |
| 〃 | 8개 훅 + `gang_tableI18n.AddLoad`/`SelectLangObject.Start` | 본문이 필드를 직접 읽고 필드 null이면 조용히 반환 | 본문을 `Apply`로 분리하고 `HookGuard.Run`으로 격리. `HookGuard.Require`로 필수 필드(`rowDict`, `text`) 부재도 경고 1회 + 그 훅만 비활성 |
| `src/AssemblyInfo.cs` | 새 파일 | — | `InternalsVisibleTo("…HookFixtures")` (테스트 픽스처 전용) |
| `docs/display-literal-audit.tsv` | 새 파일 | — | 화면 관련 중국어 상수 228건 분류 + 근거 |
| `docs/display-call-trace.tsv` | 새 파일 | — | `FormatDynamicText`·`ConvertToChineseNumber`·`Translate2Hanzi` 호출 17곳의 결과 소비 경로 |
| `tools/DisplayAudit/` | 정적 IL 검사 | — | 조각·합성문·TSV·표시 표면·분류표·호출 경로·저장 범위·닉네임 게이트·장면 문구표·글리프 표·레이아웃 멤버(접근자 `get_`/`set_` 포함) 검사(`trace` 모드로 위 표 재생성) |
| `tools/RuntimeChecks/` | 라이브 검사 | — | 플러그인 실제 코드 실행(인자 4개 모두 필수) |
| `tools/HookFixtures/` | 테스트 전용 어셈블리 | — | 없는 형식 훅·필드 소실·필수 필드 부재 픽스처(배포물 미포함) |
| `install.cmd:51` | `v1.0.1` | `v1.0.2` (CRLF 유지) |
| `README.md` | 버전·배포 표·변경 내역·설치 안내 | v1.0.2 ZIP 배포 상태 |

## 2차 수정 (화면 잔여 결함, v1.0.2b 근거)

| 항목 | 원인 | 결과 |
| --- | --- | --- |
| 모닥불 `烧烤` 등 장면·프리팹 내장 문구 | 프리팹·장면이 `UI.Text`/TMP 값을 직접 deserialize해 setter 후크를 타지 않고, `translations.tsv`에도 없음 | 5090에서 `data.unity3d`를 읽기 전용으로 열어 5,138개 텍스트 개체 → 중국어 532종 추출. `docs/scene-text-audit.tsv`에 표시 445 / 자리표시 77 / 불확실 10으로 분류, 표시·불확실 455종을 TSV에 보장(신규 113행 = 표시 103 + 불확실 7 + 덮임 3), `烧烤`→`굽기` |
| 무공 `범위 피해 증가` 값 `否`→`아` | `Range/AddDamage/Num`은 폭 1글자 셀인데 일반 표가 `是/否`를 `예/아니`로 옮김 | 2차: `SingleCharCells`가 **이 셀에서만** `是`→`유`, `否`→`무` — 그러나 실기 셀에는 이미 번역된 `예`/`아니`가 닿아 그대로 통과했다(5090 `life.log` `source false=아니 true=예`, `Dno/Dyes.labels`의 `AddDamage/Num`=`아니`/`예`). 3차에서 네 단어로 확장 |
| 특성 구도 한자/한글 혼재 | `TraitIconController.InitTraitIcon`이 `b06Row.name[0]` 한 글자를 쓰고, 일반 표가 `无`/`一`/`好`만 단어로 번역 | `src/TraitGlyphMap.cs`(332자) + `Patch_TraitIcon_InitTraitIcon` Postfix가 그 셀만 덮어씀. 325자는 번역된 특성명 음독, 7자(`左匿抚嗜以木胠`)는 표준 음독. 글자 크기 140pt·앵커 그대로 |
| `已使用` 도장 | 2차 기록이 틀렸다. 실제 표시는 이미지다: `Used` 개체가 `Image` + `LangSelect`(sprite `ues-cn`), 자식 `TextMeshProUGUI`(`사용됨`)는 `active=False`. TMP 후크만으로는 보이는 도장을 바꿀 수 없다 | 3차: `LangSelect` 동작(아래) 확인 후 `LangSelect.Start` 후크가 중국어 그림을 끄고 자식 글자를 켠다. `docs/scene-text-audit.tsv`의 `已使用` 행 근거도 이미지 표시로 고침 |
| `shop2.png` 상점 라벨 겹침 | 하네스 전용(원본 C 상점도 같은 검은 안내창에 가림) | 수정하지 않음. 2차의 '레이아웃 무영향' 단정은 검사 도구가 접근자(`get_`/`set_`)를 못 봐서 근거가 약했다 — 3차에서 접근자까지 보게 고쳤고 플러그인 IL의 레이아웃 멤버 참조는 여전히 **0건**이다(음성 대조: 게임 어셈블리를 같은 검사에 넣으면 812건 적발) |
| 화면 문구 추가 | — | `docs/scene-text-audit.tsv` 532행, `docs/trait-glyph-map.tsv` 332행 |

## 3차 수정 (5090 실기 불합격 2건 + 리뷰 4건)

| 항목 | 원인 | 결과 |
| --- | --- | --- |
| 무공 `범위 피해 증가` 값이 `아`/`예` | 게임 `CommonFunc.I18nGetLocalizedValue(I18N_True/I18N_False)`가 이미 `예`/`아니`를 돌려주므로 셀에는 `是/否`가 아니라 번역된 단어가 닿는다. 2차 규칙은 `是/否`만 봤고 `value.Length != 1`이면 그대로 돌려보내 `아니`가 한 글자 박스에서 `아`로 잘렸다 | `SingleCharCells.RangeFlagByWord`에 `예`→`유`, `아니`→`무` 추가. 길이 조건 대신 네 단어 포함 여부로 판정(`IsCandidate`), 셀은 여전히 `Range/AddDamage/Num` 한 곳. 다른 칸과 번역표의 `예/아니`(`是`/`否` 전역 행 포함) 불변 |
| `已使用` 도장이 중국어 그림 | `LangSelect`는 자기 개체의 Text/TMP 텍스트와 `Image.sprite`만 언어별로 고르고 **자식 활성 상태는 바꾸지 않는다**. 한국어는 지원 4개 언어가 아니라 `InitLang`의 `default` 갈래로 떨어져 `spriteCHN`(`ues-cn`)이 계속 선택됐고, 같이 들어 있는 번역 TMP(`사용됨`)는 어떤 언어에서도 켜지지 않는다 | `LangSelect.Start` Postfix(표시 시점)가 그림(`ues-cn`) + 자식 `Text`(Text/TMP 보유, 꺼져 있음) 조건에서 Image를 끄고 자식을 켠다. 3차는 그림만 끄고 자식을 켰고 글자 크기 35pt·Rect 200×50을 그대로 둬 큰 특성 글자와 겹쳤다 → **4차에서 위치·크기를 카드 오른쪽 위 띠로 옮긴다**(아래 4차 절). 색·외곽선은 프리팹 값 그대로. `HookGuard.Run`으로 감쌈 |
| setter 후크 비용 | 매 글자 갱신마다 부모 2단계와 이름 3개를 조회 | `SingleCharCells.IsCandidate`로 후보 4단어를 먼저 보고, 맞을 때만 부모를 조회 |
| 번역 6행 | 뜻 반전·표기 불일치·조사 오류·이름표 넘침 | `31018` `…교체하면 「재전투」를 선택할 수 있습니다`→`…교체하려면 「재전투」를 선택하세요`(끝 `\r\n` 유지), `锻造值` 2행(`30934`/`30995`)→`단조 수치` 통일, `恢复构买`→`구매 복원`(`恢复购买`은 이미 `구매 복원`), `동굴으로`→`동굴로`(표 전체 ㄹ 받침 조사 오류는 이 1건), `范围增伤`(`범위 피해 증가` 6음절이 이름표에서 두 줄) → `범위 증폭`(4음절, 이 키는 무공 호버 `Range/AddDamage/Text` 한 곳에서만 쓰임) |
| 문서 숫자·근거 | 신규 행 분류·`密洞` 행 수·`已使用` 표시 방식이 실제와 달랐다 | 신규 113행 = 표시 103·불확실 7·덮임 3(TSV↔`docs/scene-text-audit.tsv` 자동 대조로 확인), `密洞` 교정은 48행 중 `密洞` 포함 11행(단독 10 + `密道` 혼합 1), `已使用` 행 근거를 이미지 표시로 고침 |
| 레이아웃 검사 | 이전 검사가 `set_position` 같은 접근자를 못 봐 '레이아웃 무영향' 결론의 근거가 약했다 | `tools/DisplayAudit/Program.cs`가 멤버 이름의 `get_`/`set_` 접두를 떼고 비교 + `GetComponent<RectTransform>` 감지. **4차 정정**: `RectTransform` 캐스트 검사는 도달 불가(죽은 코드)였다 — Cecil의 `TypeReference`가 `MemberReference`의 하위 형식이라 멤버 갈래가 먼저 잡고 이름 비교에서 탈락했다(`Program.cs:1070-1078`). 타입 검사를 먼저 하도록 순서를 고쳐 캐스트가 적발되고, 도장 이동이 쓰는 멤버만 문서화된 목록으로 허용한다 |

### `LangSelect` 동작 (게임 어셈블리 `Assembly-CSharp`, 5090 읽기 전용)

- 필드: `language`, `TextCHN/TextENG/TextJPN`(t01 행 id), `spriteCHN/spriteCHT/spriteENG/spriteJPN`, 캐시 `text`(UGUI Text)/`tMP_Text`.
- `Start`→`InitLang`; `Update`는 `configdata.language`가 바뀔 때만 `InitLang`을 다시 부른다.
- `InitLang`: 자기 개체의 UGUI Text/TMP 텍스트를 `t01.Find_id(TextCHN).str_Trans`로, `Image.sprite`를 `language`에 따라 `English`/`ChineseTraditional`/`Japanese`/`default(=spriteCHN)`로 지정한다. **자식 GameObject를 켜고 끄는 코드는 없다.**
- 그래서 다른 언어에서 자식 글자를 켜는 구조가 아니며(최소 후크 선택), 자식 TMP는 프리팹에서 꺼진 상태로 남는다.

### 같은 방식(`LangSelect` 이미지)으로 중국어 그림이 나오는 곳

- 추출된 5,138개 텍스트 개체 중 `Used` 개체 아래 자식은 34개: TMP `已使用`(35pt) 31개, UGUI `队友` 2개, `Value`(인물명 `上官楠`) 1개. 화면은 특성 구도(`TraitNineGrid/Trait|N`, `StatusSub3`), 특성 패키지(`TraitPackageCanvas`·`TraitDetails`), 상점 아이콘(`Icon/Icon/Price/Buy/...`), 특성 아이콘 템플릿(`TraitIcon`). 3차 후크는 `-cn` 그림 + 자식 `Text` 조합을 같은 규칙으로 처리했고, **4차 후크는 그림 이름 `ues-cn` + 자식 텍스트 `已使用`/`사용됨`으로 한정**해 `队友` 2개와 `Value` 1개를 명시적으로 배제한다.

## 4차 수정 (도장 위치·대상 한정 + 문서·검사 정합)

| 항목 | 원인 | 결과 |
| --- | --- | --- |
| `사용됨` 도장이 큰 특성 글자와 겹침 | 도장 그림 개체(`Used`, 120×40, 카드 아래 가운데)와 자식 TMP(200×50, 가운데 피벗)가 카드 아래 가운데를 덮는다. 3차는 그림만 끄고 자식을 켜서 35pt `사용됨`이 큰 글자 위에 얹혀 둘 다 읽기 어려웠다 | `StampNodes.Place`가 도장 개체 앵커를 카드 오른쪽 위 빈 띠(0.4~1 × 0.84~1, 80×80 카드 48×12.8 / 120×120 카드 72×19.2)로 옮기고 자식 `Text`는 띠를 채운다(`anchorMin/Max` 0~1, `sizeDelta` 0). 좌표는 카드 비율(앵커)이라 해상도·캔버스 배율과 무관. 글자 크기는 카드 높이×0.16×0.8(80 카드 10.2pt, 120 카드 15.4pt)이고 `enableWordWrapping=false`·`enableAutoSizing=false`로 한 줄 고정. 색·외곽선·정렬은 프리팹 값 그대로 |
| 대상이 `-cn` 그림 전체 | 3차 규칙은 `-cn` 접미 + 자식 이름 `Text`만 봤다. 같은 프리팹 `Used` 아래 `队友` UGUI Text 2개도 함께 켜질 수 있었다(리뷰 지적) | 그림은 정확히 `ues-cn`(대소문자 무시, 접미 일치 아님), 자식 텍스트는 `已使用`/`사용됨`만 대상. `队友`·`上官楠`·빈 값은 빠진다. `ShouldSwitch` 5-인자 회귀 시험 14케이스 |
| 문서·도구 불일치 | `HANDOFF.md:4`가 "값 교정 7행"이라 했지만 실제는 6행(`31018` 재전투·`锻造值` 2행·`恢复构买`·`동굴으로`·`范围增伤`). `HANDOFF.md:52`가 "`RectTransform` 캐스트 감지"를 적었지만 그 검사는 도달 불가였다 | 행 수 6으로 고침. `tools/DisplayAudit/Program.cs`의 `LayoutMemberName`이 `TypeReference`를 `MemberReference`보다 먼저 검사하도록 고쳐 캐스트가 적발된다(소스 기준 `as RectTransform` 3건: `src/WorldOfKungfuKoreanPatch.cs:837-839` — DLL에서 다시 센 값이 아니다). 레이아웃 검사는 도장 소유 형식(`Patch_LangSelect_Start`/`StampNodes`)만 허용 목록 8항목(`anchorMin/anchorMax/anchoredPosition/sizeDelta/pivot`·`rect`·`RectTransform (cast)`·`GetComponent<RectTransform>`, `Program.cs:1083-1089`)에 든 참조만 허용하고 그 밖은 0건이어야 하며, 도장 이동 참조가 0건이면 실패한다(`Program.cs:1147-1161`) |
| 호출 경로 표 거짓 실패 | 도구는 `AppendLine`으로 CRLF를 쓰고 표는 LF로 저장된다. Windows 체크아웃(CRLF)·tar 전달본(LF)에 따라 내용이 같아도 실패했다 | `Program.cs`가 비교 전 개행을 정규화한다. LF 표·CRLF 표 모두 58 pass/0 fail로 통과함을 확인 |

### 도장 띠 좌표 근거 (`data.unity3d` 1.9GB, 5090 읽기 전용 UnityPy 전수 순회)

- 카드는 `Used`의 부모다. 두 형 모두 같은 자식 앵커를 쓴다: 80×80 `TraitIcon`, 120×120 `Trait|N`(27개 인스턴스 확인).
- `Used`: 앵커 (0.5,0)-(0.5,0), sizeDelta 120×40, pivot (0.5,0) → 카드 x -20..100, y 3.4..43.4(80 카드) / x 0..120, y 1.1..41.1(120 카드).
- 자식 `Text`: 앵커 (0.5,0.5)-(0.5,0.5), sizeDelta 200×50, pivot (0.5,0.5) → 카드 중앙을 덮는다.
- 숫자 칸 `Index`: x 0..0.3876, y 0.6066..1(80 카드 31×31, 120 카드 46.5×47.2).
- 큰 특성 글자 `Text`: x 0.1694..1, y 0..0.831.
- 그래서 빈 띠는 x 0.388..1, y 0.831..1. 4차는 벽과의 간격을 두어 **0.4~1 / 0.84~1**을 쓴다(숫자 칸·글자와 각각 1~2 단위 간격). 배율이 다른 카드도 앵커 비율이 같아 같은 띠가 유지된다.
- 그림을 새로 그려야 하는 사례는 이번 관찰 범위에서 없었다(관찰된 언어별 그림은 `ues-cn` 하나). 프리팹 전체의 다른 언어별 그림 후보 전수 발굴은 그대로 **NOT_RUN**이다.


## 공개 전 점검 정리 (2026-12-24)

| 항목 | 이전 | 결과 |
| --- | --- | --- |
| `src/WorldOfKungfuKoreanPatch.csproj` | Release 빌드가 `obj\Release\net472` 아래 PDB 경로를 PE 디버그 디렉터리(CodeView)에 남겼다 | Release 조건에 `<DebugType>none</DebugType>`·`<DebugSymbols>false</DebugSymbols>`를 추가했다. 플러그인 소스는 바꾸지 않았다 |
| DLL 재빌드 | 실기 DLL `63a51205…`(44,544바이트) | Windows 시험 PC에서 같은 Release 빌드 재실행: **경고 0 / 오류 0**, 새 DLL `8356161d…`(44,032바이트). PE 디버그 디렉터리는 `Reproducible` 1개만 남아 로컬 경로가 없다 |
| DLL 동작 동일성 | — | `ilcompare`(Mono.Cecil 0.11.5) 비교: 형식 54·메서드 126·필드 77·리소스 0·`ldstr` 237·IL 명령 5,046·매니페스트 288항목 **차이 0**. `BepInPlugin` 버전 `1.0.2`도 양쪽 동일(어셈블리 메타데이터 `AssemblyVersion`는 기존부터 두 빌드 모두 `0.0.0.0`). MVID(`67b218be…`→`ec7dff4b…`)와 디버그 디렉터리만 다르다. 도구와 원문 요약은 비공개 `.local/rc-evidence/v102-leak-fix/`에 보관 |
| 정적·런타임 검사 | 이전 58/0·75/0 | 새 DLL로 Windows 시험 PC에서 재실행: `DisplayAudit verify --trace --plugin` **58 pass / 0 fail**(`--legacy` 음성 대조 39/28 유지), `RuntimeChecks --glyphs` **75 pass / 0 fail** |
| 배포 ZIP | 이전 `d16bbeb9…`(6,579,001바이트) | DLL 항목만 교체해 31파일 구조와 나머지 30개 로컬 엔트리 원시·압축 바이트 유지, 새 ZIP `941a5472…`(6,578,835바이트). 이전 ZIP은 `.local/superseded/WorldOfKungfuKoreanPatch_v1.0.2-d16bbeb9.zip`에 보존 |
| 개인 문자열 검사 | — | 새 ZIP 31파일을 모두 풀어 내용과 파일명에서 계정명 2종·홈 경로·윈도우 사용자 디렉터리 경로·작업 런 ID를 ASCII와 UTF-16LE/BE로 검색 **0건**. 새 DLL 원시 바이트 검색도 0건 |
| 문서 정리 | `HANDOFF.md`에 개인 경로와 내부 호스트 이름 | `%USERPROFILE%`·`Windows 시험 PC`·`개발 호스트`로 교체. `origin/main` 대비 추가 줄 전체를 같은 문자열로 검색해 0건 확인 |

## 시험 결과 (실행 완료, 5090 Windows)

실행 환경: Windows 시험 PC(`%USERPROFILE%\.dotnet\dotnet.exe`, SDK 8.0.428), 게임 DLL `C:\Program Files (x86)\Steam\steamapps\common\TWOKF\TheWorldOfKongfu_Data\Managed\Assembly-CSharp.dll`, 작업 트리 사본 `%USERPROFILE%\tmp\wok`. 별도 개발 호스트(Linux arm64)에서는 파일 편집·git·전달만 했고 빌드·시험을 돌리지 않았다.

- Release 빌드(`net472`): **경고 0 / 오류 0**. DLL SHA-256 `8356161d142148c4f2e0235d1e36432bbac54d268796f0c219bec706a6f0d37d`(44,032바이트, 공개 전 경로 제거 재빌드; 이전 실기 DLL `63a51205…`와 IL 차이 0은 위 「공개 전 점검 정리」).
- `DisplayAudit verify --trace --plugin`: **58 pass / 0 fail** — 조각 22개 치환, 합성문 14, TSV 형식·토큰·태그(31,105행·키 중복 0·빈 값 0·한자 0·`<color>` 2,167/2,166은 문서화한 조각 4행), 표시 표면, 분류표(228 = 번역됨17 + 화면에안나옴211 + 미확인0 + 남음0), 호출 경로 4개 대상 17곳 전부 표시 전용, `docs/display-call-trace.tsv` 일치(개행 정규화 후), 채팅 UI 필드 8개 저장 범위, 닉네임 게이트 1건, `Range/*/Num` 4셀 출처, 특성 글리프 출처, 장면 문구 532행(표시 445/자리표시 77/불확실 10), `已使用` 행이 이미지 표시와 띠 이동을 문서화, 글리프 표 332자.
- 레이아웃 검사(새 분류): 허용 목록은 8개 항목(`anchorMin`·`anchorMax`·`anchoredPosition`·`sizeDelta`·`pivot`·`rect`·`RectTransform (cast)`·`GetComponent<RectTransform>`)이고, 이 플러그인이 실제로 쓰는 **문서화된 7개 멤버**(`set_anchorMin`·`set_anchorMax`·`set_anchoredPosition`·`set_sizeDelta`·`set_pivot`·`get_rect`·`RectTransform` 캐스트)만 소유 형식 `Patch_LangSelect_Start`/`StampNodes`에서 허용, **그 밖 레이아웃 참조 0건**(`GetComponent<RectTransform>`은 허용 목록에 있으나 플러그인 소스에는 쓰이지 않는다). 음성 대조(같은 검사에 게임 어셈블리를 넣음): **812건 적발**(`get_position`/`set_position` 등) — 순서 수정 후에도 812인 이유는 게임 어셈블리에 `RectTransform` 캐스트 피연산자가 **0건**이고 `GetComponent<RectTransform>` 88건은 이미 GenericInstanceMethod 갈래가 보기 때문이다. 수정이 실제로 캐스트를 보는지는 플러그인의 `isinst RectTransform`이 새로 적발되는 것으로 확인했다(건수는 소스 기준 `as RectTransform` 3건: `src/WorldOfKungfuKoreanPatch.cs:837-839` — 이번에 DLL에서 다시 센 것은 아니다).
- `DisplayAudit verify --legacy --plugin`(음성 대조): **39 pass / 28 fail** — 조각 표를 끄면 실패해야 하며 실제로 실패.
- `RuntimeChecks --glyphs`: **75 pass / 0 fail**. 그룹: ① 없는 형식 훅·속성 생성 불가 훅이 경고 1회 후 건너뛰고 뒤 훅 등록 ② 필드 소실 시 예외 격리 ③ 필수 필드 부재 시 본문 0회 + 경고 1회 + 그 훅만 비활성 ④ 닉네임 게이트(3) ⑤ 한 글자 셀 10케이스(`Num/AddDamage/Range`만 `是/否/예/아니`→`유/무`) ⑥ 후보 게이트 9케이스 ⑦ **도장 대상 14케이스**(`ues-cn`+`已使用`/`사용됨`만 참, `UES-CN` 대소문자 무시, `ues`/`ues-cht`/null/`Value`/빈 값/이미 켜짐/`队友`/`上官楠` 거부) + 그림 이름 4케이스 + **위치·크기 4개 통과 단위**(카드 띠 1 + 80/120 카드 2 + 카드 크기 0 대체 1, `tools/RuntimeChecks/RuntimeChecks.cs:595-624`: 띠가 숫자 칸 0.3876·글자 0.831을 넘지 않음, 띠 48×12.8 / 72×19.2 안에 세 음절이 한 줄로 들어감(10.24pt/15.36pt), 카드 크기 0 → 10pt 대체값) + `LangSelect.Start` 후크 존재/인자 1 ⑧ 글리프 표 332자.
- 고치기 전 소스(`8062186`)로 만든 같은 DLL에 같은 시험: **51 pass / 1 fail** — `StampNodes.ShouldSwitch/IsUsedStampSprite/IsStampText/StampFontSize`가 없다(신규 시험이 실제로 잡는다는 음성 증거).
- `translations.tsv`: 31,105행, 2열 형식 위반 0, 키 중복 0, 한자 0, `[teammates]` 25행 유지. SHA-256 `cc61d71e14474805dd79e814de6b30abebec04577f4e2f8718ae9167283055d4`.
- `docs/scene-text-audit.tsv` 533줄(헤더 1 + 532행) SHA-256 `377f91139ad8287d2fa0d0b5b816808512d129e6b59031a443f245ff1dcf510a`, `docs/trait-glyph-map.tsv` 332자 SHA-256 `d61a40a178bd50c8fc7bcf588f2de336abd4fc9f5b88264be8c11d505ec9301f`.
- 3차 기록(교체됨): DLL `4aba8143…`, verify 57/0, RuntimeChecks 64/0.

## 배포 ZIP

- `WorldOfKungfuKoreanPatch_v1.0.2.zip` **6,578,835바이트 / 31파일**, SHA-256 `941a547239c21f9d7a81a5a2f630511a48d33b673e649f3a94ffa409edbd0315`(공개 전 경로 제거 재포장본, `.local/release-v1.0.2/`·저장소 루트).
- 공개 전 반영분: DLL `8356161…`(44,032바이트), `README.md` `71beb43a283da3a6ab553dc064feb0454ab89df1da35637f1ea1eec1687a70db`(불변, ZIP 안 README 동일), `translations.tsv` 31,105행 `cc61d71e…`(불변).
- 구성은 v1.0.1·3차 ZIP과 동일(파일 목록 31개 완전 일치, `Compare-Object`로 대조): `BepInEx/core`(BepInEx 5.4.23.2) 18개, `BepInEx/plugins/WorldOfKungfuKoreanPatch`(DLL·`data/translations.tsv`·`fonts` 3파일), `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version`, `changelog.txt`, `LICENSE-BepInEx.txt`, `README.md`, `install.cmd`, `uninstall.cmd`.
- 검증(5090, 실기한 `fc8fc35e…` ZIP): 새 빈 폴더에 풀어 **31파일 목록 동일·파일별 SHA-256 불일치 0**, 풀린 DLL을 빌드 산출물과·TSV를 저장소 파일과 대조, `install.cmd`(LF 59/CRLF 59)·`uninstall.cmd`(LF 36/CRLF 36) 모두 CRLF 유지.
- 문서 정정 ZIP 검증(개발 호스트, 2026-12-24): 이전 `fc8fc35e…` ZIP과 **파일 목록 31개 동일, README 외 30개 SHA-256 동일**(30개 로컬 엔트리 압축 바이트도 동일), `unzip -t` 통과, ZIP 안 `README.md`가 저장소 `README.md`와 SHA-256 `71beb43a…` 일치. DLL·TSV는 실기한 ZIP과 같고 README만 바뀌었으며 새 ZIP으로 게임 재실행은 하지 않았다(NOT_RUN).
- 공개 전 ZIP 검증(개발 호스트, 2026-12-24): 이전 `d16bbeb9…` ZIP과 **파일 목록 31개 동일, DLL 외 30개 SHA-256 동일**(30개 로컬 엔트리 원시·압축 바이트 동일, DLL 항목만 교체), `unzip -t` 통과, ZIP 안 DLL이 빌드 산출물과 SHA-256 `8356161d…` 일치, `README.md`·`translations.tsv`는 저장소 파일과 각각 `71beb43a…`·`cc61d71e…` 일치. 풀린 31파일 내용·파일명에서 지정 문자열 5종(계정명 2·홈 경로·윈도우 사용자 디렉터리 경로·작업 런 ID)을 ASCII·UTF-16LE/BE로 검색 0건.
- `SHA256SUMS.txt`: 저장소 루트(ZIP·DLL·TSV·docs 2개)와 `.local/release-v1.0.2/SHA256SUMS.txt`(v1.0.1 릴리스와 같은 ZIP·DLL·TSV 3줄 형식) 갱신.
- 이전 ZIP은 지우지 않고 보존: 공개 전 재포장 이전 `d16bbeb9…` → `.local/superseded/WorldOfKungfuKoreanPatch_v1.0.2-d16bbeb9.zip`(SHA-256 확인), 4차 `fc8fc35e…` → `.local/superseded/WorldOfKungfuKoreanPatch_v1.0.2-fc8fc35e.zip`(SHA-256 확인), 3차 `c005da1d…` → `.local/superseded/WorldOfKungfuKoreanPatch_v1.0.2-c005da1d.zip`(SHA-256 확인), 2차 실기 불합격 `68917b68…` → `.local/superseded/WorldOfKungfuKoreanPatch_v1.0.2-68917b68.zip`.
- `fix/display-leaks`에 커밋하고 `origin/main`(`ac2561e`) 위 단일 커밋 `release/v1.0.2`를 만들었다(두 트리 동일, `git diff` 확인). 푸시·태그·릴리스 없음.

## NOT_RUN

- 새 DLL(`8356161d…`)로 게임을 다시 실행하지 않았다(할 일에서 제외). 동작 동일성은 이전 실기 DLL(`63a51205…`)과의 IL·문자열·리소스 비교 차이 0, `DisplayAudit` 58/0, `RuntimeChecks` 75/0으로 확인했다.
- 5090 Windows 실기 잔여: 80×80 작은 특성 카드는 1280×720 창에서 화면 약 53px·글자 약 6~7px로 줄어 「사용됨」이 뭉쳐 보인다(1920×1080은 계산상 통과한 120×120 목록 카드와 같은 80px이지만 실기 NOT_RUN). 동료 화면 표시, 실제 사용자 입력·장착·저장 왕복, 게임 중 언어 전환도 NOT_RUN.
- 라이브 Harmony 패치 적용 검사: 배포와 같은 HarmonyX 2.9.0.0 + MonoMod 22.01.29.01 조합의 `AccessTools` 초기화가 **5090 Windows .NET 8 프로세스에서도** `NullReferenceException`으로 실패한다(v1.0.1 DLL도 동일 → 이번 변경 문제 아님). `RuntimeChecks`는 그 그룹을 `NOT_RUN`으로만 보고하며 pass로 집계하지 않는다.
- `已使用` 자식 TMP의 프리팹 색·외곽선·정렬 값: `data.unity3d`(1.9GB)를 5090에서 읽기 전용으로 순회해 `Used`·`Text`의 RectTransform(앵커·sizeDelta 200×50·pivot)와 두 카드형을 확인했지만, TMP 컴포넌트 색·외곽선·정렬은 읽지 않았다. 4차 코드는 글자 크기·Rect·앵커·줄바꿈(`enableWordWrapping=false`·`enableAutoSizing=false`, `src/WorldOfKungfuKoreanPatch.cs:783-785`)·UGUI `resizeTextForBestFit=false`(`src/WorldOfKungfuKoreanPatch.cs:791`)를 덮어쓰고 색·외곽선·정렬은 프리팹 값을 건드리지 않는다.
- 프리팹 전체의 다른 언어별 그림(`Image`+`LangSelect`) 후보 전수 목록: 이번 순회는 `Used` 개체 34개와 그 카드 부모만 확인했다. 관찰된 언어별 그림은 `ues-cn` 하나다.
- 전체 플레이, 실패 주입(디스크 가득참 등).

## 5090 설치·확인 순서

1. `WorldOfKungfuKoreanPatch_v1.0.2.zip`을 새 빈 폴더에 푼다 → `install.cmd` 실행(또는 `TheWorldOfKongfu.exe` 폴더에 복사).
2. `BepInEx/LogOutput.log`에서 `v1.0.2 ready`, `Strings=31105`, `[display] … nickname translated at insertion` 확인, `[hook] … disabled` 경고가 **없는지** 확인.
3. 타이틀 → 언어 선택 화면(한국어 레이아웃 활성) → 새 게임/기존 세이브 로드.
4. 맵 탐색 결과 문구(`m_Explore_Text`), 없는 속성·물품·무공 안내, 호감도 상승/하락 합성문.
5. 상점·모닥불·훠궈 상호작용(`Menu2Controller.Open` 계열).
6. 스킬 호버 툴팁, 특성 두루마리 설명(`Note_Trans`).
7. 문파 화면·특성 아이콘 숫자와 수동/기록 화면 숫자(한자 → 아라비아).
8. 채팅: `[teammates]` 13행 인물 치환, 무덤 대화·CSV 채팅·동적 닉네임(세이브 저장값은 원문 유지).
9. v1.0.2에서 고친 `密道` 문장(예: 불상 밀실·수각·장경각 입구)이 `비밀 통로`로 보이는지.
10. 세이브 저장 → 재시작 → 로드 정상, 원본 게임 파일 SHA-256 전후 일치.
11. 3차 확인(불합격 2건): 무공 호버 `범위 피해 증가` 이름표가 **한 줄**(`범위 증폭`)이고 값 칸이 `유`/`무` 한 글자로 잘리지 않음(5090 `Dno.png`/`Dyes.png` 재현 절차 그대로: `SetHoverWugongItem` 채각지 rate 0, 연산연성검법 -0.2), 같은 줄 `거리 선택`/`공격 거리`/`간격` 숫자 정상.
12. 특성 두루마리 `사용됨` 도장(4차): 카드 **오른쪽 위 빈 띠**(숫자 칸 오른쪽·큰 특성 글자 위)에 한 줄로 작게 보이고, 숫자 칸과 큰 글자를 가리지 않는지. 색·외곽선은 프리팹 원본대로. 특성 아이콘 글자 크기·배지·겹침은 원본 배치대로여야 한다(고치지 않음). 로그에 `[display] used-stamp: image (ues-cn) hidden, text child shown in the card's top-right strip` 1회.
13. 3차 번역 6행: 재전투 안내 문장(`전투 중에 출전 동료를 교체하려면…`), `단조 수치`(2곳), `구매 복원`, 비밀 동굴 문장(`동굴로`), `범위 증폭`.
14. 상점 아래쪽 안내창 가림은 원본 게임에서도 같다(한패 고유 문제 아님) — 이번에도 고치지 않는다.
15. 세이브 저장 → 재시작 → 로드 정상, 원본 게임 파일 SHA-256 전후 일치(위 10번과 함께).

## 이전 기록 (v1.0.1, 보존)

- v1.0.1 ZIP `WorldOfKungfuKoreanPatch_v1.0.1.zip` SHA-256 `ac1f06fce682fd51dbfa7b543fb80a9e0ad35584634e0c7d838dceabfd9caf22`(6,560,444바이트, 31파일), 패키지 DLL `7ba6a4be…`(1.0.1), TSV `56f3e8e4…`(30,992행).
- 2026-12-20 RTX 5090 실측: install/uninstall exit 0, `Strings=30992, SansTmp=OK, LegacyFont=OK`, BepInEx 오류·예외 0, 게임·세이브 전체 상대경로·파일별 SHA-256 전후 일치. v1.0.0 ZIP `ccef6f6d…`(30,985행).
- v1.0.1 시점의 잔여 항목이었던 `[teammates]` 13행 치환은 v1.0.2에서 복원했다.
