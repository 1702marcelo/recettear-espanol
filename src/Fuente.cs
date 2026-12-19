using System;
using System.IO;
using System.Text;

namespace RecettearES
{
    internal static class Fuente
    {
        // Recettear trata como inicio de un par los bytes con el bit alto a 1.
        // Estas posiciones ASCII imprimibles no se usan en los textos visibles.
        // La fuente cambia su dibujo, sin ocupar otra columna en los menús.
        const string Letras="áéíóúüñ¿¡ÁÉÍÚ";
        const string Casillas="[]^~_|@{}'&$`";
        internal static byte[] Codificar(string texto)
        {
            byte[] resultado=new byte[texto.Length];
            for(int i=0;i<texto.Length;++i)
            {
                int c=texto[i];
                if(c>127)
                {
                    int n=Letras.IndexOf((char)c);
                    if(n<0) throw new InvalidDataException("La fuente no tiene el carácter «"+(char)c+"».");
                    c=Casillas[n];
                }
                else if(Casillas.IndexOf((char)c)>=0 || Pares.IndexOf((char)c)>=0)
                    throw new InvalidDataException("Carácter reservado en el texto español.");
                resultado[i]=(byte)c;
            }
            return resultado;
        }

        internal static string Decodificar(string s)
        {
            var t=s.ToCharArray();
            for(int i=0;i<t.Length;i++)
            {
                int j=Casillas.IndexOf(t[i]);
                if(j>=0 && j<Letras.Length)t[i]=Letras[j];
                else if(t[i]>127)throw new InvalidDataException("Se encontró un símbolo sin traducir en un campo de lectura.");
            }
            return new string(t);
        }

        static int Redondeo(double v) { return (int)Math.Round(v,MidpointRounding.ToEven); }
        static double Radio(double x,double y) { return Math.Sqrt(x*x+y*y); }
        static double Distancia(char c,double dx,int y)
        {
            if(c=='ñ' || c=='Ñ')
            {
                double menor=1000;
                for(int p=-14;p<=14;++p)
                    menor=Math.Min(menor,Radio(dx-p/2.0,y-7.7-1.65*Math.Sin(p/4.4)));
                return menor-1.85;
            }
            if(c=='ü'||c=='Ü') return Radio(Math.Abs(dx)-5,y-7.7)-2.5;
            double v=Math.Min(1,Math.Max(0,((dx+2.5)*6-(y-10)*5)/61));
            return Radio(dx+2.5-6*v,y-10+5*v)-2.1;
        }
        static void Escribir(byte[] indice,int q,int posicion,int valor)
        {
            Buffer.BlockCopy(BitConverter.GetBytes(valor),0,indice,q*40+posicion*4,4);
        }
        // «RÁPIDO» tiene una columna de valor más estrecha que el rótulo.
        // Estos tres pares solo se emplean en esa opción. Conservan la altura
        // y la línea de base de la fuente. No se estrecha el resto del juego.
        const string Pares=";=\\";
        internal static byte[] Velocidad(string valor)
        {
            if(valor!="RÁPIDO")throw new InvalidDataException("Etiqueta de velocidad incorrecta.");
            return Encoding.ASCII.GetBytes(Pares);
        }
        static void ComponerPar(byte[] indice,byte[] datos,ref int libre,int limite,int par,int ancho)
        {
            byte[] letras=Codificar("RÁPIDO");
            int fila=47,cima=36,origen=0;
            byte[] ocupacion=new byte[fila*ancho];
            for(int n=0;n<2;n++)
            {
                int p=letras[par*2+n]*40;
                int inicio=BitConverter.ToInt32(indice,p),alto=BitConverter.ToInt32(indice,p+24);
                int w=BitConverter.ToInt32(indice,p+28),h=BitConverter.ToInt32(indice,p+32);
                int corte=par==1?22:ancho/2;
                int res=n==0?corte:ancho-corte;
                if(alto>cima || h+cima-alto>fila)throw new InvalidDataException("La letra supera la caja de velocidad.");
                for(int y=0;y<h;y++)
                for(int x=0;x<res;x++)
                {
                    // Promedio de cobertura proporcional. Luminosidad y alfa
                    // se guardan por separado en los dos grupos de cuatro bits de cada píxel.
                    int a=x*w,b=(x+1)*w,luz=0,alfa=0;
                    for(int k=a/res;k*res<b;k++)
                    {
                        int peso=Math.Min(b,(k+1)*res)-Math.Max(a,k*res);
                        int pixel=datos[inicio+y*w+k];
                        luz+=peso*(pixel>>4);
                        alfa+=peso*(pixel&15);
                    }
                    ocupacion[(y+cima-alto)*ancho+origen+x]=(byte)(((luz+w/2)/w)*16+(alfa+w/2)/w);
                }
                origen+=res;
            }
            if(libre+ocupacion.Length>limite)throw new InvalidDataException("No cabe el rótulo de velocidad.");
            Buffer.BlockCopy(ocupacion,0,datos,libre,ocupacion.Length);
            int[] campos={libre,ocupacion.Length,ancho,50,0,37,cima,ancho,fila,0};
            for(int j=0;j<campos.Length;j++)Escribir(indice,Pares[par],j,campos[j]);
            libre+=ocupacion.Length;
        }
        internal static void Ampliar(Edicion e)
        {
            byte[] indice=(byte[])e.Leer("fontidx.bin").Clone();
            byte[] datos=(byte[])e.Leer("fontdata.bin").Clone();
            int puntero=BitConverter.ToInt32(indice,0x82*40),limite=BitConverter.ToInt32(indice,0xa0*40);
            for(int j=0;j<Letras.Length;j++)
            {
                char c=Letras[j];
                bool invertido=(c=='¿'||c=='¡');
                int letra=c=='¿'?'?':c=='¡'?'!':c.ToString().Normalize(NormalizationForm.FormD)[0];
                int p=letra*40,q=Casillas[j];
                int origen=BitConverter.ToInt32(indice,p),tam=BitConverter.ToInt32(indice,p+4);
                int alto=BitConverter.ToInt32(indice,p+24),columnas=BitConverter.ToInt32(indice,p+28);
                int filas=BitConverter.ToInt32(indice,p+32);
                if(tam!=filas*columnas)throw new InvalidDataException("Formato de letra incorrecto.");
                byte[] glifo=new byte[tam];
                Buffer.BlockCopy(datos,origen,glifo,0,tam);
                if(invertido)
                {
                    Array.Reverse(glifo);
                    if(c=='¿') alto-=3;
                }
                else
                {
                    if(c=='í')
                    {
                        Array.Clear(glifo,0,columnas*12);
                        filas-=9;alto-=9;
                        Buffer.BlockCopy(glifo,columnas*9,glifo,0,filas*columnas);
                    }
                    if(char.IsUpper(c))
                    {
                        // La tilde debe quedar dentro del alto útil, incluso
                        // al resaltar la opción con el cursor.
                        int ajuste=alto+10-35;
                        int nueva=filas-ajuste;
                        for(int k=0;k<nueva;++k)
                        {
                            int anterior=Redondeo(k*(filas-1.0)/(nueva-1));
                            Buffer.BlockCopy(glifo,anterior*columnas,glifo,k*columnas,columnas);
                        }
                        filas=nueva;alto-=ajuste;
                    }
                    byte[] grande=new byte[(filas+10)*columnas];
                    Buffer.BlockCopy(glifo,0,grande,columnas*10,filas*columnas);
                    glifo=grande;filas+=10;alto+=10;
                    for(int y=0;y<17;y++)
                    for(int x=0;x<columnas;x++)
                    {
                        double d=Distancia(c,x-(columnas-1)*.5,y);
                        if(d>4) continue;
                        int luz=Redondeo(Math.Max(0,Math.Min(1,.5-d))*14)+1;
                        int opacidad=Math.Min(15,Math.Max(0,Redondeo((4.35-d)*5.7)));
                        int pixel=y*columnas+x;
                        glifo[pixel]=(byte)Math.Max(glifo[pixel],luz*16+opacidad);
                    }
                }
                if(puntero+glifo.Length>limite)throw new InvalidDataException("La tipografía no cabe.");
                Buffer.BlockCopy(glifo,0,datos,puntero,glifo.Length);
                Buffer.BlockCopy(indice,p,indice,q*40,40);
                Escribir(indice,q,0,puntero);
                Escribir(indice,q,1,glifo.Length);
                Escribir(indice,q,6,alto);
                Escribir(indice,q,8,filas);
                puntero+=glifo.Length;
            }
            ComponerPar(indice,datos,ref puntero,limite,0,44);
            ComponerPar(indice,datos,ref puntero,limite,1,36);
            ComponerPar(indice,datos,ref puntero,limite,2,44);
            e.Sustituir("fontidx.bin",indice);
            e.Sustituir("fontdata.bin",datos);
        }
    }
}
