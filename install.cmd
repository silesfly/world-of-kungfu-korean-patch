@echo off
chcp 65001 >nul
setlocal
set "DEFAULT_DIR=C:\Program Files (x86)\Steam\steamapps\common\TWOKF"
if exist "%DEFAULT_DIR%\TheWorldOfKongfu.exe" (
    set "GAME_DIR=%DEFAULT_DIR%"
) else (
    echo [안내] 기본 Steam 경로에서 대강호: 창룡과 백조(TheWorldOfKongfu.exe)를 찾지 못했습니다.
    set /p "GAME_DIR=TheWorldOfKongfu.exe가 있는 폴더 경로를 입력하세요 (예: D:\SteamLibrary\steamapps\common\TWOKF): "
)
if not exist "%GAME_DIR%\TheWorldOfKongfu.exe" (
    echo [오류] "%GAME_DIR%\TheWorldOfKongfu.exe" 파일을 찾을 수 없습니다.
    pause
    exit /b 1
)
if exist "%GAME_DIR%\BepInEx\plugins\TWOKF_Sirius_Mod.dll" (
    echo [주의] 기존 타사 번역 플러그인(TWOKF_Sirius_Mod.dll)이 감지되었습니다.
    echo        충돌 방지를 위해 기존 번역 플러그인을 별도 백업 폴더로 옮긴 뒤 실행해 주세요.
)
echo [설치] BepInEx 5 런타임 및 대강호: 창룡과 백조 한국어 패치 복사 중...
if not exist "%GAME_DIR%\BepInEx\core\BepInEx.dll" (
    copy /Y "%~dp0winhttp.dll" "%GAME_DIR%\" >nul
    copy /Y "%~dp0doorstop_config.ini" "%GAME_DIR%\" >nul
    copy /Y "%~dp0.doorstop_version" "%GAME_DIR%\" >nul
    xcopy /E /I /Y "%~dp0BepInEx\core" "%GAME_DIR%\BepInEx\core" >nul
)
xcopy /E /I /Y "%~dp0BepInEx\plugins\WorldOfKungfuKoreanPatch" "%GAME_DIR%\BepInEx\plugins\WorldOfKungfuKoreanPatch" >nul
echo [완료] 대강호: 창룡과 백조 한국어 패치 v1.0.0 설치가 완료되었습니다.
echo [참고] 원본 게임 파일은 일절 수정되지 않았습니다.
pause
