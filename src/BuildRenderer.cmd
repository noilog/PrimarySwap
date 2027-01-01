@echo off
setlocal
call "%~1" >nul
if errorlevel 1 exit /b 1
cl /nologo /utf-8 /O2 /EHsc /MT /LD /Foartifacts\Renderer.obj src\Renderer.cpp dwrite.lib d2d1.lib user32.lib gdi32.lib /link /IMPLIB:artifacts\Renderer.lib /Brepro /OUT:artifacts\Renderer.dll
