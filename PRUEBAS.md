# Comprobar Recettear en español 1.0.0

La [página del parche](README.md) contiene la descarga y los pasos de instalación. Para jugar basta con el ZIP. Las comprobaciones de esta página son opcionales.

## Reproducir la descarga

La etiqueta [v1.0.0](https://github.com/1702marcelo/recettear-espanol/tree/v1.0.0) contiene los 285 archivos de texto del paquete, el [programa de empaquetado](empaquetar.py) y la copia del ZIP publicada. Puedes reconstruir el archivo sin tener Recettear instalado. Hace falta Python 3 con su biblioteca estándar. Para obtener el código con Git y comparar los dos archivos en PowerShell, ejecuta estos comandos en una carpeta de trabajo.

```powershell
git clone --depth 1 --branch v1.0.0 https://github.com/1702marcelo/recettear-espanol.git
Set-Location -LiteralPath .\recettear-espanol
python .\empaquetar.py .\reconstruido
Get-FileHash -Algorithm SHA256 -LiteralPath .\descargas\Recettear-ES-v1.0.0.zip
Get-FileHash -Algorithm SHA256 -LiteralPath .\reconstruido\Recettear-ES-v1.0.0.zip
```

Las dos huellas deben coincidir con la del [archivo de comprobación](descargas/Recettear-ES-v1.0.0.zip.sha256). El programa verifica las 260 entradas de [datos.sha256](datos.sha256), limita las rutas que se pueden añadir y fija el orden, las fechas y los saltos de línea del contenido. El ZIP se guarda sin compresión.

La coincidencia comprueba la igualdad de los archivos. El paquete se publica sin firma digital. Para revisar qué se ejecuta, empieza por los cinco comandos de la carpeta principal y sigue con [Ejecutar.cmd](src/Ejecutar.cmd) y [Programa.cs](src/Programa.cs). Puedes abrirlos en un editor de texto antes de ejecutarlos.

## Comprobar la instalación

1. Con la edición inglesa 1.108 de Steam, cierra el juego y el configurador. Abre **Verificar.cmd**. Debe reconocer la edición compatible.
2. Ejecuta **Instalar.cmd** y después **Verificar.cmd**. Comprueba que se reconocen los 13 archivos traducidos y sus 13 originales. En la carpeta del juego, `Recettear-ES.respaldo/archivos.sha256` guarda las huellas anteriores y posteriores a la instalación.
3. Con Steam abierto, ejecuta **Jugar.cmd**. En el título, comprueba que se leen «Nueva partida», «Cargar», «Enciclopedia», «Opciones» y «Salir». En Opciones, revisa «Música» y el margen de «RÁPIDO». En la Enciclopedia, abre la primera espada y comprueba las dos líneas de la descripción y los controles de la esquina superior derecha.
4. **Lectura.cmd** crea el manual, el catálogo, las escenas y la guía de la tienda en una carpeta nueva. Si la carpeta ya existe, la conserva y usa otro nombre.
5. Si deseas volver al inglés, cierra el juego y el configurador, ejecuta **Restaurar.cmd** y comprueba el estado con **Verificar.cmd**.

## Resultados de esta versión

- En Windows de 64 bits con la compilación 11606 de Steam, la instalación sustituyó 13 archivos y creó la carpeta de respaldo. Se compararon las huellas de 1097 archivos existentes antes del primer arranque. El ejecutable principal, los archivos de partida y la configuración personal quedaron intactos.
- En una copia de prueba se comprobó la reinstalación, la cancelación y la restauración. También se ensayó la detección de archivos modificados, de una copia dañada y de una instalación parcial. Al terminar la restauración, los 75 archivos de la copia coincidían con sus originales.
- Se leyeron los 400 recursos del paquete instalado con una segunda herramienta. Se comprobaron los 241 archivos de texto, los 157 gráficos y los dos archivos de la fuente. Se midieron las líneas de las 538 descripciones con los anchos de la fuente del juego.
- En dos instalaciones, los 3053 fotogramas decodificados de la introducción dieron la misma huella. El audio conservó los 931 bloques y la huella de la pista japonesa original. Windows puede generar metadatos distintos en el archivo WMV. La comparación reproducible del ZIP es independiente de esos metadatos.
- Se comprobó el arranque por Steam, la traducción de las etiquetas en memoria y la barra de ventana. Se revisaron en pantalla los menús principales, el crédito de Tacamine, la tilde y el margen de «RÁPIDO» en Opciones y la ficha de la espada en la Enciclopedia.
- Se verificaron los 3054 enlaces internos de los documentos de lectura, los 3986 mensajes de las escenas, las 538 fichas, las 89 descripciones ampliadas y las 101 recetas.

## Alcance de las pruebas

La revisión visual se hizo en modo ventana a 1024 × 768. No se ha jugado cada ruta hasta el final ni se han recorrido todas las combinaciones de personajes, equipo y resoluciones. Los mensajes de inicio anteriores a la carga de la traducción y algunos diálogos propios de Windows, como la información de versión, pueden conservar texto en inglés. Si se inicia directamente desde Steam, parte de los menús queda en inglés hasta que se abre **Jugar.cmd**.

Si detectas una frase fuera del recuadro o un problema de traducción, [abre una incidencia](https://github.com/1702marcelo/recettear-espanol/issues). Indica la versión, la resolución, el nombre de la pantalla o el personaje y cómo llegar a ese punto.
