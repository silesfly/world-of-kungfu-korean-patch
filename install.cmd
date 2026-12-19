@echo off
chcp 65001 >nul
setlocal EnableExtensions DisableDelayedExpansion
set "GAME_DIR="
set "DEFAULT_DIR=C:\Program Files (x86)\Steam\steamapps\common\TWOKF"
if exist "%DEFAULT_DIR%\TheWorldOfKongfu.exe" (
    set "GAME_DIR=%DEFAULT_DIR%"
) else (
    echo [안내] 기본 Steam 경로에서 대강호: 창룡과 백조^(TheWorldOfKongfu.exe^)를 찾지 못했습니다.
    set /p "GAME_DIR=TheWorldOfKongfu.exe가 있는 폴더 경로를 입력하세요 (예: D:\SteamLibrary\steamapps\common\TWOKF): "
)
if not defined GAME_DIR goto :fail
set "GAME_DIR=%GAME_DIR:"=%"
if not defined GAME_DIR goto :fail
if not exist "%GAME_DIR%\." goto :fail
if not exist "%GAME_DIR%\TheWorldOfKongfu.exe" (
    echo [오류] "%GAME_DIR%\TheWorldOfKongfu.exe" 파일을 찾을 수 없습니다.
    pause
    exit /b 1
)
if exist "%GAME_DIR%\BepInEx\plugins\TWOKF_Sirius_Mod.dll" (
    echo [주의] 기존 타사 번역 플러그인^(TWOKF_Sirius_Mod.dll^)이 감지되었습니다.
    echo        충돌 방지를 위해 기존 번역 플러그인을 별도 백업 폴더로 옮긴 뒤 실행해 주세요.
)
set "PAYLOAD_DIR=%~dp0BepInEx\plugins\WorldOfKungfuKoreanPatch"
if not exist "%PAYLOAD_DIR%\WorldOfKungfuKoreanPatch.dll" (
    echo [오류] 필수 페이로드가 없습니다: "%PAYLOAD_DIR%\WorldOfKungfuKoreanPatch.dll"
    echo        배포 ZIP 압축을 임시 폴더에 그대로 푼 뒤 install.cmd를 실행해 주세요.
    pause
    exit /b 1
)
if not exist "%PAYLOAD_DIR%\data\translations.tsv" (
    echo [오류] 필수 페이로드가 없습니다: "%PAYLOAD_DIR%\data\translations.tsv"
    echo        배포 ZIP 압축을 임시 폴더에 그대로 푼 뒤 install.cmd를 실행해 주세요.
    pause
    exit /b 1
)
echo [설치] BepInEx 5 런타임 및 대강호: 창룡과 백조 한국어 패치 복사 중...
if not exist "%GAME_DIR%\BepInEx\core\BepInEx.dll" (
    copy /Y "%~dp0winhttp.dll" "%GAME_DIR%\" >nul
    if errorlevel 1 goto :fail
    copy /Y "%~dp0doorstop_config.ini" "%GAME_DIR%\" >nul
    if errorlevel 1 goto :fail
    copy /Y "%~dp0.doorstop_version" "%GAME_DIR%\" >nul
    if errorlevel 1 goto :fail
    xcopy /E /I /Y "%~dp0BepInEx\core" "%GAME_DIR%\BepInEx\core" >nul
    if errorlevel 1 goto :fail
)
xcopy /E /I /Y "%~dp0BepInEx\plugins\WorldOfKungfuKoreanPatch" "%GAME_DIR%\BepInEx\plugins\WorldOfKungfuKoreanPatch" >nul
if errorlevel 1 goto :fail
echo [완료] 대강호: 창룡과 백조 한국어 패치 v1.0.1 설치가 완료되었습니다.
echo [참고] 원본 게임 파일은 일절 수정되지 않았습니다.
pause
exit /b 0

:fail
echo [오류] 설치 실패: 게임 경로와 파일, 쓰기 권한, 게임 실행 여부를 확인하세요.
pause
exit /b 1
