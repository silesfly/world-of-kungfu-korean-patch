# 대강호: 창룡과 백조 한국어 패치 v1.0.1

- 현재 상태: `v1.0.1` Windows 검증 완료. 기배포 `v1.0.0` ZIP(`WorldOfKungfuKoreanPatch_v1.0.0.zip`, `RELEASE_NOTES_v1.0.0.md`)은 `30,985`행 기준이고, 현재 작업본 `v1.0.1`은 `30,992`행 기준이다.
- 기반 v1.0.0 ZIP의 translations.tsv 끝에 7행 추가(30986~30992). gang_e03.csv:2, gang_e06.csv:51·80, customString.txt:4·7, complexString.txt:1. 해당 네 파일의 한자 필드 원문 조회 누락 0.
- 30,992행 검증: 빈값 0, 한자 0, 가나 0(원문과 동일한 카오모지 `ﾉ` 1건은 오류 아님), 자리표시자(`{0}`, `$1`, `%s`, `【N】`, 태그) 오류 0. 19836행은 원문 `/color>`가 잘못되어 있고 번역은 올바른 `</color>`로 닫혀 있어 조회 키 보존(엄격 태그 차이 1). 특성 두루마리의 리터럴 개행은 원문과 동일. 참고(기존 v1.0.0부터 존재, 이번 수정 범위 외): 게임 토큰 `[teammates]` 13행이 `[동료]`/`[아군]`으로 번역되어 있음.
- P2-1 (`install.cmd:25–37`): 복사 실행 전에 `BepInEx\plugins\WorldOfKungfuKoreanPatch\WorldOfKungfuKoreanPatch.dll`과 `BepInEx\plugins\WorldOfKungfuKoreanPatch\data\translations.tsv` 존재를 검증하고, 하나라도 없으면 복사하지 않고 오류 메시지 출력 후 `exit /b 1`로 실패한다.
- P2-2 (`README.md:1,6–11,14,20`): `v1.0.1` 패키징 완료 기준으로 정리하고 기배포 `v1.0.0` ZIP(`30,985`행)·`RELEASE_NOTES_v1.0.0.md` 이력을 유지했다. v1.0.1 후보·미패키징 문구를 제거하고 v1.0.1 ZIP 설치 안내로 대체했다.
- P3 (`.gitattributes`): `*.cmd text eol=crlf whitespace=cr-at-eol` 추가. 기존 인덱스가 CRLF로 저장되어 있어 속성 추가 직후 `git diff`는 install.cmd·uninstall.cmd 전체를 변경으로 표시할 수 있다(커밋 시 LF로 정규화). `git diff --check` PASS.
- prior3_prep 잔여 충돌 해소 (`src/WorldOfKungfuKoreanPatch.cs:18,69`): `BepInPlugin` 버전 문자열과 기동 로그 `v1.0.0 ready`를 `1.0.1`로 정렬해 v1.0.1 ZIP·`install.cmd:51`·README 표기와 일치시켰다. 새 DLL 내부 `1.0.0` 잔존 0건, `1.0.1` 확인.
- v1.0.1 릴리스 ZIP `WorldOfKungfuKoreanPatch_v1.0.1.zip` 재패키징 완료(6,560,444바이트): v1.0.0과 동일한 31파일 구조 및 정렬 순서(재빌드 DLL + 갱신 `README.md` + 30,992행 `translations.tsv` + `install.cmd`/`uninstall.cmd` + 기존 런타임/폰트). 이전 v1.0.1 ZIP 대비 DLL·README 2개만 변경되고 나머지 29개 파일 해시 보존, `unzip -t` CRC PASS, `install.cmd` 페이로드 게이트 대상 2종(실제 ZIP 내 존재·비어 있지 않음) PASS, `git diff --check` PASS.
- 플러그인 Release 빌드 통과: 패키징 시 현재 소스로 재빌드(경고 0/오류 0, `7ba6a4be…`; `BepInPlugin` 버전·로그 `1.0.1`). install.cmd는 필수 페이로드 검증 2개 분기가 추가됐고, `install.cmd:51` 표기를 `v1.0.1`로 정렬했으며, uninstall.cmd는 경로 검증 강화·삭제 실패 검사·`:fail` 종료 분기를 추가했다.
- 기준 커밋 `e02c0f2b7560f94a32e010e15935d6f153ca9483`. `SHA256SUMS.txt`는 재패키징한 v1.0.1 ZIP·DLL·`translations.tsv` 기준으로 갱신.
- 2026-12-20 RTX 5090 Windows Steam 실측: 원본 게임 폴더를 별도 보존한 뒤 동일 경로의 SHA-256 일치 복제본에서 ZIP의 install.cmd 및 uninstall.cmd를 cmd.exe로 실행(각 exit 0). 필수 DLL·TSV 검사 통과. World of Kungfu Korean Patch 1.0.1, Strings=30992, SansTmp=OK, LegacyFont=OK. 타이틀 캡처에서 한국어 애니메이션 건너뛰기 안내 확인(로고 원화 및 Press any button은 원문).
- BepInEx 오류·예외 0건. 정상 종료·제거 후 대상 플러그인 디렉터리 부재 확인. 기존 한패·모드 포함 원본 폴더 복귀, 게임·세이브 전체 상대경로와 파일별 SHA-256 전후 일치.
- SHA-256 (게임 목록 / 세이브 목록 / 화면 / BepInEx 로그):
  - 063959f83c53d332298fadaa2938582bd8b64765ed76a92028b388acd35e3aee
  - fa85546b5e874c289423574a53c7132d539a4cd68db6d121e3e3da721a94427e
  - d220102e01451b2a7ea66a66583e79a0b5d4214548afb92444c977c49b4a5de7
  - 3fed47d4e701a6b2dce9d621ed578c5b6ab8dd2c85235b7988dfc3c49ed204e1
- NOT_RUN: Windows 실패 주입, 세이브 로드·저장 및 전체 플레이.

## SHA-256 (기반 ZIP·v1.0.1 패키지·변경 파일)

이전 기록의 DLL 해시 `237d352e…`는 실제 산출물과 불일치하여 v1.0.0 배포 해시 `2a58603a…`로 정정했다.

```
ccef6f6dc0033ed7dbf31f8a48b92b4f37d76a8c95c37f435698bb9e185ca603 WorldOfKungfuKoreanPatch_v1.0.0.zip (기배포)
ac1f06fce682fd51dbfa7b543fb80a9e0ad35584634e0c7d838dceabfd9caf22 WorldOfKungfuKoreanPatch_v1.0.1.zip (v1.0.1 재패키징)
7ba6a4be1aaa0c171c631fc4771ee5491009781cba3be509b5652337368d91bc WorldOfKungfuKoreanPatch.dll (v1.0.1 패키지 빌드)
2a58603a987e96e09fe451b914d94070f03250cd6dad6902d4de5a3d1f8299f1 WorldOfKungfuKoreanPatch.dll (v1.0.0 배포본)
c922a20474a5ffce93f2a63da77efdf6220ea0cc8986d08ee55ee0f0981f0901  translations.tsv (v1.0.0 ZIP, 30985행)
56f3e8e4d0d6ebf682f18fcc74531e8e612a13444ba2b85161250b39821265d6  translations.tsv (v1.0.1, 30992행)
bb4a94ed73d849e74492532c5bfb7e257cb8747593f40fd1eecfa9f2c83bbebc  README.md
668b7ebd6d6169b867e3bb210d5589fc5908512c964e4148c40e624f1febf032  install.cmd
f68ae9c30312535e077bd332eaa8b714b298a6e8cc1efd51dbe8b625b5b599ac  uninstall.cmd
3cdd3331e0a6c2061710c5de705eb81bb0e35f8e84b22ebff950ebe60b83f96d  .gitattributes
14b80de44e43d3c07e0586f720238053f20b6ea34743409a2a0f4a51cdbad063  src/WorldOfKungfuKoreanPatch.cs
```
