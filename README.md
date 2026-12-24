# 대강호: 창룡과 백조 (大江湖之苍龙与白鸟 / The World of Kungfu) 한국어 패치 v1.0.2

Steam 정식판 **《대강호: 창룡과 백조 (AppID 1407450, v1.0.6 / Build 17602089)》**용 무수정 BepInEx 5 한국어 패치입니다.
원본 게임 실행·리소스 파일을 일절 덮어쓰지 않고 메모리 후킹 방식으로 동작합니다.

## 배포본

| 구분 | 번역 행 수 | 상태 |
| --- | --- | --- |
| `v1.0.2` ZIP (`WorldOfKungfuKoreanPatch_v1.0.2.zip`) | `31,105`행 | **최신 배포본.** 화면 문구 조각·한자 숫자·채팅 표시 수정 + `密道` 오역 48행(`密洞` 11행 포함) 교정 + 훅 내성 + 장면 내장 문구 **신규 113행**(표시 103·불확실 7·덮임 3) 번역(모닥불 `굽기` 등)·무공 단자 셀 `유/무`·특성 글리프 음독표·TMP 표시 후크·`已使用` 도장 이미지 전환과 카드 오른쪽 위 띠 이동·번역 6행 교정. 5090 실기(1280×720 창)에서 특성 목록 카드(120×120)의 「사용됨」 겹침 해소·해제/재선택 전환·무공 「범위 증폭」 유/무·메뉴→불러오기→필드 정상·BepInEx 경고·오류·예외 0 확인. |
| `v1.0.1` ZIP (`WorldOfKungfuKoreanPatch_v1.0.1.zip`) | `30,992`행 | 직전 배포본. `translations.tsv` 7행 추가 + `install.cmd` 필수 페이로드 사전 검증 + 플러그인 버전 `1.0.1` 정렬 |
| 기배포 `v1.0.0` ZIP (`WorldOfKungfuKoreanPatch_v1.0.0.zip`) | `30,985`행 | 기배포 이력 (`RELEASE_NOTES_v1.0.0.md` 기준) |

알려진 한계: 1280×720 창에서 작은 특성 카드(80×80)의 「사용됨」 글자가 약 7px로 작게 보입니다. 1920×1080 실기, 동료 화면, 실제 장착·저장 왕복, 게임 중 언어 전환은 아직 확인하지 않았습니다.

## 수록 내역
- **게임 텍스트 전수 번역 (v1.0.2 31,105행 / v1.0.1 30,992행 / 기배포 v1.0.0 ZIP 30,985행)**: 2단계 전문 무협 번역·퇴고 파이프라인 + 고유명사(무공·인물·별호·문파·장비·특성·지명·업적) 표준 한자 음독 전수 검수. 자동 검사 결과: 번역 TSV 한자 0건, 가나 0건(원문과 동일한 카오모지 `ﾉ` 1건은 오류 아님), 자리표시자·태그 오류 0건.
- **화면에 도달하는 중국어 상수**: `docs/display-literal-audit.tsv` 분류표 228건 기준 '남음' 0건 · '미확인' 0건 (211건은 화면 미도달 근거를 행마다 기록). 게임 로고·`Press any button` 등 원화·원문 UI, 치트 전용 출력은 범위 밖.
- **장면·프리팹에 미리 박힌 문구**: `data.unity3d`를 5090에서 읽기 전용으로 열어 `UI.Text`/`TMP_Text` 5,138개를 뽑아 중국어 532종을 조사하고 `docs/scene-text-audit.tsv`에 남겼다. 실제 표시 445종(기존 342 + 신규 103), 자리표시 77종(번역 안 함), 불확실 10종(기존 3 + 신규 7, 번역함). 신규 TSV 행은 113행 = 표시 103 + 불확실 7 + 덮임 3(덮임 3행은 화면 값이 실행 중 덮이지만 원문 문구 대조용으로 함께 수록). 모닥불 `烧烤` → `굽기` 포함.
- **특성 글리프 음독표**: `docs/trait-glyph-map.tsv` — 특성 구도 표의 이름 첫 글자 332종 전부에 한글 음절 1자(325종은 번역된 특성명 음독, 7종은 표준 음독).
- **무수정 BepInEx 5.4.23.2 플러그인 (`WorldOfKungfuKoreanPatch.dll`, 버전 `1.0.2`)**: `SelectLangObject.Start` 및 UGUI/TMP 동적 폰트 폴백 후킹(Release 빌드 경고·오류 0건)
- **한국어 폰트 (SIL OFL 1.1)**: `NotoSansKR-Medium.ttf` + `SongMyung-Regular.ttf`

## v1.0.2 변경 내역
- **코드가 이어 붙이는 문구**: `MapController.Explore` 7곳, `Menu2Controller.Open` 6곳, `SkillHoverShowInfo.SkillUI` 8곳, `SharedData.FormatDynamicText` 대체 문구 1곳의 문자열 상수를 한국어로 교체(비교·사전 키·저장 값으로 쓰이는 상수는 그대로). 근거는 `docs/display-literal-audit.tsv`.
- **특성 두루마리 설명**: `TraitPackageController` 2곳이 `Note` 대신 `Note_Trans`를 표시.
- **한자 숫자**: `CommonFunc.ConvertToChineseNumber`·`SharedData.Translate2Hanzi`가 아라비아 숫자를 반환(호출 경로는 모두 표시 전용).
- **채팅 기록**: 저장 값은 원문 그대로 두고 표시 시점에 번역한다(`MapController.Chat`/`AddChatList` Prefix, 닉네임 삽입 시점).
- **게임 토큰**: `translations.tsv`의 `[teammates]` 13행을 `[동료]`/`[아군]` 대신 원문 토큰으로 복원.
- **오역 교정**: `密道`(비밀 통로)를 물질의 밀도로 옮긴 48행을 `비밀 통로`로 바로잡았습니다(`密洞` 포함 행 11행도 `비밀 동굴`). `密度`(밀도) 자체를 옮긴 행은 없습니다.
- **닉네임 표시 범위**: `FormatDynamicText`는 목록·사전을 여러 번 읽으므로, 번역을 `m_NicknameList`에서 읽은 항목에만 붙입니다. 그 모양을 찾지 못하면 원본 IL을 그대로 둡니다.
- **호출 경로**: `FormatDynamicText`·`ConvertToChineseNumber`·`Translate2Hanzi`의 결과가 어디로 가는지 전 호출 지점을 조사해 `docs/display-call-trace.tsv`에 남겼습니다(17곳 모두 표시 전용, 저장·비교 경로 없음).
- **장면 내장 TMP 문구**: `TextMeshProUGUI`는 전용 `OnEnable` 후크에서 번역한다(기존에는 setter 후크만 있어 프리팹에 박힌 TMP 문구가 남았다).
- **`已使用` 도장**: 실제로 보이는 것은 글자가 아니라 그림이었다. `Used` 개체는 `Image` + `LangSelect`(스프라이트 `ues-cn`)이고, 한국어 대체 그림이 없어 `LangSelect.InitLang`의 `default` 갈래가 중국어 그림을 계속 골랐다. 같이 들어 있는 자식 `TextMeshProUGUI`(`사용됨`)는 게임이 어떤 언어에서도 켜지 않아(`LangSelect`는 자식 활성 상태를 바꾸지 않는다) 계속 꺼져 있었다. `LangSelect.Start` 후크가 표시 시점에 그림(`ues-cn`)만 끄고, 그 `Text` 자식을 켜되 **카드 오른쪽 위 빈 띠로 옮긴다**. 띠 좌표는 카드 앵커 비율(0.4~1 × 0.84~1)이라 해상도·캔버스 배율과 무관하고, 프리팹의 숫자 칸(`Index` x 0..0.3876)과 큰 특성 글자(`Text` y 0..0.831)를 비켜 간다. 글자 크기는 카드 높이에서 계산해(80×80 카드 10.2pt, 120×120 카드 15.4pt) 한 줄로 고정하고, 색·외곽선은 프리팹이 정한 값 그대로 둔다. 대상은 `ues-cn` 그림 + `已使用`/`사용됨` 글자를 가진 자식 한 쌍뿐이라, 같은 프리팹의 `队友` 2개와 인물명 배지는 켜지 않는다.
- **한 글자 셀**: 무공 호버 `Range/AddDamage/Num`은 폭이 한 글자다. 이 칸에 닿는 값은 원문 `是/否`가 아니라 게임이 `CommonFunc.I18nGetLocalizedValue`로 이미 옮긴 `예/아니`이고, `아니`는 `아`로 잘렸다. **이 셀에서만** 네 단어(`是`·`否`·`예`·`아니`)를 `유/무`로 바꾸고, 전역 `是`/`否` 행과 다른 칸은 그대로 둔다. 같은 줄의 `SelectDis`/`AtkDis`/`SpaceDis` 셀은 데이터 필드(`Area`/`Range`/`Space`)의 숫자라 잘리지 않는다(호출 지점 IL로 확인).
- **특성 구도 글리프**: 한 칸에 한 글자인데 일반 표를 타서 `无`→`없음`, `一`→`일`, `好`→`좋아`만 단어로 나오고 나머지는 한자로 남아 글자가 섞였습니다. 332자 전용 음독표를 두고 `TraitIconController.InitTraitIcon` 후크가 그 셀만 덮어씁니다(글자 크기 140pt 유지).
- **번역 6행 교정**: `如在战斗中替换上阵队友…`(`재전투`를 선택하라는 뜻으로 바로잡음), `锻造值`를 `단조 수치`로 통일(2행), `恢复构买`를 `구매 복원`으로(`恢复购买`은 이미 `구매 복원`), `동굴으로`→`동굴로`(ㄹ 받침 조사), 무공 호버 이름표 `范围增伤`을 한 줄에 들어가는 `범위 증폭`으로.
- **후크 비용**: `Text`/`TMP` setter 후크는 이제 후보 문자열(위 네 단어)인지 먼저 보고, 맞을 때만 부모 개체 이름을 조회한다.
- **게임 업데이트 대비**: 훅 등록에서 Harmony 속성 조회를 `try` 안으로 옮기고, 게임 포맷 필드를 직접 읽는 훅 8개의 본문을 별도 메서드로 분리해 예외를 훅 안에서 잡는다. 대상 형식·필드가 사라져도 그 훅만 경고 한 줄을 남기고 꺼지며, 뒤의 훅과 나머지 번역은 그대로 동작한다. 필수 필드(`gang_tableI18n.rowDict`, `SelectLangObject.text`)가 없을 때도 조용히 끝나지 않고 같은 경고 경로를 탄다. 게임 버전·해시를 코드에 고정하지 않는다.

## 설치 방법
1. 기존에 타 비공식 번역 플러그인(`TWOKF_Sirius_Mod.dll` 등)을 설치한 적이 있다면 충돌 방지를 위해 먼저 제거하거나 백업 폴더로 옮겨 주세요.
2. `WorldOfKungfuKoreanPatch_v1.0.2.zip`(31,105행) 압축을 풉니다. 직전 배포본 `v1.0.1`(30,992행)과 기배포 `v1.0.0`(30,985행 기준)의 변경 내역은 `RELEASE_NOTES_v1.0.2.md`·`RELEASE_NOTES_v1.0.0.md`에 기록되어 있습니다.
3. `install.cmd`를 실행하거나, 압축 안의 파일들을 `TheWorldOfKongfu.exe`가 있는 폴더(`Steam\steamapps\common\TWOKF\`)에 그대로 복사합니다.
4. Steam에서 게임을 실행합니다.

## 제거 방법
- `uninstall.cmd`를 실행하면 `BepInEx\plugins\WorldOfKungfuKoreanPatch`와 설정 파일이 즉시 제거됩니다. (세이브 파일 및 원본 게임 파일 무손상)

## 저작권 및 라이선스
- 본 배포물에는 원작 게임의 바이너리·에셋 파일이나 제3자 패치 파일이 일절 포함되지 않습니다.
- 동봉된 BepInEx 5는 LGPL-2.1(`LICENSE-BepInEx.txt`), 한국어 폰트(`NotoSansKR-Medium.ttf`, `SongMyung-Regular.ttf`)는 SIL Open Font License 1.1(`BepInEx/plugins/WorldOfKungfuKoreanPatch/fonts/OFL.txt`)을 따릅니다.
