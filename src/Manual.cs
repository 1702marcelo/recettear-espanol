using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;

namespace RecettearES
{
    internal static class Manual
    {
        // Se mantienen los nombres de archivo que entiende la edición de Steam.
        internal static readonly string[] Capitulos={"welcome","cotrol","story","nagare","shop","town","dungeon","install","suport"};
        internal static string Archivo(string capitulo){return "manual/data/"+capitulo+".htm";}
        static readonly UTF8Encoding utf=new UTF8Encoding(false,true);
        static string Imagen(string base64,string descripcion,string clase)
        {
            return "<img "+clase+"src=\"data:image/jpeg;base64,"+base64+"\" alt=\""+descripcion+"\">";
        }
        static string Foto(string texto,string clave,string descripcion,Dictionary<string,string> fotos)
        {
            string figura="<figure>"+Imagen(fotos[clave],descripcion,"")+"</figure>";
            return texto.Replace("<!--foto-"+clave+"-->",figura);
        }
        static string Lectura(string ruta)
        {
            if(!File.Exists(ruta) || new FileInfo(ruta).Length>1024*1024)return null;
            return Convert.ToBase64String(File.ReadAllBytes(ruta));
        }
        static string Portada(string ruta)
        {
            if(!File.Exists(ruta) || new FileInfo(ruta).Length>1024*1024)return "";
            using(var imagen=new Bitmap(ruta))
            using(var parte=new Bitmap(480,425,PixelFormat.Format24bppRgb))
            using(var ms=new MemoryStream())
            {
                if(imagen.Width!=480 || imagen.Height!=678)return "";
                using(var g=Graphics.FromImage(parte))g.DrawImageUnscaled(imagen,0,0);
                parte.Save(ms,ImageFormat.Jpeg);
                return "<div class=\"portada\">"+Imagen(Convert.ToBase64String(ms.ToArray()),
                    "Tear, con gafas y alas de hada, y Recette, con su bolso de tendera.","")+"</div>";
            }
        }
        internal static void Crear(string raiz,string juego,string destino,Dictionary<string,string> fotos)
        {
            string texto=File.ReadAllText(Path.Combine(raiz,"Manual.html"),utf);
            string arte=Path.Combine(juego,"manual","data","image");
            texto=texto.Replace("<!--portada-->",Portada(Path.Combine(arte,"title.jpg")));
            foreach(string persona in new[]{"recette","tear"})
            {
                string foto=Lectura(Path.Combine(arte,persona+"_1.jpg"));
                string alt=persona=="tear"?"Tear, con su cuaderno de cuentas.":"Recette, con un delantal verde y un lazo rojo.";
                texto=texto.Replace("<!--retrato-"+persona+"-->",foto==null?"":Imagen(foto,alt,"class=\"retrato\" "));
            }
            texto=Foto(texto,"tienda","La tienda vista desde arriba. Hay mesas junto a la ventana y en el centro, y un mostrador con una caja registradora en primer plano.",fotos);
            texto=Foto(texto,"objetos","En la categoría Comida, Recette elige una manzana. Tiene dos y el precio base de cada una es de 300 pix.",fotos);
            texto=Foto(texto,"paredes","El menú de paredes ofrece estuco, madera y diseños con estrellas o motivos tropicales.",fotos);
            texto=Foto(texto,"venta","Un cliente quiere un escudo de madera. El precio propuesto empieza en 350 pix, el 100 % del precio base.",fotos);
            texto=Foto(texto,"recibo","La Financiera Terme sella el recibo de la primera cuota de 10 000 pix. ¡Pagado!",fotos);
            texto=Foto(texto,"plaza","La arquera Tielle junto a la fuente. Al fondo se ven los arcos de entrada a la ciudad.",fotos);
            texto=Foto(texto,"mazmorra","Louie blande su espada entre las piedras mágicas de colores. Detrás de él vienen Recette y Tear.",fotos);
            string carpeta=Path.Combine(destino,"manual");
            Directory.CreateDirectory(Path.Combine(carpeta,"data"));
            File.WriteAllText(Path.Combine(carpeta,"manual.htm"),texto,utf);
            string principio=texto.Substring(0,texto.IndexOf("<body>",StringComparison.Ordinal));
            foreach(string id in Capitulos)
            {
                int a=texto.IndexOf("<section id=\""+id+"\"",StringComparison.Ordinal);
                int b=texto.IndexOf("</section>",a,StringComparison.Ordinal)+"</section>".Length;
                string seccion=texto.Substring(a,b-a).Replace("href=\"#","href=\"../manual.htm#");
                string titulo=seccion.Split(new[]{"<h2 id=\"t-"+id+"\">","</h2>"},StringSplitOptions.None)[1];
                string pagina=principio.Replace("Manual de la tienda</title>",titulo+"</title>")+
                    "<body><header><div><p class=\"logo\">RECETTEAR</p><h1>Manual de la tienda</h1>"+
                    "<a href=\"../manual.htm#indice\">Índice completo</a></div></header><main>"+
                    seccion+"</main></body></html>\n";
                File.WriteAllText(Path.Combine(destino,Archivo(id)),pagina,utf);
            }
        }
    }
}
