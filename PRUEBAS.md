# Comprobar Recettear en español 1.1.0

La [página del parche](README.md) contiene la descarga y los pasos de instalación. Para jugar basta con el ZIP. Las comprobaciones de esta página son opcionales.

## Reproducir la descarga

La etiqueta [v1.1.0](https://github.com/1702marcelo/recettear-espanol/tree/v1.1.0) contiene los 287 archivos de texto del paquete, el [programa de empaquetado](empaquetar.py) y la copia del ZIP publicada. Puedes reconstruir el archivo sin tener Recettear instalado. Hace falta Python 3 con su biblioteca estándar. Para obtener el código con Git y comparar los dos archivos en PowerShell, ejecuta estos comandos en una carpeta de trabajo.

```powershell
git clone --depth 1 --branch v1.1.0 https://github.com/1702marcelo/recettear-espanol.git
Set-Location -LiteralPath .\recettear-espanol
python -X utf8 .\comprobar_textos.py
python -X utf8 .\empaquetar.py .\reconstruido
Get-FileHash -Algorithm SHA256 -LiteralPath .\descargas\Recettear-ES-v1.1.0.zip
Get-FileHash -Algorithm SHA256 -LiteralPath .\reconstruido\Recettear-ES-v1.1.0.zip
```

Las dos huellas deben coincidir con la del [archivo de comprobación](descargas/Recettear-ES-v1.1.0.zip.sha256). El programa verifica las 260 entradas de [datos.sha256](datos.sha256), limita las rutas que se pueden añadir y fija el orden, las fechas y los saltos de línea del contenido. El ZIP se guarda sin compresión.

La coincidencia comprueba la igualdad de los archivos. El paquete se publica sin firma digital. Para revisar qué se ejecuta, empieza por los seis comandos de la carpeta principal y sigue con [Ejecutar.cmd](src/Ejecutar.cmd) y [Programa.cs](src/Programa.cs). Puedes abrirlos en un editor de texto antes de ejecutarlos.

## Revisar los textos sin abrir el juego

[comprobar_textos.py](comprobar_textos.py) lee los archivos de la traducción. Verifica el orden, la capacidad y el destino de las 813 etiquetas y las 11 referencias del juego. Contrasta los textos de 62 etiquetas de la interfaz y cuatro referencias concretas. También revisa formatos de precio, cantidades, días, posición del rótulo del artículo, crédito y uso del apóstrofo.

Se cuentan 5395 mensajes de los guiones y 131 mensajes de ayuda. Para las 10 845 líneas de esta versión se estima el ancho de las letras, con espacio reservado para textos variables. El criterio de revisión es un máximo de tres líneas por página, 26 caracteres y 664 unidades de ancho por línea. Es una estimación de espacio. El resultado visual puede variar con el contexto y la resolución.

## Comprobar la instalación

1. Con la edición inglesa 1.108 de Steam, cierra el juego y el configurador. Abre **Verificar.cmd**. Debe reconocer la edición compatible.
2. Ejecuta **Instalar.cmd** y después **Verificar.cmd**. Comprueba que se reconocen los 13 archivos traducidos y sus 13 originales. En la carpeta del juego, `Recettear-ES.respaldo/archivos.sha256` guarda las huellas anteriores y posteriores a la instalación.
3. Sigue los [pasos de inicio desde Steam](README.md#inicio-desde-steam). Arranca con el acceso directo de Steam. En modo ventana, busca «Archivo», «Ver» y «Ayuda» en la barra y «Traducido por Tacamine» en la parte inferior del título. Comprueba que `Compilado/UltimoInicio.txt` confirme las etiquetas de la sesión.
4. **Lectura.cmd** crea el manual, el catálogo, las escenas y la guía de la tienda en una carpeta nueva. Si la carpeta ya existe, la conserva y usa otro nombre.
5. Para volver al inglés, cierra el juego y el configurador. Si añadiste la línea en las propiedades de Steam, retírala. Ejecuta **Restaurar.cmd** y comprueba el estado con **Verificar.cmd**.

## Qué comprobar durante una partida

| Pantalla | Resultado esperado |
| --- | --- |
| Opciones y Enciclopedia | La tilde de «RÁPIDO» se ve entera. En la primera espada se leen las dos líneas de descripción y los controles de la esquina superior derecha. |
| Escena inicial | Al pulsar Esc se pregunta «¿Quieres saltar esta escena?» y se puede elegir «Sí» o «No». |
| Gremio de Mercaderes | «Comprar», «Vender», «Hablar» y «Salir». Los temas nuevos se señalan con **!**. Con «Hablar» se lee «Si tienes dudas, pregúntame». |
| Lista de compra | La cantidad sigue al nombre, por ejemplo «Espada fina (x1)». Los detalles incluyen tipo, efecto, precio base y precios de venta. |
| Tienda | Se puede elegir «Abrir tienda» o «Volver». El regateo distingue cuánto pedir y cuánto ofrecer. «Aceptar» confirma y «Corregir» devuelve al precio. |
| Artículo de vitrina | Al vender el pan de nuez, «Destacado» debe quedar entre el rótulo «ARTÍCULO» y el nombre del pan. |
| Cambio de día | El rótulo de la transición y el calendario deben indicar «Día» y el número correspondiente. |
| Gremio de Aventureros | El nivel y el oficio de Louie aparecen en español. Se indica «Gratis» si no cobra. Para salir, elige los objetos y selecciona «¡Vamos!». |

## Resultados de esta versión

- Se comprobó en Windows de 64 bits con la compilación 11606 de Steam. Se realizó una instalación nueva y se probó la actualización desde la 1.0.0. El ejecutable principal, los archivos de partida y la configuración personal conservaron sus huellas.
- En una copia aislada se probaron la cancelación de la actualización y la restauración, el intento de instalar dos veces, los cambios externos en un archivo, una copia de seguridad dañada y una instalación parcial. Al restaurar la copia de prueba, sus 75 archivos coincidieron con los originales.
- Una segunda herramienta leyó los 400 recursos del paquete instalado. Se comprobaron los 241 archivos de texto, los 157 gráficos y los dos archivos de la fuente. Se midieron las 538 descripciones y se revisaron 3318 casos de interfaz, incluidos los precios, las existencias y las fichas de aventureros.
- En las dos instalaciones los 3053 fotogramas decodificados de la introducción dieron la misma huella. La pista de audio conserva los 931 bloques y la huella de la pista japonesa original. Windows puede generar metadatos diferentes en el archivo WMV.
- En el arranque real con el acceso directo de Steam, se verificaron 813 etiquetas y 11 referencias a nombres en la sesión, además de los ocho rótulos de la barra de ventana. Se revisaron en pantalla el título, el crédito de Tacamine y la pregunta de salida. En la revisión anterior se comprobaron «RÁPIDO» y la ficha de la espada.
- Se verificaron los 3055 enlaces internos de los documentos de lectura, los 3986 mensajes de las escenas, las 538 fichas, las 89 descripciones ampliadas y las 101 recetas.

## Alcance de las pruebas

La revisión visual se hizo en modo ventana a 1024 × 768. No se ha jugado cada ruta hasta el final ni se han recorrido todas las combinaciones de personajes, equipo y resoluciones. Los mensajes de inicio anteriores a la carga de la traducción y algunos diálogos propios de Windows, como la información de versión, pueden conservar texto en inglés. La tabla anterior sirve de guía para probar las pantallas. Los textos y las medidas del gremio, las negociaciones y el cambio de día se comprobaron en los recursos. Falta recorrer en pantalla todas esas situaciones con la versión final. Para traducir los menús de la sesión se necesita el parámetro de Steam o **Jugar.cmd**.

Si detectas una frase fuera del recuadro o un problema de traducción, [abre una incidencia](https://github.com/1702marcelo/recettear-espanol/issues). Indica la versión, la resolución, el nombre de la pantalla o el personaje y cómo llegar a ese punto.
