@echo off
rem Downloads sing-box and xray into .\bin (checksums are verified). See tools\get-engines.ps1.
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\get-engines.ps1"
