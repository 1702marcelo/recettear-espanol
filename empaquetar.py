"""Construye el ZIP del parche con la biblioteca estándar de Python 3.

Ejecutar desde una copia limpia de la etiqueta publicada. No requiere el juego.
La lista cerrada de rutas impide añadir archivos locales generados al probar.
"""
import argparse
import hashlib
import re
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_STORED

RAIZ = Path(__file__).resolve().parent
VERSION = "1.1.0"
NOMBRE = "Recettear-ES-v" + VERSION + ".zip"
FUENTES = (
    "Atlas Barra Edicion Etiquetas Fuente Huellas InicioSteam Instalacion Interfaz Lectura Manual "
    "Multimedia Pelicula Programa Recursos Rotulos Steam Textos"
).split()
EXTRAS = [
    "LEEME.txt", "Instalar.cmd", "Verificar.cmd", "Lectura.cmd",
    "Restaurar.cmd", "Jugar.cmd", "Steam.cmd", "src/Ejecutar.cmd", "datos.sha256"
] + ["src/" + f + ".cs" for f in FUENTES]
PATRON = re.compile(
    r"Manual\.html|Escenas\.txt|rotulos/[01][0-9]\.txt|"
    r"texto/(iv|kyaku|data|tablas|interfaz)/[a-z0-9_]+\.txt"
)

def suma(datos):
    return hashlib.sha256(datos).hexdigest()

def contenido(ruta):
    p = RAIZ / ruta
    if not p.is_file() or p.is_symlink() or RAIZ not in p.resolve().parents:
        raise ValueError("Archivo ausente o inesperado. " + ruta)
    datos = p.read_bytes().replace(b"\r\n", b"\n")
    datos.decode("utf-8", "strict")
    if b"\x00" in datos or b"\r" in datos:
        raise ValueError("No es texto válido. " + ruta)
    if ruta.endswith(".cmd"):
        datos = datos.replace(b"\n", b"\r\n")
    return datos

def publicar(carpeta):
    entradas = {ruta: contenido(ruta) for ruta in EXTRAS}
    for fila in entradas["datos.sha256"].decode("utf-8").splitlines():
        huella, ruta = fila.split("  ")
        if not PATRON.fullmatch(ruta) or ruta in entradas:
            raise ValueError("Archivo no permitido o repetido. " + ruta)
        b = contenido(ruta)
        if suma(b) != huella:
            raise ValueError("El contenido no coincide con datos.sha256. " + ruta)
        entradas[ruta] = b
    if len(entradas) != len(EXTRAS) + 260:
        raise ValueError("Número inesperado de archivos")
    carpeta.mkdir(parents=True, exist_ok=True)
    zip_path = carpeta / NOMBRE
    # Almacenar sin compresión evita diferencias entre versiones de zlib.
    with ZipFile(zip_path, "w", compression=ZIP_STORED) as z:
        for ruta, datos in sorted(entradas.items()):
            info = ZipInfo("Recettear-ES/" + ruta, (2026, 12, 20, 0, 0, 0))
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            z.writestr(info, datos)
    with ZipFile(zip_path) as z:
        if z.testzip() is not None or len(z.namelist()) != len(entradas):
            raise ValueError("No se pudo verificar el ZIP")
    resultado = suma(zip_path.read_bytes()) + "  " + NOMBRE + "\n"
    (carpeta / (NOMBRE + ".sha256")).write_bytes(resultado.encode("ascii"))
    print(resultado, end="")

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("destino", type=Path, nargs="?", default=RAIZ / "descargas")
    publicar(parser.parse_args().destino)
