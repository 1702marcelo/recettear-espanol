using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace RecettearES
{
    // El directorio de recursos de Steam se lee tal cual. Los cambios van a
    // un nuevo paquete de actualizaciones. Nunca se escriben los datos base.
    internal sealed class Edicion
    {
        readonly byte[] baseJuego;
        readonly Dictionary<string,Entrada> directorio=new Dictionary<string,Entrada>(StringComparer.OrdinalIgnoreCase);
        internal readonly SortedDictionary<string,byte[]> cambios=new SortedDictionary<string,byte[]>(StringComparer.Ordinal);

        struct Entrada
        {
            public int posicion, longitud;
        }
        internal Edicion(string juego,string paqueteOriginal)
        {
            byte[] indice=File.ReadAllBytes(Path.Combine(juego,"lnkdatas.bin"));
            int n=Recursos.Entero(indice,0);
            if(n!=1188 || indice.Length!=4+140*n) throw new InvalidDataException("Índice de recursos inesperado.");
            baseJuego=new byte[Recursos.Bloque*12];
            for(int i=0;i<12;i++)
            {
                string archivo="data"+i.ToString("000")+".bin";
                byte[] bloque=File.ReadAllBytes(Path.Combine(juego,"bin",archivo));
                if (bloque.Length!=Recursos.Bloque) throw new InvalidDataException("Tamaño inesperado en "+archivo);
                Buffer.BlockCopy(bloque,0,baseJuego,i*Recursos.Bloque,Recursos.Bloque);
            }
            for(int i=0;i<n;i++)
            {
                int p=4+i*140;
                var nombre=Nombre(indice,p,128);
                directorio.Add(nombre,new Entrada{posicion=Recursos.Entero(indice,p+132),longitud=Recursos.Entero(indice,p+128)});
            }
            // Las correcciones oficiales tienen prioridad sobre el bloque base.
            var actual=File.ReadAllBytes(paqueteOriginal);
            Recorrer(actual,22,delegate(string archivo,byte[] datos){cambios.Add(archivo,datos);});
        }
        static string Nombre(byte[] b,int inicio,int limite)
        {
            int fin=Array.IndexOf<byte>(b,0,inicio,limite);
            if(fin<inicio+1)throw new InvalidDataException("Nombre de recurso incorrecto.");
            return Encoding.ASCII.GetString(b,inicio,fin-inicio);
        }
        static void Recorrer(byte[] paquete,int esperados,Action<string,byte[]> recibir)
        {
            int n=Recursos.Entero(paquete,0),inicio=4+n*96;
            if(n!=esperados || inicio>=paquete.Length)throw new InvalidDataException("Número de recursos inesperado.");
            for(int i=0;i<n;i++)
            {
                int p=4+i*96;
                string nombre=Nombre(paquete,p,84);
                int longitud=Recursos.Entero(paquete,p+84),posicion=Recursos.Entero(paquete,p+88);
                int bytes=Recursos.Entero(paquete,p+92);
                if(longitud<1 || longitud>32*1024*1024 || posicion<0 || bytes<1 ||
                    inicio+(long)posicion+bytes>paquete.Length) throw new InvalidDataException("Entrada inválida en "+nombre);
                recibir(nombre,Recursos.DescomprimirLzw(paquete,inicio+posicion,bytes,longitud));
            }
        }
        internal static Dictionary<string,byte[]> TextosInstalados(string juego)
        {
            var r=new Dictionary<string,byte[]>(StringComparer.Ordinal);
            Recorrer(File.ReadAllBytes(Path.Combine(juego,"bmpdata.bin")),400,delegate(string id,byte[] datos)
            {
                if(id.EndsWith(".txt",StringComparison.Ordinal) || id.EndsWith(".ivt",StringComparison.Ordinal))
                    r.Add(id,datos);
            });
            return r;
        }

        internal byte[] Leer(string nombre)
        {
            byte[] b;
            if (cambios.TryGetValue(nombre,out b)) return b;
            Entrada entrada;
            if (!directorio.TryGetValue(nombre,out entrada))
                throw new InvalidDataException("Falta el recurso "+nombre);
            return Recursos.DescomprimirLzss(baseJuego,entrada.posicion,entrada.longitud);
        }
        internal void Sustituir(string nombre,byte[] resultado)
        {
            if(!directorio.ContainsKey(nombre) && !cambios.ContainsKey(nombre))
                throw new InvalidDataException("El recurso no pertenece a la edición de Steam. "+nombre);
            cambios[nombre]=resultado;
        }
        internal byte[] Empaquetar()
        {
            var resultado=Recursos.Empaquetar(cambios);
            int i=0;
            // Volver a leer y contrastar byte por byte incluso los recursos
            // que ya estaban en la actualización oficial.
            Recorrer(resultado,cambios.Count,delegate(string nombre,byte[] datos)
            {
                byte[] previsto=cambios[nombre];
                if(datos.Length!=previsto.Length)
                    throw new InvalidDataException("Tamaño distinto para "+nombre);
                for(int k=0;k<datos.Length;++k)
                    if(datos[k]!=previsto[k])
                        throw new InvalidDataException("Diferencia al verificar "+nombre);
                ++i;
            });
            if(i!=cambios.Count) throw new InvalidDataException("Faltan recursos traducidos.");
            return resultado;
        }
    }
}
