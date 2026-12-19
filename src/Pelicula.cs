using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace RecettearES
{
    // Los rótulos de la apertura se componen en la propia PC sobre la película
    // de la instalación. No se necesita el vídeo, ni otro material, de Japón.
    internal sealed class Pelicula : IDisposable
    {
        static readonly int[,] fundidos={
            {633,655},{857,871},{1177,1190},{1257,1277},{1959,1977},
            {2027,2036},{2249,2269},{2390,2420},{2529,2533},{2533,2557},{2588,2604}
        };
        static readonly string[] letra={
            "De niña, papá me regaló este candelabro.",
            "Le puse el cartel de «Abierto» junto a la caja.",
            "Ni la princesa del cuento ni el príncipe en su corcel",
            "encontraron lo que yo voy a hallar.",
            "Sin darme cuenta, te sentaste en mi candelabro.",
            "Destella, brilla con tanta luz...",
            "y le sonríe a toda la ciudad.",
            "Quiero verlos sonreír y serles de ayuda.",
            "Hoy también llenamos los estantes y aquí te esperamos las dos.",
            "Siempre, por siempre, tenlo por seguro...",
            "te espero aquí para hacer realidad tu deseo."
        };
        static readonly int[,] tiempos={
            {553,731},{739,917},{930,1108},{1115,1319},{1356,1544},{1552,1712},
            {1719,1915},{1929,2114},{2121,2347},{2354,2503},{2505,2775}
        };
        static readonly Color tinta=C(0x432519),miel=C(0xffdf8b),crema=C(0xfff4ce),sombra=C(0x28180e);
        readonly Dictionary<int,Bitmap> cortes=new Dictionary<int,Bitmap>();
        readonly HashSet<int> preparar=new HashSet<int>();
        readonly Bitmap recibo;
        readonly FontFamily palo=Fuente("Trebuchet MS");
        readonly FontFamily romana=Fuente("Georgia");
        readonly bool[,] mascara=new bool[286,42];
        readonly Rectangle pantalla=new Rectangle(0,0,640,480);

        readonly Dictionary<string,string> fotos=new Dictionary<string,string>();
        internal static Dictionary<string,string> Crear(string entrada,string salida,byte[] cobro)
        {
            using(var p=new Pelicula(cobro))
            {
                Console.WriteLine("Preparando los textos de la introducción…");
                Multimedia.Convertir(entrada,null,p.Preparar,null);
                Console.WriteLine("Traduciendo la introducción y conservando las voces y la canción…");
                Multimedia.Convertir(entrada,salida,p.Dibujar,n=>{
                    if(n%750==0) Console.WriteLine("Introducción al {0} %.",(n*100)/3053);
                });
                return p.fotos;
            }
        }

        internal Pelicula(byte[] tga)
        {
            foreach(int n in fundidos) preparar.Add(n);
            preparar.Add(390);
            preparar.Add(810);
            preparar.Add(844);
            preparar.Add(2275);
            preparar.Add(2454);
            preparar.Add(2610);
            preparar.Add(2612);
            if(tga.Length<18+1024*1024*4 || tga[2]!=2 || tga[16]!=32 || tga[17]!=8 ||
                BitConverter.ToUInt16(tga,12)!=1024 || BitConverter.ToUInt16(tga,14)!=1024)
                throw new InvalidDataException("Formato de la imagen del recibo no válido.");
            recibo=new Bitmap(1024,640,PixelFormat.Format32bppArgb);
            var datos=recibo.LockBits(new Rectangle(0,0,1024,640),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
            try
            {
                for(int y=0;y<640;y++)
                    Marshal.Copy(tga,18+(1023-y)*4096,IntPtr.Add(datos.Scan0,y*datos.Stride),4096);
            }
            finally { recibo.UnlockBits(datos); }
        }
        public void Dispose()
        {
            foreach(var x in cortes.Values) x.Dispose();
            recibo.Dispose();palo.Dispose();romana.Dispose();
        }
        internal IEnumerable<int> Claves { get { return preparar; } }
        static Bitmap Copia(Bitmap img)
        {
            // Clone puede conservar memoria que gestiona el lector hasta el
            // siguiente ReadSample. Crear un búfer independiente para cada plano.
            Bitmap bmp=new Bitmap(640,480,PixelFormat.Format32bppRgb);
            using(var g=Graphics.FromImage(bmp))g.DrawImageUnscaled(img,0,0);
            return bmp;
        }
        internal void Preparar(Bitmap img,int n)
        {
            if(n==600)
            {
                // Control visual de orientación sin depender del signo de MF_MT_DEFAULT_STRIDE.
                if (img.GetPixel(80,38).B < 145 || img.GetPixel(80,470).B > 155)
                    throw new InvalidDataException("Orientación o color de la introducción no compatibles.");
            }
            if(!preparar.Contains(n)) return;
            if(n==390) { MascaraLetras(img); return; }
            Bitmap copia=Copia(n==2533?cortes[2454]:img);
            cortes.Add(n,copia);
            if(n==2275)
            {
                using(var g=Graphics.FromImage(cortes[2269])) Mezclar(g,copia,new Rectangle(119,209,403,52),1);
                return;
            }
            if(n!=810 && n!=844 && n!=2454 && n!=2610 && n!=2612) Plano(copia,n);
        }
        internal void Dibujar(Bitmap img,int n)
        {
            if(n<267 || n>3040) return;
            if(n>=2533 && n<=2556)
            {
                Salto(img,n);
                Cancion(img,n);
                return;
            }
            bool mezcla=false;
            for(int i=0;i<fundidos.GetLength(0);i++)
            {
                int a=fundidos[i,0],b=fundidos[i,1];
                if(n<=a||n>=b) continue;
                // Los textos de dos planos están superpuestos durante los fundidos.
                // Se recrea la transición con los dos fotogramas ya localizados.
                using(var g=Graphics.FromImage(img))
                {
                    Calidad(g);
                    float t=Rampa(n,a,b);
                    if (a==2390)
                    {
                        t=Rampa(n,2396,2414);
                        t=t*t*(3-2*t);
                    }
                    g.DrawImageUnscaled(cortes[a],0,0);
                    Mezclar(g,cortes[b],pantalla,t);
                    if(a==2390)
                        Relleno(g,A(Color.White,1-Math.Min(1,Math.Abs(.5f-t)*2)),0,0,640,480);
                }
                mezcla=true;
                break;
            }
            if(!mezcla)
            {
                if(n==2269)
                    using(var g=Graphics.FromImage(img))g.DrawImageUnscaled(cortes[n],0,0);
                else Plano(img,n);
            }
            if(n==780) Ilustrar(img,"tienda");
            if(n==821) Ilustrar(img,"objetos");
            if(n==1151) Ilustrar(img,"paredes");
            if(n==1390) Ilustrar(img,"mazmorra");
            if(n==1880) Ilustrar(img,"plaza");
            if(n==2300) Ilustrar(img,"venta");
            if(n==2621) Ilustrar(img,"recibo");
            if(n>=551 && n<2777) Cancion(img,n);
        }

        static Color C(int rgb) { return Color.FromArgb(unchecked((int)0xff000000) | rgb); }
        static float Normal(float x) {return Math.Min(1,Math.Max(0,x));}
        static float Rampa(int n,int ini,int fin) {return Normal((float)(n-ini)/(fin-ini));}
        static Color A(Color c,float a) {return Color.FromArgb((int)(255*Normal(a)+0.5f),c);}
        static Color Tono(Color c,Color d,float a)
        {
            a=Normal(a);
            return Color.FromArgb((int)(c.R+(d.R-c.R)*a+0.5f),(int)(c.G+(d.G-c.G)*a+0.5f),(int)(c.B+(d.B-c.B)*a+0.5f));
        }
        static FontFamily Fuente(string nombre)
        {
            try{return new FontFamily(nombre);}catch(ArgumentException){return FontFamily.GenericSansSerif;}
        }
        static void Calidad(Graphics g)
        {
            g.PageUnit=GraphicsUnit.Pixel;
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.CompositingQuality=CompositingQuality.HighQuality;
        }
        static void Mezclar(Graphics g,Image fondo,Rectangle zona,float t)
        {
            var matriz=new ColorMatrix();
            matriz.Matrix33=Normal(t);
            using(var efecto=new ImageAttributes())
            {
                efecto.SetColorMatrix(matriz);
                efecto.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(fondo,zona,zona.X,zona.Y,zona.Width,zona.Height,GraphicsUnit.Pixel,efecto);
            }
        }
        static void Relleno(Graphics g,Color c,float x,float y,float w,float h)
        {
            using(var brocha=new SolidBrush(c)) g.FillRectangle(brocha,x,y,w,h);
        }
        static void Recuadro(Graphics g,RectangleF r,float radio,Color arriba,Color abajo,Color borde,float grosor)
        {
            float d=Math.Min(radio*2,Math.Min(r.Height,r.Width)-0.01f);
            using(var via=new GraphicsPath())
            {
                via.AddArc(r.Left,r.Top,d,d,180,90);
                via.AddArc(r.Right-d,r.Top,d,d,270,90);
                via.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
                via.AddArc(r.Left,r.Bottom-d,d,d,90,90);
                via.CloseFigure();
                using(var fondo=new LinearGradientBrush(RectangleF.Inflate(r,1,1),arriba,abajo,90))g.FillPath(fondo,via);
                if(grosor>0) using(var lapiz=new Pen(borde,grosor))g.DrawPath(lapiz,via);
            }
        }
        static void Trazo(Graphics g,GraphicsPath path,Color relleno,Color linea,float ancho)
        {
            if(ancho>0)
                using(var pluma=new Pen(linea,ancho){LineJoin=LineJoin.Round})g.DrawPath(pluma,path);
            using(var brocha=new SolidBrush(relleno))g.FillPath(brocha,path);
        }

        // Centrado sobre los límites de la tinta. Si la frase es demasiado
        // ancha, se ajusta sólo el eje horizontal para conservar su altura.
        void Texto(Graphics g,string s,float x,float y,float w,float em,Color color,
            float borde=0,Color? linea=null,bool serif=false,bool negrita=true,
            bool izquierda=false,float mostrar=1)
        {
            if(String.IsNullOrEmpty(s)||mostrar<=0)return;
            using(var camino=new GraphicsPath())
            using(var formato=(StringFormat)StringFormat.GenericTypographic.Clone())
            {
                camino.AddString(s,serif?romana:palo,(int)(negrita?FontStyle.Bold:FontStyle.Regular),em,new PointF(0,0),formato);
                var r=camino.GetBounds();
                if(r.Width<=0) return;
                float k=Math.Min(1,w/r.Width);
                using(var m=new Matrix(k,0,0,1,x+(izquierda?0:(w-k*r.Width)/2)-k*r.X,y-r.Top-r.Height/2))
                    camino.Transform(m);
                var anterior=g.Save();
                if(mostrar<1)g.SetClip(new RectangleF(x-4,y-em,w*mostrar+4,em*2),CombineMode.Intersect);
                Trazo(g,camino,color,linea??tinta,borde);
                g.Restore(anterior);
            }
        }

        // La copia instalada del manual incluye ilustraciones ya traducidas,
        // tomadas del propio juego antes de añadir la letra de la canción.
        void Ilustrar(Bitmap img,string lugar)
        {
            using(var foto=new Bitmap(640,441,PixelFormat.Format24bppRgb))
            using(var ms=new MemoryStream())
            {
                using(var g=Graphics.FromImage(foto)) g.DrawImageUnscaled(img,0,0);
                foto.Save(ms,ImageFormat.Jpeg);
                fotos.Add(lugar,Convert.ToBase64String(ms.ToArray()));
            }
        }
        void Plano(Bitmap img,int n)
        {
            if(n>=270 && n<=429) RestaurarMoneda(img,n);
            if(n>=2604 && n<=2638) { Pago(img,n); return; }
            using(var g=Graphics.FromImage(img))
            {
                Calidad(g);
                if(n>=267 && n<=432)
                {
                    float v=Rampa(n,269,281)*Rampa(n,430,396);
                    Texto(g,"Un hada y una niña  ·  Segundo encuentro",63,236,514,24,
                        A(C(0xfff2c6),v),3,A(C(0x0c0a19),v),true,false,false,Rampa(n,269,320));
                }
                else if(n>=517 && n<=549 || n>=2768 && n<3040) Lema(img,g,n);
                else if(n>=551 && n<=741)
                {
                    if(n>=655) Abierto(g,n);
                    Credito(g,n);
                }
                else if(n>=744 && n<=857 || n>=1114 && n<=1257) Tienda(g,n);
                else if(n>=937 && n<=976)
                    Dialogo(g,102,358,282,Rampa(n,936,954),"Quizá no haga falta","esperar a que nos compre","un aventurero.");
                else if(n>=1977 && n<=2027)
                {
                    Dia(g,1);
                    if(n<=1978)
                    {
                        Recuadro(g,new RectangleF(190,318,64,31),11,C(0xfff6d7),C(0xf7e9bc),tinta,0);
                        Texto(g,"¿?",190,332,64,22,miel,3);
                        Dialogo(g,85,358,267,1,"…Señorita, sabía que te","iba a salir mal lo de","infiltrarte.");
                    }
                    if(n>=1991)
                        Dialogo(g,201,358,265,Rampa(n,1990,2010),"¿P-pero qué dices?","¡Es que el enemigo es","demasiado perspicaz!");
                }
                else if(n>=2135 && n<=2249)
                {
                    float v=Rampa(n,2135,2151);
                    Banda(g,208,52,100,v,false);
                    Texto(g,"Cómo abrir tu tienda…",122,234,396,26,Tono(Color.White,crema,v),2.4f,A(sombra,v),true);
                }
                else if(n>=2269 && n<=2533) Negocio(g,n);
                else if(n>=2557 && n<=2588)
                {
                    Rey(g);
                }
            }
        }


        // Usar el propio contorno de las letras estáticas para despejar la
        // moneda mientras gira. Se conservan los destellos y el resto del plano.
        void MascaraLetras(Bitmap img)
        {
            for(int y=4;y<37;y++) for(int x=4;x<282;x++)
            {
                Color p=img.GetPixel(176+x,215+y);
                if(p.B<62 || p.B<p.R-2 || p.G<p.R-5)continue;
                for(int j=-3;j<=3;j++)for(int i=-3;i<=3;i++)
                    if(i*i+j*j<=11) mascara[x+i,y+j]=true;
            }
        }
        void RestaurarMoneda(Bitmap img,int n)
        {
            int limite=Math.Min(282,18+(n-269)*8);
            const int ox=176,oy=215;
            for(int x=2;x<limite;x++)for(int y=1;y<41;y++)
            {
                if(!mascara[x,y])continue;
                int t=y-1,b=y+1,l=x-1,r=x+1;
                while(t>0 && mascara[x,t])--t;
                while(b<41 && mascara[x,b])++b;
                while(l>0 && mascara[l,y])--l;
                while(r<285 && mascara[r,y])++r;
                Color vertical=Tono(img.GetPixel(ox+x,oy+t),img.GetPixel(ox+x,oy+b),(y-t)/(float)(b-t));
                Color horizontal=Tono(img.GetPixel(ox+l,oy+y),img.GetPixel(ox+r,oy+y),(x-l)/(float)(r-l));
                float alpha=(b-t)*(b-t)/(float)((b-t)*(b-t)+(r-l)*(r-l));
                img.SetPixel(ox+x,oy+y,Tono(vertical,horizontal,alpha));
            }
        }

        void Banda(Graphics g,int arriba,int altura,int lado,float opacidad,bool azul)
        {
            int ancho=640-2*lado;
            var r=new Rectangle(lado-60,arriba,ancho+120,altura);
            Color fondo=Tono(Color.White,C(azul?0x192740:0x3c1c14),opacidad);
            using(var br=new LinearGradientBrush(r,Color.Transparent,fondo,0f))
            {
                br.InterpolationColors=new ColorBlend(4){
                    Colors=new[]{A(fondo,0),fondo,fondo,A(fondo,0)},Positions=new[]{0f,.15f,.85f,1f}};
                g.FillRectangle(br,r);
                Color oro=Tono(Color.White,miel,opacidad);
                br.InterpolationColors=new ColorBlend(5){
                    Colors=new[]{A(oro,0),A(oro,.65f),oro,A(oro,.65f),A(oro,0)},Positions=new[]{0f,.2f,.5f,.8f,1f}};
                g.FillRectangle(br,r.Left,r.Top+2,r.Width,1);
                g.FillRectangle(br,r.Left,r.Bottom-3,r.Width,1);
                if(azul)g.FillRectangle(br,lado+26,229,ancho-52,1);
            }
            foreach(int x in new[]{lado+10,630-lado})
            {
                int y=arriba+altura/2;
                using(var br=new SolidBrush(Tono(Color.White,miel,opacidad)))
                    g.FillPolygon(br,new[]{new Point(x-4,y),new Point(x,y-6),new Point(x+4,y),new Point(x,y+6)});
            }
        }

        void Lema(Bitmap img,Graphics g,int n)
        {
            bool final=n>2000;
            float centro=final?320:325,alto=final?288.6f:353.6f;
            float k=final?.917f:1;
            float radio=final?Math.Min(141,(n-2766)*4.7f):141;
            float fundido=final?1:Rampa(n,517,535)*Rampa(n,550,542);
            float oscuro=final && n>=2974 ? (float)img.GetPixel(9,9).R/255 : 1;
            Color papel=Tono(Color.Black,Tono(Color.White,C(0xfffbe4),fundido),oscuro);
            if(!final && n>=544)papel=Tono(papel,C(0xe3e3e3),Rampa(n,544,550));
            var v=g.Save();
            g.TranslateTransform(centro,alto);
            g.ScaleTransform(k,k);
            g.SetClip(new RectangleF(-radio,-28,radio*2,56));
            var curva=new List<PointF>();
            for(int i=-142;i<=142;i++)
                curva.Add(new PointF(i,(float)(-6.4*Math.Cos(i*Math.PI/90))-.31f*Math.Max(0,Math.Abs(i)-116)));
            using(var pincel=new LinearGradientBrush(new PointF(-143,0),new PointF(143,0),papel,papel))
            for(int i=0;i<5;i++)
            {
                Color tono=A(papel,i==4?1:.41f);
                pincel.InterpolationColors=new ColorBlend(4){Colors=new[]{A(papel,0),tono,tono,A(papel,0)},
                    Positions=new[]{0f,.044f,.956f,1f}};
                using(var p=new Pen(pincel,36-i*1.08f))g.DrawLines(p,curva.ToArray());
            }

            using(var texto=new GraphicsPath())
            {
                texto.AddString("Cómo abrir tu tienda",palo,(int)FontStyle.Bold,24.4f,PointF.Empty,StringFormat.GenericTypographic);
                RectangleF r=texto.GetBounds();
                PointF[] puntos=texto.PathPoints;
                for(int i=0;i<puntos.Length;i++)
                {
                    float x=((puntos[i].X-r.Left)/r.Width-.5f)*250;
                    float y=puntos[i].Y-r.Top-r.Height*.5f;
                    float q=(float)(-6.4*Math.Cos(x*Math.PI/90))-.28f*Math.Max(0,Math.Abs(x)-114);
                    puntos[i]=new PointF(x-.20f*(float)Math.Sin(x*Math.PI/90)*y,y+q-1.3f);
                }
                using(var via=new GraphicsPath(puntos,texto.PathTypes,FillMode.Winding))
                {
                    var giro=g.Save();
                    g.TranslateTransform(1.2f,2.1f);
                    using(var brocha=new SolidBrush(A(Tono(Color.Black,C(0xc57642),oscuro),.45f*fundido)))
                        g.FillPath(brocha,via);
                    g.Restore(giro);
                    Color tintaTitulo=Tono(papel,Tono(Color.Black,C(0x8e311e),oscuro),fundido);
                    Trazo(g,via,tintaTitulo,Tono(Color.Black,Color.White,oscuro),2.4f);
                }
            }
            if(final && radio<139)
            {
                for(int j=-1;j<=1;j+=2)
                    using(var b=new LinearGradientBrush(new PointF(j*(radio-19),0),new PointF(j*(radio+2),0),A(Color.White,0),Color.White))
                        g.FillRectangle(b,j==-1?-radio:radio-19,-18,19,36);
            }
            g.Restore(v);
        }

        void Credito(Graphics g,int n)
        {
            float v=Rampa(n,550,561)*Rampa(n,742,723);
            Color claridad=C(0xe8e6e6);
            Color claro=Tono(claridad,miel,v);
            Color oscuro=Tono(claridad,C(0x4e200f),v);
            Recuadro(g,new RectangleF(436,310,198,116),12,oscuro,Tono(claridad,C(0x281526),v),oscuro,2);
            Recuadro(g,new RectangleF(439,313,192,110),9,Color.Transparent,Color.Transparent,claro,1);
            Texto(g,"TEMA PRINCIPAL",443,331,184,13.5f,claro);
            Texto(g,"RECETTEAR",446,358,178,25,Tono(claridad,crema,v),1,oscuro,true);
            Relleno(g,claro,458,376,153,1);
            Texto(g,"Canta",442,389,186,14,claro,0,null,true,false);
            Texto(g,"Sora Yuizuki",443,407,184,19,Tono(claridad,crema,v));
        }
        void Abierto(Graphics g,int n)
        {
            float v=Rampa(n,741,722);
            var anterior=g.Save();
            g.TranslateTransform(297.7f-1.18f*(n-655),165.7f+.812f*(n-655));
            g.RotateTransform(-23.9f);
            Color fondo=Tono(C(0xe9e6e0),C(0xfff798),v);
            Color borde=Tono(C(0xe9e6e0),C(0xe57727),v);
            using(var pincel=new LinearGradientBrush(new Rectangle(-100,-50,200,100),Tono(C(0xe9e6e0),C(0xfffdda),v),fondo,80))
                g.FillEllipse(pincel,-89,-41.3f,178,82.6f);
            using(var pluma=new Pen(borde,3))g.DrawEllipse(pluma,-89,-41.3f,178,82.6f);
            using(var pluma=new Pen(Tono(C(0xe9e6e0),C(0xffc66b),v),1.5f))g.DrawEllipse(pluma,-86,-38,172,76);
            g.MultiplyTransform(new Matrix(1,0,-.17f,1,0,0));
            Texto(g,"Abierto",-76,0,152,42,Tono(C(0xe9e6e0),C(0x71402f),v),0,null,false,false);
            g.Restore(anterior);
        }

        void Cancion(Bitmap img,int n)
        {
            using(var g=Graphics.FromImage(img))
            {
                Calidad(g);
                float entrada=Rampa(n,551,562),salida=Rampa(n,2690,2776);
                float intensidad=entrada*(1-salida);
                Color piso=Tono(C(0xe8e8e8),C(0x190f1c),entrada);
                Color baseLuz=img.GetPixel(50,471);
                if(salida>0)piso=Tono(piso,baseLuz,Normal(salida*1.21f));
                Color bajo=Tono(piso,C(0x100913),intensidad);
                using(var b=new LinearGradientBrush(new Rectangle(0,425,640,20),A(piso,0),piso,90))
                    g.FillRectangle(b,0,427,640,17);
                using(var b=new LinearGradientBrush(new Rectangle(0,443,640,38),piso,bajo,90))
                    g.FillRectangle(b,0,444,640,36);
                using(var b=new LinearGradientBrush(new Rectangle(0,442,640,3),A(miel,0),A(miel,.85f*intensidad),0f))
                {
                    b.SetBlendTriangularShape(.5f);
                    g.FillRectangle(b,0,444,640,1);
                }
                string ayuda="";
                if(n>=744 && n<=809 || n>=1114 && n<=1126) ayuda="Botón 4 · Cambiar cámara";
                if(n>=810 && n<=857 || n>=1127 && n<=1257 || n>=2269 && n<=2533) ayuda="Botón 3 · Ver detalles";
                if(n>=937 && n<=977 || n>=1977 && n<=2027) ayuda="Esc · Saltar escena";
                if(ayuda.Length>0)
                {
                    int x=497;
                    Relleno(g,C(0x735337),x-5,450,1,24);
                    Texto(g,ayuda,x,461,137,12.5f,C(0xe8d9b9),0,null,false,false);
                }
                if(n>=1114 && n<=1120)
                {
                    int dx= n<1119?0:n==1119?-40:-120;
                    Recuadro(g,new RectangleF(53+dx,437,125,18),8,piso,piso,tinta,0);
                    Texto(g,"Volver",32+dx,461,119,16,crema);
                }
                for(int i=0;i<letra.Length;i++)
                {
                    int a=tiempos[i,0],b=tiempos[i,1];
                    if(n<a || n>b)continue;
                    float v=Rampa(n,a,a+7)*Rampa(n,b,b-(i==10?37:8));
                    bool izquierda=n>=1114 && n<=1120;
                    Texto(g,letra[i],izquierda?160:13,461,(ayuda.Length>0?466:614)-(izquierda?147:0),19.4f,
                        A(C(0xffe6ac),v),2.6f,A(C(0x431e0a),v),true,false);
                }
            }
        }


        void Dialogo(Graphics g,int x,int y,int ancho,float progreso,params string[] lineas)
        {
            Color papel=C(0xfff3c7);
            Recuadro(g,new RectangleF(x-2,y,ancho+5,83),6,C(0xfff5cd),C(0xf7ebc0),papel,0);
            for(int k=0;k<lineas.Length;k++)
                Texto(g,lineas[k],x+5,y+13+28*k,ancho-10,20.5f,Color.White,2.8f,sombra,
                    false,true,true,Normal(progreso*lineas.Length-k));
        }
        void Dia(Graphics g,float v)
        {
            Color luz=C(0xe8e5dd);
            Recuadro(g,new RectangleF(68,45,32,15),6,Tono(luz,C(0x37334b),v),
                Tono(luz,C(0x151728),v),Tono(luz,C(0xba915c),v),.9f);
            Texto(g,"Día",69,52,30,13.6f,Tono(luz,crema,v));
        }
        void Nivel(Graphics g,float v)
        {
            Color luz=C(0xe8e5dd);
            Recuadro(g,new RectangleF(53,424,105,16),7,Tono(luz,C(0x6b3a1c),v),
                Tono(luz,C(0x261e1f),v),Tono(luz,C(0xa57732),v),.9f);
            Texto(g,"Nivel mercantil",55,432,101,13.6f,Tono(luz,miel,v));
        }
        void Tienda(Graphics g,int n)
        {
            float vis=Rampa(n,742,759);
            Dia(g,vis);
            bool comida=n<1000,pared=n>=1127 && n<=1177;
            if(n<812 || n>=1120 && n<1128) Nivel(g,vis);
            if(n<810)return;
            if(comida)
            {
                int t= n==810?384:n==811?256:(int)(Rampa(n,824,839)*96);
                // La etiqueta se corre a un lado al aparecer el retrato.
                if(n>=825) Mezclar(g,cortes[810],new Rectangle(112,61,157,40),1);
                if(n>=825)
                {
                    // El retrato se funde por delante de la pregunta. Conservar
                    // la parte de la silueta que cruza el cuadro de texto.
                    var anterior=g.Save();
                    using(var p=new GraphicsPath())
                    {
                        p.AddPolygon(new[]{new Point(80,63),new Point(93,50),new Point(114,43),
                            new Point(155,40),new Point(176,50),new Point(194,62),
                            new Point(205,76),new Point(214,98),new Point(219,103),new Point(60,103)});
                        g.SetClip(p);
                        Mezclar(g,cortes[844],new Rectangle(60,40,161,63),Rampa(n,825,842));
                    }
                    g.Restore(anterior);
                    Recuadro(g,new RectangleF(57,45,48,15),6,C(0x37334b),C(0x151728),C(0xba915c),.9f);
                    Texto(g,"Día 8",57,52,48,13.6f,crema);
                }
                Recuadro(g,new RectangleF(121+t,63,145,33),3,C(0xfff5d6),C(0xffebbc),C(0x925d1e),1.5f);
                Texto(g,"¿Qué vas a poner?",125+t,80,136,16,tinta);
                if(n==810)return;
            }
            if(n>=1114 && n<=1126)
            {
                if(n<=1115)
                {
                    Recuadro(g,new RectangleF(42,105,103,44),9,C(0xfff7de),C(0xffe7b1),C(0x8e511e),1.3f);
                    Texto(g,"Abrir la tienda",45,118,97,13.6f,tinta);
                    Texto(g,"toma un turno.",45,136,97,13.6f,tinta);
                }
                if(n<=1120)
                {
                    int t=n<1119?0:n==1119?-40:-120;
                    Recuadro(g,new RectangleF(24+t,341,167,24),10,C(0xffefca),C(0xeed8aa),tinta,0);
                    Texto(g,"Abrir tienda",28+t,353,159,18.5f,Color.White,2.5f,sombra);
                }
                if(n<=1124)
                {
                    bool luz=n>=1119 && n<=1121;
                    Recuadro(g,new RectangleF(67,387,163,26),9,luz?Color.White:C(0xfff6d8),luz?crema:C(0xecd6ae),tinta,0);
                    Texto(g,"Cambiar paredes",70,400,157,18.5f,C(0xffef7c),2.5f,sombra);
                }
                return;
            }

            int dx=n==811?256:n==1127?128:0;
            string titulo=comida?"Comida":pared?"Paredes":"Pisos";
            string[] nombres=comida?
                new[]{"Nada","Manzana","Manzana +1","Cereza","Pan de nuez","Caramelo"}:
                pared?new[]{"Pared de estuco  ×2","Pared de madera","Pared estrellada","Pared tropical"}:
                new[]{"Piso de madera","Piso de baldosas","Piso de adoquines","Piso de ruinas"};
            int indice=comida ? (n>=854?3:n>=843?2:1) :
                       pared ? (n>=1162?1:0) :
                       n<=1190 ? 3 : n<1210 ? 2 : n<1231 ? 1 : n<1249 ? 0 : n<1263 ? 1 : 2;
            Recuadro(g,new RectangleF(386+dx,35,115,30),10,C(0xf7eac8),C(0xf0e3c0),miel,0);
            Texto(g,titulo,387+dx,49,112,20,Color.White,2.6f,sombra);
            for(int i=0;i<nombres.Length;i++)
            {
                bool activa=indice==i;
                int y=101+34*i;
                Recuadro(g,new RectangleF(351+dx,y-14,209,28),6,
                    activa?C(0xffedb1):C(0xf1dfb8),activa?C(0xffdb8b):C(0xead5ac),C(0xbd883d),activa?1:0);
                Texto(g,nombres[i],359+dx,y,194,18.6f,Color.White,2.6f,sombra,false,true,true);
            }
            if(dx!=0) return;

            string a,b;
            int precio,cantidad;
            if(comida)
            {
                bool manzana=indice!=3;
                a=manzana?"Agridulce, ideal para tartas y mermeladas.":"Deliciosa en tarta. Con ese tamaño tan";
                b=manzana?"O a mordiscos, claro.":"cómodo, ¿por qué no probarla al natural?";
                precio=manzana?300:900;
                cantidad=manzana?2:1;
            }
            else if(pared)
            {
                a=indice==0?"Su acabado liso se debe a las muchas capas finas de":"La madera te envuelve en su calidez. Ideal para darle";
                b=indice==0?"estuco. ¿El secreto de su éxito? Sus tonos suaves.":"un toque hogareño a tu tienda.";
                precio=indice==0?500:750;
                cantidad=indice==0?2:1;
            }
            else
            {
                a=new[]{"Cruje a cada paso, pero para muchos ahí está","Es tan fácil de limpiar que causa furor entre las","Evoca los buenos tiempos de antaño. Le da a la","Inspirado en los restos de una civilización antigua."}[indice];
                b=new[]{"el encanto.","amas de casa.","tienda un aire de negocio de toda la vida.","Tiene cierta solemnidad."}[indice];
                precio=new[]{500,750,1000,3000}[indice];
                cantidad=1;
            }
            int origen=comida && n>=841?235:69;
            int ancho=576-origen;
            Recuadro(g,new RectangleF(origen,362,ancho,80),10,C(0xffefcb),C(0xf2d9a8),C(0xd4a355),1.2f);
            Texto(g,a,origen+9,377,ancho-18,17.5f,tinta,0,null,false,true,true);
            Texto(g,b,origen+9,401,ancho-18,17.5f,tinta,0,null,false,true,true);
            Relleno(g,C(0xc79a5a),origen+8,414,ancho-16,1);
            Texto(g,"Precio base  "+precio,origen+9,428,ancho*.54f,17.2f,tinta,0,null,false,true,true);
            Texto(g,"Cantidad  "+cantidad,origen+ancho*.6f,428,ancho*.38f,17.2f,tinta,0,null,false,true,true);
        }

        void Negocio(Graphics g,int n)
        {
            bool venta=n<2404;
            if(n>=2270 && n<=2274) Mezclar(g,cortes[2275],new Rectangle(119,209,403,52),1);
            Dia(g,1);Nivel(g,1);
            Recuadro(g,new RectangleF(231,47,148,52),18,C(0x743b1e),C(0x4e2215),C(0xffc564),2);
            Texto(g,"¡OBJETIVO!",234,62,141,18.5f,C(0xffde74),1.9f,sombra);
            Texto(g,venta?"Escudo de madera":"Batata asada",235,85,139,16,Color.White);
            Recuadro(g,new RectangleF(241,160,124,28),12,C(0xffefcb),C(0xf5eabd),tinta,0);
            Texto(g,venta?"Precio base  350":"Precio base  2000",242,174,122,14.5f,tinta);
            if(n==2269)
            {
                Recuadro(g,new RectangleF(211,299,111,34),15,C(0xfff5ce),C(0xf6eac1),tinta,0);
                Texto(g,"Hombre",211,316,111,21,miel,2.7f);
                Dialogo(g,121,343,277,1,"¿Me vendes esto?");
            }
            else if(n>=2420 && n<=2449)
                Dialogo(g,123,343,280,1,"¿Me compras esto,","linda?");
            if(n>=2280 && n<=2390 || n>=2460 && n<=2529)
            {
                Recuadro(g,new RectangleF(184,246,258,31),13,C(0xfff3c7),C(0xf9ebbf),tinta,0);
                Texto(g,venta?"¿Cuánto le cobro?":"¿Cuánto le ofrezco?",187,261,251,21,
                    venta?Color.White:C(0xfff373),2.5f,sombra);
                Recuadro(g,new RectangleF(280,338,125,24),10,C(0xfff2c9),C(0xf3e7bf),tinta,0);
                Texto(g,"del precio base",282,350,121,16.5f,Color.White,2.3f,sombra);
                if(n>=2361 && n<=2390 || n>=2505)
                {
                    bool flash=n>=2524;
                    Recuadro(g,new RectangleF(247,371,129,30),14,flash?Color.White:C(0xfff9e8),flash?crema:C(0xffedc4),tinta,0);
                    Texto(g,"Aceptar",248,385,128,21,Color.White,2.6f,flash?C(0x937144):sombra);
                    if(n<=2525)
                    {
                        Recuadro(g,new RectangleF(235,418,153,26),11,C(0xe8d2a6),C(0xd2b180),tinta,0);
                        Texto(g,"Volver a empezar",237,431,149,18.2f,crema,2.2f,sombra);
                    }
                }
            }
        }


        // En este fundido el jefe salta por detrás del menú. Aplicar sólo la
        // diferencia de los rótulos permite conservar el movimiento del salto.
        void Rey(Graphics g)
        {
            Banda(g,195,59,134,1,true);
            Texto(g,"Limo coronado",145,213,350,26,crema,2,sombra,true);
            Texto(g,"El rey de los limos",153,241,334,17,miel,1,sombra,true,false);
        }
        void Salto(Bitmap img,int n)
        {
            float f=Normal((2550-n)/19.5f);
            if(f>0)
            {
                Diferencia(img,new Rectangle(62,41,45,24),f);
                Diferencia(img,new Rectangle(225,38,164,152),f);
                Diferencia(img,new Rectangle(43,423,120,19),f);
            }
            using(var g=Graphics.FromImage(img))
            {
                Calidad(g);
                if(n>=2537 && n<=2549)
                {
                    var r=new Rectangle(119,342,293,33);
                    Mezclar(g,cortes[2557],r,1);
                    Relleno(g,A(C(0xfcedbf),f),r.X,r.Y,r.Width,r.Height);
                    Texto(g,"Me parece bien ese precio.",126,357,263,20,A(Color.White,f),2.4f,A(sombra,f),false,true,true);
                }
                if(n>=2536)
                {
                    float o=Rampa(n,2537,2543);
                    if(o>=1) Rey(g);
                    else if(o>0) using(var rotulo=new Bitmap(640,480,PixelFormat.Format32bppArgb))
                    {
                        using(var h=Graphics.FromImage(rotulo)) { Calidad(h); Rey(h); }
                        Mezclar(g,rotulo,new Rectangle(70,191,500,67),o);
                    }
                }
            }
        }
        void Diferencia(Bitmap img,Rectangle r,float fraccion)
        {
            int factor=(int)(fraccion*256),largo=r.Width*4;
            Bitmap otra=cortes[2533],baseEn=cortes[2454];
            var p=img.LockBits(r,ImageLockMode.ReadWrite,PixelFormat.Format32bppRgb);
            var a=baseEn.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            var b=otra.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
            try
            {
                byte[] fila=new byte[largo],antes=new byte[largo],despues=new byte[largo];
                for(int y=0;y<r.Height;y++)
                {
                    IntPtr destino=IntPtr.Add(p.Scan0,y*p.Stride);
                    Marshal.Copy(destino,fila,0,largo);
                    Marshal.Copy(IntPtr.Add(a.Scan0,y*a.Stride),antes,0,largo);
                    Marshal.Copy(IntPtr.Add(b.Scan0,y*b.Stride),despues,0,largo);
                    for(int k=0;k<largo;k++)
                        fila[k]=(byte)Math.Max(0,Math.Min(255,fila[k]+(((despues[k]-antes[k])*factor+128)>>8)));
                    Marshal.Copy(fila,0,destino,largo);
                }
            }
            finally { otra.UnlockBits(b);baseEn.UnlockBits(a);img.UnlockBits(p); }
        }
        void Recortar(Graphics g,int x,int y,int w,int h,int x0,int y0)
        {
            g.DrawImage(recibo,new Rectangle(x,y,w,h),x0,y0,w,h,GraphicsUnit.Pixel);
        }
        void Pago(Bitmap img,int n)
        {
            float blanco=Rampa(n,2626,2639);
            using(Bitmap capa=Copia(img))
            using(var g=Graphics.FromImage(img))
            {
                Calidad(g);
                if(n>=2613 && n<=2615)
                {
                    // El sello se agranda antes de caer sobre el papel.
                    // Quitar su versión anterior también fuera del recibo.
                    Mezclar(g,cortes[2612],new Rectangle(0,0,490,445),1);
                }
                if(n>=2616)
                {
                    Mezclar(g,cortes[2610],new Rectangle(77,382,88,22),1);
                    Relleno(g,A(Color.White,blanco),77,382,88,22);
                }
                Recortar(g,0,80,635,312,0,0);
                Recortar(g,37,144,285,32,0,320);
                Recortar(g,351,144,236,32,310,320);
                Recortar(g,288,215,40,49,0,475);
                Recortar(g,328,215,40,49,80,475);
                Recortar(g,368,215,40,49,40,475);
                Recortar(g,405,215,40,49,40,475);
                Recortar(g,442,215,40,49,40,475);
                Recortar(g,479,215,40,49,40,475);
                Recortar(g,519,215,46,49,480,475);
                Recortar(g,319,294,293,84,0,525);
                if(n>=2613)
                {
                    float tam=1+Rampa(n,2616,2612)*1.42f;
                    var estado=g.Save();
                    g.TranslateTransform(149,243);
                    g.ScaleTransform(tam,tam);
                    using(var efecto=new ImageAttributes())
                    {
                        var mat=new ColorMatrix();
                        mat.Matrix33=Rampa(n,2612,2616)*.94f;
                        efecto.SetColorMatrix(mat);
                        g.DrawImage(recibo,new Rectangle(-140,-160,280,320),640,0,280,320,GraphicsUnit.Pixel,efecto);
                    }
                    g.Restore(estado);
                }
                if(blanco>0) Relleno(g,A(Color.White,blanco),9,89,615,294);
                g.Flush();
                if(n>=2613)
                {
                    // Recuperar el confeti de colores que pasa por delante.
                    Colorido(img,capa,n<2616?new Rectangle(0,0,625,431):new Rectangle(9,89,615,294),blanco);
                }
                else Colorido(img,capa,new Rectangle(9,89,615,294),0);
            }
        }
        static void Colorido(Bitmap img,Bitmap copia,Rectangle r,float blanco)
        {
            BitmapData destino=img.LockBits(r,ImageLockMode.ReadWrite,PixelFormat.Format32bppRgb);
            try
            {
                BitmapData fuente=copia.LockBits(r,ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
                try
                {
                    int largo=r.Width*4;
                    byte[] pix=new byte[largo],basePix=new byte[largo];
                    int limite=(int)(169*(1-blanco));
                    for(int y=0;y<r.Height;y++)
                    {
                        IntPtr fila=IntPtr.Add(destino.Scan0,y*destino.Stride);
                        Marshal.Copy(IntPtr.Add(fuente.Scan0,y*fuente.Stride),pix,0,largo);
                        Marshal.Copy(fila,basePix,0,largo);
                        for(int x=0;x<largo;x+=4)
                        {
                            int b=pix[x],v=pix[x+1],rojo=pix[x+2];
                            int alto=Math.Max(b,Math.Max(rojo,v)),bajo=Math.Min(b,Math.Min(rojo,v));
                            if(alto-bajo<limite || alto<198 || (rojo==alto && Math.Abs(v-b)<limite/3)) continue;
                            basePix[x]=pix[x];basePix[x+1]=pix[x+1];basePix[x+2]=pix[x+2];
                        }
                        Marshal.Copy(basePix,0,fila,largo);
                    }
                }
                finally { copia.UnlockBits(fuente); }
            }
            finally { img.UnlockBits(destino); }
        }
    }
}
