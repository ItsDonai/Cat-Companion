@echo off
cd /d "%~dp0"
if not exist "sprites\Cat Sprite Sheet.png" (
    echo Falta la hoja de sprites de Elthen. Consulta README.md para descargarla.
    exit /b 1
)
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /out:CatCompany-0.3-dev.exe /resource:"sprites\Cat Sprite Sheet.png",cat.png CatCompany.cs Core\*.cs Windows\*.cs Tests\*.cs
