using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace RecettearES
{
    // Formatos de datos de la edición inglesa de Recettear 1.108.
    internal static class Recursos
    {
        internal const int Bloque = 10485760;
        internal static int Entero(byte[] b, int i)
        {
            return (b[i] << 24) | (b[i+1] << 16) | (b[i+2] << 8) | b[i+3];
        }
        static void Anotar(Stream s, int n)
        {
            for (int i=24; i>=0; i-=8) s.WriteByte((byte)(n >> i));
        }
        internal static byte[] DescomprimirLzss(byte[] b, int inicio, int largo)
        {
            byte[] texto = new byte[largo];
            int j=0, i=inicio;
            while (j<largo)
            {
                int marcas=b[i++];
                for (int mascara=128; mascara>0 && j<largo; mascara>>=1)
                {
                    if ((marcas & mascara)==0) texto[j++]=b[i++];
                    else
                    {
                        int a=b[i++], distancia=((a & 240)<<4) + b[i++];
                        if (distancia==0 || distancia>j) throw new InvalidDataException("Referencia LZSS incorrecta.");
                        int n=a & 15;
                        if (n==0) n=16+b[i++];
                        for (int k=0;k<=n;k++,j++) texto[j]=texto[j-distancia];
                    }
                }
            }
            return texto;
        }
        internal static byte[] DescomprimirLzw(byte[] b, int inicio, int largo, int esperado)
        {
            var tabla=new byte[4096][];
            for(int t=0;t<256;t++) tabla[t]=new byte[]{(byte)t};
            int prox=257, bits=0, cola=0;
            byte[] anterior=null;
            using(var salida=new MemoryStream(esperado))
            {
                for (int i=inicio; i<inicio+largo; i++)
                {
                    cola=(cola<<8)+b[i];
                    bits+=8;
                    if (bits<12) continue;
                    bits-=12;
                    int cod=cola>>bits;
                    cola&=(1<<bits)-1;
                    if(cod==256) { prox=257; continue; }
                    if(cod>prox) throw new InvalidDataException("Referencia LZW incorrecta.");
                    byte[] palabra=tabla[cod];
                    if (anterior!=null && prox<4096)
                    {
                        var nueva=new byte[anterior.Length+1];
                        Buffer.BlockCopy(anterior,0,nueva,0,anterior.Length);
                        nueva[anterior.Length]=(cod==prox ? anterior : palabra)[0];
                        if (cod==prox) palabra=nueva;
                        tabla[prox++]=nueva;
                    }
                    salida.Write(palabra,0,palabra.Length);
                    anterior=palabra;
                    if(salida.Length>esperado) throw new InvalidDataException("Tamaño LZW fuera de rango.");
                }
                if(salida.Length!=esperado) throw new InvalidDataException("Tamaño LZW incorrecto.");
                return salida.ToArray();
            }
        }
        static byte[] ComprimirLzw(byte[] datos)
        {
            int[] claves=new int[16384], codigos=new int[16384];
            int prox=257, prefijo=datos[0], parcial=-1;
            using(var z=new MemoryStream())
            {
                for(int i=1; i<=datos.Length; i++)
                {
                    int c=(i==datos.Length ? 0 : datos[i]);
                    if (i<datos.Length)
                    {
                        int clave=(prefijo<<8)+c+1;
                        int h=(int)(unchecked((uint)clave*2654435761u)>>18);
                        while(claves[h]!=0 && claves[h]!=clave) h=(h+1)&16383;
                        if(claves[h]==clave){prefijo=codigos[h];continue;}
                        if(prox<4096){claves[h]=clave;codigos[h]=prox++;}
                    }
                    if(parcial<0)
                    {
                        z.WriteByte((byte)(prefijo>>4));
                        parcial=(prefijo&15)<<4;
                    }
                    else
                    {
                        z.WriteByte((byte)(parcial|(prefijo>>8)));
                        z.WriteByte((byte)prefijo);
                        parcial=-1;
                    }
                    prefijo=c;
                }
                if (parcial>=0) z.WriteByte((byte)parcial);
                return z.ToArray();
            }
        }
        // El índice y el paquete usan el mismo control de formato de 16 bits.
        static int Control(int suma,int valor)
        {
            suma^=valor<<8;
            for(int i=0;i<8;i++) suma=((suma<<1)-((suma&32768)==0?0:4129))&65535;
            return suma;
        }
        internal static byte[] Cerrar(MemoryStream s,int marca)
        {
            int suma=65535;
            byte[] datos=s.GetBuffer();
            for(int i=0;i<s.Length;i++) suma=Control(suma,datos[i]);
            int final=65535^marca;
            for(int i=0;i<8;i++)
                final=(final&1)==0 ? final>>1 : (((final+4129)&65535)>>1)|32768;
            for(int alto=0;alto<256;alto++)
            {
                int delta=Control(suma,alto)^final;
                if((delta&255)!=0) continue;
                s.WriteByte((byte)alto);
                s.WriteByte((byte)(delta>>8));
                return s.ToArray();
            }
            throw new InvalidDataException("Control de formato incompatible.");
        }
        internal static byte[] Empaquetar(SortedDictionary<string,byte[]> archivos)
        {
            using (var s=new MemoryStream())
            using (var z=new MemoryStream())
            {
                Anotar(s,archivos.Count);
                foreach(var par in archivos)
                {
                    byte[] nombre=Encoding.ASCII.GetBytes(par.Key), datos=par.Value;
                    if(nombre.Length>=84) throw new InvalidDataException("Nombre demasiado largo.");
                    byte[] comprimido=ComprimirLzw(datos);
                    s.Write(nombre,0,nombre.Length);
                    s.Write(new byte[84-nombre.Length],0,84-nombre.Length);
                    Anotar(s,datos.Length); Anotar(s,(int)z.Length); Anotar(s,comprimido.Length);
                    z.Write(comprimido,0,comprimido.Length);
                }
                z.WriteTo(s);
                return Cerrar(s,0x21dc);
            }
        }
    }
}
