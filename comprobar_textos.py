"""Comprobaciones de regresión de la interfaz. Solo requieren Python 3."""
from pathlib import Path
import re

RAIZ = Path(__file__).resolve().parent


def exigir(ok, mensaje):
    if not ok:
        raise ValueError(mensaje)


def leer(nombre):
    return (RAIZ / nombre).read_text(encoding="utf-8")


def datos():
    etiquetas = {}
    referencias = {}
    anterior = 0
    for linea in leer("texto/interfaz/juego.txt").splitlines():
        if not linea or linea.startswith("#"):
            continue
        campos, _, valor = linea.partition("\t")
        tipo, clave, n = campos.split(" ")
        exigir(int(clave, 16) >= anterior, "Entrada fuera de orden en " + clave)
        if tipo == "P":
            referencias[clave] = n
            anterior = int(clave, 16) + 4
            continue
        exigir(tipo in ("J", "W"), "Tipo inesperado en " + clave)
        valor = valor.replace(r"\s", " ").replace(r"\n", "\n")
        exigir(0 < len(valor) < int(n), "Longitud incorrecta en " + clave)
        etiquetas[clave] = valor
        anterior = int(clave, 16) + int(n)
    exigir(len(etiquetas) == 813 and len(referencias) == 11, "Recuento de etiquetas inesperado")
    for origen, destino in referencias.items():
        exigir(destino in etiquetas, "Falta el nombre de " + origen)
    return etiquetas, referencias


def comprobar_dialogos():
    # Estimación con el ancho de avance de los caracteres que usa la traducción.
    # Se reserva espacio para nombres, días y cantidades generados por el juego.
    anchos = {letra: ancho for letras, ancho in (
        (",.Iilí", 16), ("!1j¡", 20), ('"', 24), (" %AMWgmxÁ", 32)
    ) for letra in letras}
    variables = {"<S>": (20, 596), "<I>": (21, 596), "<D1>": (1, 64),
                 "<DA>": (17, 340), "<Y>": (10, 336)}
    prefijo = re.compile(r"^\+(?:msg\d*:\d+:(?:s\w\w|\d+):|\d+,CHR\d+,\d+,|-[234],)")
    fuentes = []
    for carpeta, esperado in (("iv", 3986), ("kyaku", 1228), ("data", 181)):
        total = 0
        for archivo in sorted((RAIZ / "texto" / carpeta).glob("*.txt")):
            for i, linea in enumerate(archivo.read_text(encoding="utf-8").splitlines(), 1):
                if linea.startswith("+"):
                    lugar = archivo.stem + ", línea " + str(i)
                    m = prefijo.match(linea)
                    exigir(m, "Revisar el inicio de " + lugar)
                    fuentes.append((lugar, linea[m.end():]))
                    total += 1
        exigir(total == esperado, "Revisar el número de mensajes en " + carpeta)
    ayuda = re.findall(r"^J ([0-9A-F]{6}) 201\t(.+)$", leer("texto/interfaz/juego.txt"), re.M)
    exigir(len(ayuda) == 131, "Revisar los mensajes de ayuda")
    lineas = 0
    for lugar, texto in fuentes + ayuda:
        texto = re.sub(r"(?:<KEY>|<W>|<C>)+$", "", texto)
        for pagina in texto.split("<C>"):
            renglones = pagina.split("<BR>")
            exigir(len(renglones) <= 3, "Demasiadas líneas en " + lugar)
            for renglon in renglones:
                largo = ancho = 0
                for etiqueta, (n, unidades) in variables.items():
                    veces = renglon.count(etiqueta)
                    largo += n * veces
                    ancho += unidades * veces
                    renglon = renglon.replace(etiqueta, "")
                exigir("<" not in renglon and ">" not in renglon, "Revisar el formato en " + lugar)
                largo += len(renglon)
                ancho += sum(anchos.get(letra, 28) for letra in renglon)
                exigir(0 < largo <= 26 and ancho <= 664, "Revisar el ancho en " + lugar)
                lineas += 1
    print(len(fuentes), "mensajes de guion y", len(ayuda), "de ayuda.", lineas, "líneas comprobadas.")


def probar():
    e, refs = datos()
    comprobar_dialogos()
    for sitio, valor in (("1CE2F0", "Comprar"), ("127F4C", "Abrir tienda"),
                         ("1C4DD4", "Louie, espadachín"), ("1C4DE8", "Nagi, lancera")):
        exigir(e[refs[sitio]] == valor, "Revisar la referencia de " + valor)
    grupos = {
        "Gremio y mercado": {
            "1CE5C8": "Vender", "1CE5D0": "Hablar", "1CE5E0": "Salir",
            "1CE5E8": "Salir", "1CE5D8": "Fusión", "1CE5FC": "!", "1CE680": "!",
            "1CE6FC": "Aquí tienes lo que<BR>vende el gremio.",
            "1CE744": "Si tienes dudas,<BR>pregúntame.",
            "1CE81C": "¡Voy a vender lo que<BR>ya no necesito!",
            "1CE728": "¿Vendes lo que sobra?", "1CE6CC": "¡Llegué al mercado!<BR>¿Qué hago ahora?",
            "1CE600": "¿Qué es el gremio?", "1CE614": "¿Qué puedo hacer?",
            "1CE628": "El nivel mercantil", "1CE640": "La ciudad",
            "1CE650": "Objetos misteriosos", "1CE664": "La fusión", "1CE674": "Volver"
        },
        "Existencias y detalles": {
            "1C605C": "%s (x%d)", "1C5DCC": "Compra: %s", "1C5DE0": "Venta: %s",
            "1C5E38": "Tienes: %d", "1C5E64": "Tipo", "1C5E6C": "Tipo",
            "1C5E74": "Efecto", "1C5E7C": "Precio base", "1C5E88": "Venta más alta",
            "1C5E9C": "Venta más baja", "1C5F6C": "ATQ+%d ", "1C5FB0": "ATQ+%d "
        },
        "Regateo y artículo destacado": {
            "1C55E8": "Precio alto %s", "1C55F8": "Precio bajo %s",
            "1C5608": "Precio base %s", "1C5618": "Destacado",
            "1C5628": "¿Cuánto le ofrezco?", "1C5640": "¿Cuánto le pido?",
            "1C5658": "%s%% del valor base", "1C5684": "Aceptar", "1C568C": "Corregir"
        },
        "Escenas y apertura de la tienda": {
            "1C6124": "¿Quieres saltar esta escena?", "1AC7D4": "Sí",
            "1CE4B4": "Sí", "128298": "Volver"
        },
        "Aventureros y salida": {
            "1C4F38": "Gratis", "1C5254": "Salir", "1C52DC": "Nv. %d %s",
            "1C4F48": "Joven espadachín que sueña", "1C4F64": "con ser un gran aventurero.",
            "1C4F84": "Versátil y fácil de manejar.", "1C6054": "Nada", "1C52E8": "¡Vamos!",
            "1C4E64": 'Elige los objetos que vas a llevar.<BR>Después, selecciona "¡Vamos!"<BR>al principio de la lista.'
        },
        "Calendario, balance y guardado": {
            "128FCC": "Día %d", "1C4160": "Día %d", "1CDEFC": "Día %d",
            "1D064C": "Día %2d %s", "1D075C": "Día --", "1D0764": "Día %d",
            "1D076C": "Día --", "1D0774": "Día %d", "1CDEEC": "Balance del día"
        }
    }
    for grupo, esperados in grupos.items():
        for clave, valor in esperados.items():
            exigir(e[clave] == valor, "Revisar " + grupo + " en " + clave)
        print(grupo, len(esperados), "etiquetas comprobadas")
    exigir(e["1C52E8"] in e["1C4E64"], "La instrucción de salida y la opción deben coincidir")
    exigir(e["1C5640"] in leer("texto/kyaku/recette.txt"), "La lección y la venta discrepan")
    exigir(e["1C5658"] % "110" == "110% del valor base", "Porcentaje incorrecto")
    for n in (1, 2, 31, 100):
        exigir(e["1CDEFC"] % n == "Día " + str(n), "Día incorrecto")
    for n in (1, 3, 10, 99):
        exigir(e["1C605C"] % ("Espada fina", n) == "Espada fina (x%d)" % n,
               "Cantidad incorrecta")
    rotulos = leer("rotulos/01.txt").split("@ shopmode\n", 1)[1]
    cabecera = re.search(r"^t \d+ (\d+) \d+ (\d+) objetivo .+ ARTÍCULO$", rotulos, re.M)
    exigir(cabecera and sum(map(int, cabecera.groups())) <= 32, "Revisar la banda del artículo destacado")
    exigir("¡OBJETIVO!" not in rotulos, "Se superponen dos títulos")
    exigir(re.search(r"^t 321 \d+ \d+ \d+ abrev .+ Día$", leer("rotulos/03.txt"), re.M),
           "Falta el rótulo gráfico del día")
    exigir("Traducido por Tacamine" in leer("rotulos/01.txt"), "Falta el crédito")
    casillas = re.search(r'const string Casillas="([^"]+)"', leer("src/Fuente.cs"))
    exigir(casillas and "'" not in casillas.group(1), "Se está usando el apóstrofo para una tilde")
    print("Textos, referencias, formatos y coordenadas correctos para la versión 1.1.0.")


if __name__ == "__main__":
    probar()
