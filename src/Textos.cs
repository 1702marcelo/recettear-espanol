using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RecettearES
{
    internal static class Textos
    {
        static readonly Encoding utf=new UTF8Encoding(false,true);
        static readonly Encoding uno=Encoding.GetEncoding(28591);
        static readonly byte[] fin={13,10};
        // El código de página de un byte mantiene las posiciones originales
        // incluso en líneas que mezclan texto con campos técnicos de Shift-JIS.
        static string[] Filas(byte[] bytes,bool conservar)
        {
            var filas=new List<string>();
            string[] brutas=uno.GetString(bytes).Split('\n');
            for(int j=0;j<brutas.Length;j++)
            {
                string s=brutas[j].TrimEnd('\r');
                if(j==brutas.Length-1 && s.Length==0)continue;
                if(conservar) {filas.Add(s);continue;}
                int comentario=s.IndexOf("//",StringComparison.Ordinal);
                if(comentario>=0)s=s.Substring(0,comentario);
                s=s.TrimEnd(' ','\t','\r');
                if(s.Length>0 && !s.TrimStart(' ','\t').StartsWith("/",StringComparison.Ordinal)) filas.Add(s);
            }
            return filas.ToArray();
        }
        static int Numero(string s)
        {
            return int.Parse(s,NumberStyles.None,CultureInfo.InvariantCulture);
        }
        static void Anadir(MemoryStream destino,byte[] texto)
        {
            destino.Write(texto,0,texto.Length);
            destino.Write(fin,0,2);
        }
        static byte[] Guion(string[] original,string[] instrucciones,ref int cuenta)
        {
            using(var s=new MemoryStream())
            {
                for(int i=1;i<instrucciones.Length;i++)
                {
                    string orden=instrucciones[i];
                    if(orden.Length==0 || orden[0]=='#')continue;
                    if(orden[0]=='=')
                    {
                        string[] rango=orden.Substring(1).Split(' ');
                        int j=Numero(rango[0])-1,n=Numero(rango[1]);
                        if(j<0 || n<=0 || n>original.Length-j)throw new InvalidDataException("Rango inválido en el guion.");
                        for(int k=0;k<n;k++)Anadir(s,uno.GetBytes(original[j+k]));
                    }
                    else if(orden[0]=='+' || orden[0]=='!')
                    {
                        if(orden[0]=='+')cuenta++;
                        // Los identificadores y nombres de recursos se conservan en ASCII.
                        var texto=orden[0]=='+' ? Fuente.Codificar(orden.Substring(1)) : Encoding.ASCII.GetBytes(orden.Substring(1));
                        if(texto.Length>=256)throw new InvalidDataException("Una línea del guion excede el límite.");
                        Anadir(s,texto);
                    }
                    else throw new InvalidDataException("Instrucción inválida en la línea "+(i+1));
                }
                return s.ToArray();
            }
        }
        static byte[] Tabla(string[] original,string[] instrucciones,bool pisos)
        {
            using(var s=new MemoryStream())
            {
                int j=1;
                for(int i=0;i<original.Length;++i)
                {
                    var fila=uno.GetBytes(original[i]);
                    int pos=0;
                    while(j<instrucciones.Length)
                    {
                        string orden=instrucciones[j];
                        if(orden.Length==0 || orden[0]=='#') {j++;continue;}
                        int tab=orden.IndexOf('\t');
                        string[] rango=orden.Substring(0,tab).Split(' ');
                        if(Numero(rango[0])!=i+1)break;
                        int desde=Numero(rango[1]),longitud=Numero(rango[2]);
                        if(desde<pos || longitud>fila.Length-desde)throw new InvalidDataException("Columna inválida en la fila "+(i+1));
                        s.Write(fila,pos,desde-pos);
                        string valor=orden.Substring(tab+1)+(pisos?" ":"");
                        byte[] b=Fuente.Codificar(valor);
                        s.Write(b,0,b.Length);
                        pos=desde+longitud;
                        j++;
                    }
                    s.Write(fila,pos,fila.Length-pos);
                    s.Write(fin,0,2);
                }
                if(j!=instrucciones.Length) throw new InvalidDataException("Quedaron filas sin aplicar.");
                return s.ToArray();
            }
        }
        internal static void Aplicar(Edicion edicion,string raiz)
        {
            int cuenta=0;
            var usados=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach(string tipo in new[]{"iv","kyaku","data","tablas"})
            {
                string carpeta=Path.Combine(raiz,"texto",tipo);
                foreach(var archivo in Directory.GetFiles(carpeta,"*.txt"))
                {
                    var ordenes=File.ReadAllLines(archivo,utf);
                    string id=ordenes[0].Substring(1);
                    if(!Regex.IsMatch(id,@"^(iv/iv[0-9]+_[0-9]+\.ivt|(kyaku|data)/[a-z0-9_]+\.txt)$") ||
                        !usados.Add(id))throw new InvalidDataException("Recurso inválido o duplicado. "+id);
                    string[] original=Filas(edicion.Leer(id),id=="data/item.txt");
                    try
                    {
                        edicion.Sustituir(id,tipo=="tablas" ? Tabla(original,ordenes,id=="data/snews.txt") : Guion(original,ordenes,ref cuenta));
                    }
                    catch(Exception e)
                    {
                        throw new InvalidDataException("No se pudo traducir "+id+". "+e.Message,e);
                    }
                }
            }
            if(usados.Count!=241 || cuenta!=5395)throw new InvalidDataException("Faltan textos del parche.");
            Console.WriteLine("Se incorporaron {0} mensajes. Se actualizaron {1} archivos de texto.",cuenta,usados.Count);
        }
    }
}
