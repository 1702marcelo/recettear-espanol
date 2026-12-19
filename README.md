# Recettear en español

**Traducido por Tacamine**

Traducción no oficial de *Recettear: An Item Shop’s Tale* del japonés al español latino. Para la edición inglesa 1.108 de [Steam para Windows](https://store.steampowered.com/app/70400/).

**[Descargar el parche 1.0.0 en ZIP](https://raw.githubusercontent.com/1702marcelo/recettear-espanol/v1.0.0/descargas/Recettear-ES-v1.0.0.zip)** · [Comprobar el SHA-256](https://raw.githubusercontent.com/1702marcelo/recettear-espanol/v1.0.0/descargas/Recettear-ES-v1.0.0.zip.sha256) · [Ver las instrucciones en texto simple](LEEME.txt)

El ZIP pesa menos de 1 MB. Requiere una copia compatible del juego. **Abre Jugar.cmd en cada sesión para ver todos los menús en español.** Todo el código del instalador está [aquí para revisarlo](src). El paquete se distribuye sin ejecutables, imágenes ni grabaciones del juego.

## Instalación

1. En las propiedades del juego en Steam, elige **Inglés**. Es la edición sobre la que se instala la traducción. No necesitas descargar la japonesa.
2. Cierra Recettear y su configurador. Extrae el ZIP completo en una carpeta donde puedas escribir, separada del juego.
3. Abre **Instalar.cmd**. Comprueba la carpeta de Recettear que detecta. Si te pide la ubicación, indica la carpeta que contiene `recettear.exe`.
4. Escribe **S** y pulsa **Intro**. La traducción de la introducción puede tardar un poco. Espera el mensaje de instalación completa.
5. Con Steam abierto, usa **Jugar.cmd** desde la carpeta del parche cada vez que quieras jugar. Si lo iniciaste desde la biblioteca de Steam, abre **Jugar.cmd** en la pantalla de título para traducir los menús que siguen en inglés. Mantén el idioma de Steam en inglés.

Se probó sobre la edición de Steam con número de compilación 11606. Necesitas Windows de 64 bits, .NET Framework 4.8 con su compilador de C# y Media Foundation con soporte para WMV. En las ediciones N de Windows puede hacer falta el paquete de características multimedia. Se recomienda disponer de unos 500 MB libres para la instalación. Las ediciones de otras tiendas y los paquetes que ya hayan modificado los archivos principales quedan fuera de esta versión.

## Qué está traducido

- Las escenas, las variantes de los finales, las clases de Tear y las conversaciones del mostrador. Son 3986 mensajes de escenas, 181 de tutoriales y 1228 de compraventa.
- Los nombres y descripciones de 538 objetos y las 33 entradas de objetos sin identificar. Se actualizaron las referencias en las recetas de fusión, el botín y los pedidos de los clientes.
- Los menús, el configurador, el calendario, los avisos de los pisos, el boletín, las pantallas de ayuda y los informes.
- Los textos integrados en 157 gráficos, entre ellos los carteles, los controles de los aventureros, los nombres de los jefes y los créditos.
- La introducción con textos en español, las letras de las canciones en pantalla y los nueve capítulos del manual. Se conservan las voces, la música y la interpretación cantada originales en japonés.

La traducción se hizo con inteligencia artificial a partir de la edición japonesa de Steam. Se conservaron los nombres propios romanizados para que coincidan con los de los personajes y las voces. Recette habla con entusiasmo, Tear mide sus palabras, Alouette presume de sus modales y Prime le contesta con mucha más confianza. Se adaptaron los juegos de palabras y se acortaron algunas frases para los cuadros de texto. El manual adapta las instrucciones japonesas a esta edición de Windows.

## Comandos y accesibilidad

| Archivo | Función |
| --- | --- |
| [Instalar.cmd](Instalar.cmd) | Traduce el juego y guarda los originales. |
| [Jugar.cmd](Jugar.cmd) | Abre el juego por Steam y traduce los menús de esa sesión. También funciona con el juego ya abierto. |
| [Verificar.cmd](Verificar.cmd) | Comprueba los datos del parche, los archivos instalados y la copia de seguridad. |
| [Lectura.cmd](Lectura.cmd) | Crea cuatro documentos HTML locales después de instalar el parche. |
| [Restaurar.cmd](Restaurar.cmd) | Recupera los archivos originales para volver al inglés. |

El manual ilustrado se abre en `manual/manual.htm`, dentro del juego. Como complemento, **Lectura.cmd** crea una carpeta **Lectura** junto al instalador. Puedes consultar los cuatro documentos con el navegador y un lector de pantalla, sin conexión.

- **Manual.html** contiene los controles y las instrucciones de juego.
- **Tienda.html** reúne las lecciones, el regateo, los boletines y las fichas de los ocho aventureros con sus habilidades.
- **Catalogo.html** permite buscar objetos por nombre, comprobar sus precios base y seguir enlaces entre las 101 recetas de fusión y sus ingredientes. En 89 fichas puedes desplegar una versión más extensa de la descripción que aparece en el juego.
- **Escenas.html** incluye las 215 secuencias por tema y personaje. Contiene revelaciones de la historia y sus finales. Se añadieron títulos y se identificaron algunas voces por el contexto.

Los documentos usan encabezados de nivel 2 para los grupos y de nivel 3 para las entradas. Son una ayuda de consulta externa. El juego no anuncia los menús ni narra la partida en tiempo real.

## Qué cambia en tu computadora

[Ejecutar.cmd](src/Ejecutar.cmd) compila los archivos de C# con el compilador de Windows en la subcarpeta `Compilado`. El instalador lee la ubicación de Steam y comprueba las huellas de la edición compatible. No pide contraseñas ni descarga componentes adicionales.

[Instalacion.cs](src/Instalacion.cs) limita las sustituciones en la carpeta del juego a 13 archivos. Los originales se copian y verifican en **Recettear-ES.respaldo**, dentro de la carpeta del juego, antes de realizar las sustituciones.

- `bmpdata.bin` reúne los guiones, las tablas, los gráficos y la ampliación de la fuente para tildes, eñes y signos de apertura. Los doce archivos de datos base se conservan.
- `custom.exe` contiene el configurador. Se traducen sus textos y recursos y se comprueba el resultado. Su sección de código queda intacta.
- `recet_op.wmv` se vuelve a generar localmente con los rótulos de la introducción en español y el audio original.
- `manual/manual.htm` y nueve páginas de `manual/data` pasan a mostrar el manual en español.

**El archivo `recettear.exe` se conserva intacto.** [Jugar.cmd](Jugar.cmd) abre Recettear mediante Steam o reconoce el juego abierto. [Etiquetas.cs](src/Etiquetas.cs) verifica la ubicación, la versión y los textos de Recettear antes de escribir en la memoria del juego. Comprueba 813 etiquetas y 11 referencias a nombres. [Barra.cs](src/Barra.cs) traduce ocho rótulos de la barra de ventana cuando está disponible. El comando termina después de comprobar los cambios. Al cerrar el juego se descartan los cambios de esa sesión. Puedes revisar los [textos de la interfaz](texto/interfaz) y el código antes de ejecutarlo.

Las partidas `save.dat`, `_save.dat` y la configuración personal `recet.ini` quedan fuera de esa lista. Conserva **Recettear-ES.respaldo** mientras uses el parche. Si quieres cambiar de idioma, instalar otra versión o pedir a Steam que vuelva a comprobar los archivos, restaura primero el original.

## Cómo comprobar la descarga

La huella SHA-256 de **Recettear-ES-v1.0.0.zip** es

```text
da8df85a12fede1b74820aef693e6f48319b345424234b8f957f1c17c64e40b3
```

En PowerShell, desde la carpeta de descarga, ejecuta

```powershell
Get-FileHash -Algorithm SHA256 -LiteralPath '.\Recettear-ES-v1.0.0.zip'
```

Compara los 64 caracteres. Si el resultado es distinto, descarta la descarga. La coincidencia permite comprobar que recibiste el mismo archivo publicado. Puedes revisar los [datos y sus huellas](datos.sha256), las [fuentes](src) y [reconstruir el ZIP](PRUEBAS.md) sin instalar el juego.

## Restaurar el original y pedir ayuda

Cierra el juego y su configurador. Ejecuta **Restaurar.cmd**, confirma la carpeta y espera el aviso. Puedes volver a extraer el ZIP si ya no tienes los comandos.

Si se interrumpió la instalación, conserva el respaldo y ejecuta **Verificar.cmd**. Si indica que solo se aplicó una parte, usa **Restaurar.cmd** antes de repetir la instalación. Si se detecta un cambio ajeno, se conserva ese archivo para que puedas revisarlo.

Se comprobaron la instalación, la lectura de los recursos, las medidas del texto y la restauración. La revisión interactiva de todas las rutas, resoluciones y combinaciones de objetos queda pendiente. [Detalle de las pruebas y límites](PRUEBAS.md).

Puedes [informar de un error](https://github.com/1702marcelo/recettear-espanol/issues) con el menú o la escena, el personaje, la frase y los pasos para reproducirlo. Evita publicar datos personales, partidas o archivos del juego.

## Créditos

Recettear es obra de EasyGameStation. Carpe Fulgur realizó la localización inglesa. Este proyecto independiente no está afiliado a esas empresas.

Se consultó [Recettear Repacker de UnrealPowerz](https://github.com/UnrealPowerz/recettear-repacker) para estudiar los formatos de los archivos y contrastar la lectura del paquete. El instalador incorpora su propia implementación en C# y no requiere esas herramientas.
