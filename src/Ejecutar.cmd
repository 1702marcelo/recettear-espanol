@echo off
setlocal EnableExtensions DisableDelayedExpansion
pushd "%~dp0.." || exit /b 1
set "NET=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "RESULTADO=1"
if not exist "%NET%\csc.exe" (
  echo Se necesita .NET Framework 4.8 de 64 bits para compilar el instalador.
  goto fin
)
if not exist "Compilado\" mkdir "Compilado"
if not exist "Compilado\" (
  echo Extrae el ZIP a una carpeta donde puedas escribir.
  goto fin
)
echo Preparando el instalador local de Recettear...
"%NET%\csc.exe" /noconfig /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 /out:"Compilado\RecettearES.exe" /r:"%NET%\System.dll" /r:"%NET%\System.Core.dll" /r:"%NET%\System.Drawing.dll" src\Programa.cs src\Steam.cs src\Instalacion.cs src\Huellas.cs src\Interfaz.cs src\Etiquetas.cs src\Barra.cs src\Edicion.cs src\Recursos.cs src\Fuente.cs src\Textos.cs src\Atlas.cs src\Rotulos.cs src\Multimedia.cs src\Pelicula.cs src\Manual.cs src\Lectura.cs
if errorlevel 1 (
  echo No se pudo compilar. Comprueba el contenido de la carpeta y los permisos de escritura.
  goto fin
)
"Compilado\RecettearES.exe" %*
set "RESULTADO=%errorlevel%"
:fin
popd
if /i "%~1"=="jugar" if "%RESULTADO%"=="0" exit /b 0
if "%~2"=="" (
  echo Pulsa una tecla para cerrar esta ventana.
  pause >nul
)
exit /b %RESULTADO%
