using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace RecettearES
{
    // Solo el configurador. El ejecutable del juego se conserva tal cual.
    internal static class Interfaz
    {
        internal const string ConfigES="e47e5bad15e96806e4d763f8f1622508e69d3ef0ae5bea8215ea87be4193403c";

        static int Hex(string s) { return int.Parse(s,NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture); }
        static int Num(string s) { return int.Parse(s,NumberStyles.None,CultureInfo.InvariantCulture); }
        static void Requerir(bool valido)
        {
            if(!valido)throw new InvalidDataException("Región o instrucción de interfaz no válida.");
        }
        internal static byte[] Configurar(byte[] original,string raiz)
        {
            const string nombre="custom.exe";
            Huellas.Comprobar(original,Huellas.Original[nombre],nombre);
            byte[] salida=(byte[])original.Clone();
            var win=Encoding.GetEncoding(1252,EncoderFallback.ExceptionFallback,DecoderFallback.ExceptionFallback);
            const int desde=0x35000;
            const int hasta=0x67000;
            string ruta=Path.Combine(raiz,"texto","interfaz","config.txt");
            int inicio=0,tamano=0;
            using(var recurso=new MemoryStream())
            {
                foreach(string fila in File.ReadLines(ruta,new UTF8Encoding(false,true)))
                {
                    if(fila.Length==0 || fila[0]=='#') continue;
                    int tab=fila.IndexOf('\t');
                    string[] p=(tab<0 ? fila : fila.Substring(0,tab)).Split(' ');
                    if(tamano!=0)
                    {
                        if(fila[0]=='+')
                        {
                            var etiqueta=Encoding.Unicode.GetBytes(fila.Substring(1)+"\0");
                            recurso.Write(etiqueta,0,etiqueta.Length);
                        }
                        else if(p[0]=="=")
                        {
                            // Controles, dimensiones, identificadores y campos sin traducir.
                            int pos=Num(p[1]),cantidad=Num(p[2]);
                            Requerir(pos<=tamano && cantidad<=tamano-pos);
                            recurso.Write(original,inicio+pos,cantidad);
                        }
                        else if(p[0]=="U")
                        {
                            // Posición y tamaño, en unidades de diálogo. Algunas
                            // direcciones solo tenían espacio para dos letras.
                            Requerir(p.Length==5);
                            for(int i=1;i<=4;i++)
                            {
                                int medida=Num(p[i]);
                                Requerir(medida<=530);
                                recurso.WriteByte((byte)medida);
                                recurso.WriteByte((byte)(medida>>8));
                            }
                        }
                        else if(p[0]==".")
                        {
                            int n=Num(p[1]);
                            Requerir(n>=1 && n<=3);
                            for(int i=0;i<n;++i)recurso.WriteByte(0);
                        }
                        else
                        {
                            Requerir(fila=="E");
                            Array.Clear(salida,inicio,tamano);
                            Buffer.BlockCopy(recurso.GetBuffer(),0,salida,inicio,(int)recurso.Length);
                            tamano=0;
                            recurso.SetLength(0);
                        }
                        Requerir(recurso.Length<=tamano);
                        continue;
                    }
                    int a=Hex(p[1]);
                    if(p[0]=="R")
                    {
                        inicio=a; tamano=Num(p[2]);
                        Requerir(inicio==434768 && tamano==4936);
                        continue;
                    }
                    Requerir(a>=desde && a<hasta);
                    Requerir(p[0]=="W" && tab>=1);
                    string texto=fila.Substring(tab+1).Replace(@"\s"," ").Replace(@"\n","\n");
                    byte[] valor=win.GetBytes(texto);
                    int limite=Num(p[2]);
                    Requerir(valor.Length<limite && limite<=hasta-a);
                    Array.Clear(salida,a,limite);
                    Buffer.BlockCopy(valor,0,salida,a,valor.Length);
                }
                Requerir(tamano==0);
            }
            Huellas.Comprobar(salida,ConfigES,nombre+" en español");
            return salida;
        }
    }
}
