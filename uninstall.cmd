@echo off
chcp 65001 >nul
setlocal
set "DEFAULT_DIR=C:\Program Files (x86)\Steam\steamapps\common\TWOKF"
if exist "%DEFAULT_DIR%\TheWorldOfKongfu.exe" (
    set "GAME_DIR=%DEFAULT_DIR%"
) else (
    set /p "GAME_DIR=TheWorldOfKongfu.exe가 있는 폴더 경로를 입력하세요: "
)
if exist "%GAME_DIR%\BepInEx\plugins\WorldOfKungfuKoreanPatch" (
    rmdir /s /q "%GAME_DIR%\BepInEx\plugins\WorldOfKungfuKoreanPatch"
    echo [완료] WorldOfKungfuKoreanPatch 플러그인 폴더를 제거했습니다.
) else (
    echo [안내] 설치된 WorldOfKungfuKoreanPatch 폴더를 찾지 못했습니다.
)
if exist "%GAME_DIR%\BepInEx\config\com.hyupwiki.twokf.koreanpatch.cfg" (
    del /q "%GAME_DIR%\BepInEx\config\com.hyupwiki.twokf.koreanpatch.cfg"
)
echo [완료] 제거가 완료되었습니다. 세이브 파일과 원본 게임 파일은 그대로 보존됩니다.
pause
