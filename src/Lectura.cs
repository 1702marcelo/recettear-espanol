using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace RecettearES
{
    // Documentos opcionales. Se obtienen del paquete traducido y del texto del parche.
    // No se interactúa con el proceso del juego ni se leen partidas.
    internal sealed class Lectura
    {
        static readonly Encoding utf=new UTF8Encoding(false,true);
        static readonly Encoding octeto=Encoding.GetEncoding(28591);
        static readonly Encoding japones=Encoding.GetEncoding(932);
        readonly Dictionary<string,byte[]> textos;
        readonly string raiz,juego;
        readonly string cabecera;
        const string fin="</main><footer>Recettear en español · Edición de lectura · Traducido por Tacamine · Traducción no oficial. "+
            "<a href=\"#inicio\">Volver al principio</a></footer></body></html>\n";

        Lectura(string juego,string raiz)
        {
            this.raiz=raiz;
            this.juego=juego;
            textos=Edicion.TextosInstalados(juego);
            string baseManual=File.ReadAllText(Path.Combine(raiz,"Manual.html"),utf);
            cabecera=baseManual.Substring(0,baseManual.IndexOf("</style>",StringComparison.Ordinal))+@"
article {padding:.3rem 0 1.3rem; border-bottom:1px dotted var(--borde);}
article:last-child {border:0;}
summary {cursor:pointer; font-weight:bold; color:var(--enlace);}
details {padding:.4rem 0;}
p.voz { margin:.85rem 0; }
p.voz strong { display:block; color:var(--enlace); }
dl.datos { font-variant-numeric:tabular-nums; display:grid; gap:.45rem 1.2rem; grid-template-columns: minmax(8rem,12rem) 1fr; }
.datos dd{margin:0;}
@media(max-width:40rem){dl.datos{display:block;} .datos dd{margin-bottom:.5em;}}
header ul {list-style:none; padding:0; display:flex; gap:.3rem 1.3rem; flex-wrap:wrap;}
header li {margin:0; padding:0;}
.listas {display:grid; grid-template-columns:repeat(auto-fit,minmax(min(100%,19rem),1fr)); column-gap:1.8rem; max-width:none; padding:0 0 0 1.4rem;}
.pausa {font-style:italic;}
h2:target, h3:target, h4:target {background:var(--nota); outline:.15rem solid var(--titulo); outline-offset:.3rem;}
@media print { header nav,.regreso,.saltar {display:none;} h2,h3,h4 {break-after:avoid;} p {break-inside:avoid;} }
</style>
</head>
<body id=""inicio"">
<a class=""saltar"" href=""#indice"">Ir al índice</a>
<header><div><p class=""logo"">RECETTEAR</p>";
        }

        static string E(string dato)
        {
            return dato.Replace("&","&amp;").Replace("<","&lt;").Replace(">","&gt;").Replace("\"","&quot;");
        }
        static string L(string ancla,string texto)
        {
            return "<a href=\"#"+ancla+"\">"+E(texto)+"</a>";
        }
        static string Vocal(string linea)
        {
            string s=Fuente.Decodificar(linea.Replace("<BR>"," ").Replace("<KEY>","").Replace("<W>","").Replace("<C>"," ").Trim());
            if(Regex.IsMatch(s,@"^[. ]+$"))return "(Silencio)";
            if(s=="?")return "(Desconcierto)";
            return s;
        }
        static void Habla(StringBuilder b,string nombre,string texto)
        {
            b.Append("<p class=\"voz\"><strong>"+E(nombre)+"</strong> "+E(texto)+"</p>\n");
        }
        static void H2(StringBuilder b,string id,string titulo)
        {
            b.Append("<section><h2 id=\""+id+"\">"+E(titulo)+"</h2>\n");
        }
        static void H3(StringBuilder b,string id,string titulo)
        {
            b.Append("<article><h3 id=\""+id+"\">"+E(titulo)+"</h3>\n");
        }
        static void Regreso(StringBuilder b,string id)
        {
            b.Append("<p class=\"volver regreso\">"+L(id,"Volver a la sección")+" · "+L("indice","Índice general")+"</p></article>\n");
        }
        string[] Lineas(string nombre)
        {
            return octeto.GetString(textos[nombre]).Split(new[]{"\r\n"},StringSplitOptions.RemoveEmptyEntries);
        }
        StringBuilder Inicio(string titulo,string intro)
        {
            var b=new StringBuilder(cabecera.Replace("Manual de la tienda</title>",E(titulo)+"</title>"));
            b.Append("<h1>"+E(titulo)+"</h1><nav aria-label=\"Documentos de lectura\"><ul>");
            foreach(string par in new[]{"Manual|Manual de la tienda","Catalogo|Catálogo y fusiones","Tienda|Clases, habilidades y regateo","Escenas|Escenas y personajes"})
            {
                string[] a=par.Split('|');
                b.Append("<li>"+(titulo==a[1]?"<strong aria-current=\"page\">"+a[1]+"</strong>":"<a href=\""+a[0]+".html\">"+a[1]+"</a>")+"</li>");
            }
            b.Append("</ul></nav></div></header>\n<main><nav aria-labelledby=\"indice\" class=\"indice\"><h2 id=\"indice\">Índice</h2>");
            b.Append("<p>"+intro+"</p><p>Con un lector de pantalla, recorre los títulos de nivel 2 para elegir un grupo y los de nivel 3 para elegir una entrada. También puedes buscar palabras con <kbd>Ctrl</kbd> y <kbd>F</kbd> en el navegador.</p><ol>\n");
            return b;
        }
        static void Entrada(StringBuilder b,string id,string nombre)
        {
            b.Append("<li>"+L(id,nombre)+"</li>\n");
        }
        static readonly Dictionary<int,string> personajes=new Dictionary<int,string>{
            {1,"Recette"},{2,"Tear"},{3,"Louie"},{4,"Charme"},{5,"Caillou"},{6,"Tielle"},{7,"Elan"},
            {8,"Nagi"},{9,"Griff"},{10,"Arma"},{11,"Jefe del Gremio de Mercaderes"},{13,"Señora"},
            {14,"Hombre"},{16,"Niño"},{17,"Niña"},{18,"Euria"},{19,"Alouette"},{20,"Prime"},
            {22,"Anciano"},{25,"Papá de Recette"},{26,"Padre de Alouette"},{27,"Avare"}};
        static string Voz(string escena,int linea,int figura,int actor)
        {
            // Algunas voces sin nombre se identifican por el retrato o la
            // situación. También hay voces que comparten un mismo retrato.
            if(escena=="12_17")
            {
                if(linea<=4 || linea==9)return "Alouette";
                if(linea==19 || linea==20)return "Prime";
            }
            if(escena=="17_33" && (linea==3 || linea==5 || linea==10))return "Perro";
            if(escena=="17_34" && linea==12)return "Presentador";
            if(actor!=0)return personajes[actor];
            switch(escena)
            {
                case "0_3":return figura==3?"Prime":"Alouette";
                case "2_2":return "Voz en la puerta";
                case "2_8":return "Joven espadachín";
                case "3_1":return figura==0?"Tear":"Voz desconocida";
                case "3_2":return "Recette";
                case "3_6":case "4_2":case "4_4":return "Niña elfa";
                case "5_1":case "5_6":case "5_7":return "Joven mago";
                case "6_1":return figura==5?"Tabernero":"Elan";
                case "6_4":return figura==6?"Niños":"Elan";
                case "7_2":case "7_3":return "Desconocido";
                case "8_1":case "8_2":case "8_3":return "Mujer extraviada";
                case "9_1":case "9_2":return "Muchacha silenciosa";
                case "10_1":case "10_2":return figura==3?"Hada de la visitante":"Visitante";
                case "11_1":return "Vendedora de cuadros";
                case "12_6":return "Voz familiar";
                case "12_11":return "Monstruo";
                case "14_6":return "Voz en la oscuridad";
                case "15_4":return figura==8?"Esposa del jefe":"Jefe del gremio";
                case "17_46":return "Voz de un anciano";
                default:return "Voz";
            }
        }

        IEnumerable<string[]> Carteles(string hoja)
        {
            string id=null;
            foreach(var l in File.ReadLines(Path.Combine(raiz,"rotulos",hoja+".txt"),utf))
            {
                if(l.StartsWith("@ ",StringComparison.Ordinal))id=l.Substring(2).Trim().Replace("ivent/","");
                if(!l.StartsWith("t ",StringComparison.Ordinal))continue;
                string[] a=l.Split(new[]{' '},8,StringSplitOptions.RemoveEmptyEntries);
                yield return new[]{id,a[5],a[7].Replace('|',' ')};
            }
        }
        static void Rotulo(StringBuilder b,string s)
        {
            b.Append("<p class=\"relato\"><em>"+E(s)+"</em></p>\n");
        }
        void Intertitulos(StringBuilder b,string escena,Dictionary<string,string> r)
        {
            switch(escena)
            {
                case "2_1":Rotulo(b,r["fairymeets"]);Rotulo(b,r["howto"]+" "+r["recetter"]);break;
                case "1_8":Rotulo(b,r["kousite"]);Rotulo(b,r["jibunga"]+" "+r["hajimari"]);break;
                case "2_3":Rotulo(b,r["totuzen"]+" "+r["nichijou"]);break;
                case "12_1":
                    Rotulo(b,r["kitanokuni01"]+" "+r["kitanokuni02"]+" "+r["kitanokuni03"]);
                    Rotulo(b,r["kitanokuni03_2"]);Rotulo(b,r["kitanokuni04"]);break;
                case "12_15":
                    Rotulo(b,r["gorem_serif01"]+" "+r["gorem_serif02"]+" "+r["gorem_serif03"]);
                    Rotulo(b,r["gorem_serif04"]);break;
                case "1_20":
                    Rotulo(b,r["owari"]);
                    b.Append("<h4>Tema de los créditos</h4><p class=\"relato\">");
                    foreach(int i in new[]{1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,8,9,10,19})
                    {
                        b.Append(E(r["ed_kasi"+i.ToString("00",CultureInfo.InvariantCulture)])+"<br>\n");
                    }
                    b.Append("</p>\n");break;
                case "1_21":case "12_20":Rotulo(b,r["tuduku"]);break;
            }
        }

        string Escenas()
        {
            var b=Inicio("Escenas y personajes","<strong>Esta lectura revela el argumento y los finales.</strong> Hay 212 escenas con diálogo y tres secuencias narradas en rótulos, agrupadas por tema. Los títulos y algunas atribuciones de voz se añadieron como guía. Se incluyen situaciones alternativas que no ocurren juntas en una misma partida.");
            var guion=new StringBuilder();
            var r=new Dictionary<string,string>();
            foreach(string hoja in new[]{"10","14"})
            foreach(var c in Carteles(hoja))
                r[c[0]]=r.ContainsKey(c[0])?r[c[0]]+" · "+c[2]:c[2];
            var vistos=new HashSet<string>();
            int grupo=0,total=0;
            string id=null;
            string[] mapa=File.ReadAllLines(Path.Combine(raiz,"Escenas.txt"),utf);
            for(int i=0;i<mapa.Length;++i)
            {
                string linea=mapa[i];
                if(linea.Length==0)continue;
                if(linea[0]=='#')
                {
                    if(grupo>0)guion.Append("</section>\n");
                    id="grupo"+(++grupo);
                    Entrada(b,id,linea.Substring(1));
                    H2(guion,id,linea.Substring(1));
                    guion.Append("<ol class=\"listas\">");
                    for(int j=i+1;j<mapa.Length && !mapa[j].StartsWith("#",StringComparison.Ordinal);j++)
                    {
                        if(mapa[j].Length==0)continue;
                        int pos=mapa[j].IndexOf(' ');
                        Entrada(guion,"s"+mapa[j].Substring(0,pos),mapa[j].Substring(pos+1));
                    }
                    guion.Append("</ol>");continue;
                }
                int corte=linea.IndexOf(' ');
                string escena=linea.Substring(0,corte),titulo=linea.Substring(corte+1);
                if(!vistos.Add(escena))throw new InvalidDataException("Hay una escena repetida.");
                H3(guion,"s"+escena,titulo);
                if(escena=="2_1" || escena=="12_1" || escena=="12_15")
                {
                    Intertitulos(guion,escena,r);
                    Regreso(guion,id);continue;
                }
                int numero=0;
                foreach(string orden in Lineas("iv/iv"+escena+".ivt"))
                {
                    if(!orden.StartsWith("msg:",StringComparison.Ordinal))continue;
                    string[] campos=orden.Split(new[]{':'},4);
                    string voz=Voz(escena,++numero,int.Parse(campos[1]),int.Parse(campos[2]));
                    Habla(guion,voz,Vocal(campos[3]));
                    if(escena=="0_8" && numero==19)Rotulo(guion,"Última hora. "+r["news_messe"]+".");
                }
                if(numero==0)throw new InvalidDataException("Faltan las intervenciones de "+titulo+".");
                Intertitulos(guion,escena,r);
                total+=numero;
                Regreso(guion,id);
            }
            if(vistos.Count!=215 || total!=3986)throw new InvalidDataException("El guion de escenas está incompleto.");
            return b.Append("</ol></nav>\n").Append(guion).Append("</section>\n").Append(fin).ToString();
        }



        static string Pedido(string s,int caso)
        {
            // Las variables del mostrador se leen como ejemplos concretos.
            bool plural=s.Contains("<D1>") || caso==16;
            return Vocal(s).Replace("<D1>","3").Replace("<S>",plural?"libros":"un libro")
                .Replace("<DA>","Mañana").Replace("<I>","Pan de nuez").Replace("<Y>","500");
        }
        void Guias(StringBuilder b,StringBuilder t)
        {
            Entrada(b,"aventureros","Cómo controlar a cada aventurero");
            H2(t,"aventureros","Cómo controlar a cada aventurero");
            t.Append("<p>Con el teclado predeterminado, el botón 1 es <kbd>Z</kbd>, el 2 es <kbd>X</kbd> y el 3 es <kbd>C</kbd>. PV significa puntos de vida y PH, puntos de habilidad.</p><ul class=\"listas\">");
            for(int k=3;k<=10;k++)Entrada(t,"aventurero"+k,personajes[k]);
            t.Append("</ul>");
            int i=2,habilidades=0;
            foreach(string[] c in Carteles("07"))
            {
                switch(c[1])
                {
                    case "ficha":
                        if(i>2)Regreso(t,"aventureros");
                        H3(t,"aventurero"+(++i),c[2]);break;
                    case "hab":case "tag":
                        t.Append("<h4>"+E(c[2])+"</h4>");if(c[1]=="hab")habilidades++;break;
                    case "notahab":case "accionficha":t.Append("<p>"+E(c[2])+"</p>");break;
                }
            }
            Regreso(t,"aventureros");t.Append("</section>\n");
            if(i!=10 || habilidades!=25)throw new InvalidDataException("Faltan indicaciones para los aventureros.");
            Entrada(b,"avisos","Noticias y efectos de las mazmorras");
            H2(t,"avisos","Noticias y efectos de las mazmorras");
            H3(t,"prensa","Boletines de la ciudad");
            t.Append("<p>El precio y la popularidad de ciertos artículos pueden cambiar durante la partida. Cuando el boletín menciona un artículo variable, aquí aparece su función entre paréntesis.</p><ul>");
            int noticias=0,pisos=0;
            foreach(string l in Lineas("data/news.txt"))
            {
                if(l.IndexOf(',')==l.LastIndexOf(','))continue;
                string s=Vocal(l.Substring(l.LastIndexOf(',')+1)).Replace("<I>","(artículo del día)");
                t.Append("<li>"+E(s)+"</li>\n");noticias++;
            }
            t.Append("</ul></article>");H3(t,"pisos","Avisos al entrar en un piso");t.Append("<ul>");
            foreach(string l in Lineas("data/snews.txt"))
            {
                if(!Regex.IsMatch(l,@"^\d+:"))continue;
                t.Append("<li>"+E(Vocal(l.Substring(l.IndexOf(':')+1)))+"</li>\n");pisos++;
            }
            t.Append("</ul>");Regreso(t,"avisos");t.Append("</section>\n");
            if(noticias!=80 || pisos!=25)throw new InvalidDataException("Faltan avisos en el documento de lectura.");
        }
        string Tienda()
        {
            var b=Inicio("Clases, habilidades y regateo","Aquí encontrarás las lecciones de Tear, las fichas de los aventureros, los boletines de la ciudad y las frases del mostrador. Las respuestas dependen de lo que hagas en la partida. Los nombres, cantidades, fechas y precios variables se ilustran con ejemplos. Algunas frases quedan en reserva.");
            var t=new StringBuilder();
            Entrada(b,"clases","Aprender con Tear");
            H2(t,"clases","Aprender con Tear");
            int lecciones=0,mensajes=0;
            string[] clases={"Cómo vender","Cómo comprar","Cómo recomendar un artículo"};
            for(int i=1;i<=3;i++)
            {
                H3(t,"clase"+i,clases[i-1]);
                bool alternativas=false;
                foreach(string linea in Lineas("data/tuto"+i+".txt"))
                {
                    Match m=Regex.Match(linea,@"^\d+,CHR([01]),\d+,(.*)$");
                    if(m.Success)
                    {
                        Habla(t,m.Groups[1].Value=="0"?"Recette":"Tear",Vocal(m.Groups[2].Value));
                        lecciones++;
                    }
                    else if(Regex.IsMatch(linea,@"^-[234],"))
                    {
                        if(!alternativas)t.Append("<h4>Posibles respuestas al terminar la práctica</h4>");
                        alternativas=true;
                        Habla(t,"Tear",Vocal(linea.Substring(3)));lecciones++;
                    }
                }
                Regreso(t,"clases");
            }
            t.Append("</section>\n");
            Guias(b,t);
            string[] compras={"Al ofrecer un objeto","Al pedir un objeto","Al aceptar una recomendación","Para pedir una oferta mayor","Para pedir una rebaja","Al aceptar el precio de compra","Al rechazar un precio alto","Al rechazar una oferta baja","Cuando la recomendación no sirve","Cuando falta un artículo","Al marcharse sin comprar","Al marcharse sin vender","Cuando busca una clase de objeto","Al aceptar el precio de venta","En la práctica de compra","Al hacer un encargo","Al recoger el pedido","Si se rechaza el encargo","Si pasa el plazo","Con poco dinero"};
            string[] mostrador={"Al dar la bienvenida","Al recomendar un objeto","Si el objeto no está disponible","Cuando se marcha un cliente","Al fallar una negociación","Al cerrar una venta","Al cerrar una compra","Después de comprar","Después de vender","Al fijar el precio de venta","Al fijar el precio de compra","Al aceptar un encargo","Al rechazar un encargo","Decidir sobre un pedido","Después de rechazar un pedido"};
            foreach(string par in new[]{"recette|Recette","tear|Tear","f1|Niña","f3|Señora","m2|Hombre","m4|Anciano","guild_m|Jefe del Gremio de Mercaderes","lui|Louie","charme|Charme","caillou|Caillou","tiel|Tielle","eran|Elan","nagi|Nagi","grif|Griff","aruma|Arma","aluet|Alouette","prim|Prime","euria|Euria"})
            {
                string k=par.Split('|')[0],persona=par.Split('|')[1];
                Entrada(b,k,persona);H2(t,k,persona);
                var grupos=new SortedDictionary<int,List<string>>();
                foreach(string linea in Lineas("kyaku/"+k+".txt"))
                {
                    if(!linea.StartsWith("msg",StringComparison.Ordinal))continue;
                    string[] datos=linea.Split(new[]{':'},4);
                    int caso=int.Parse(datos[0].Substring(3));
                    // Variantes agrupadas según el sentido de la respuesta.
                    if(k=="prim" && caso==9 && datos[2]=="s00")caso=11;
                    if(!grupos.ContainsKey(caso))grupos.Add(caso,new List<string>());
                    grupos[caso].Add(Pedido(datos[3],caso));
                    mensajes++;
                }
                foreach(var grupo in grupos)
                {
                    int caso=grupo.Key;
                    string subtitulo=k=="recette"?mostrador[caso]:compras[caso];
                    if(k=="tear" && caso==15)subtitulo="En la práctica de venta";
                    H3(t,k+caso,subtitulo);
                    t.Append("<ul>");
                    foreach(string frase in grupo.Value)t.Append("<li>"+E(frase)+"</li>\n");
                    t.Append("</ul></article>\n");
                }
                t.Append("<p class=\"volver\">"+L("indice","Volver al índice")+"</p></section>\n");
            }
            if(lecciones!=181 || mensajes!=1228)throw new InvalidDataException("No se pudieron leer todos los diálogos de la tienda.");
            return b.Append("</ol></nav>\n").Append(t).Append(fin).ToString();
        }



        sealed class Objeto
        {
            internal string codigo,nombre,detalle,rasgos,equipo;
            internal int precio;
            internal int[] efectos;
            internal int rango;
            internal List<string> receta=new List<string>();
            internal List<string> usos=new List<string>();
            internal int Tipo { get{return int.Parse(codigo.Substring(0,2),CultureInfo.InvariantCulture);} }
            internal string Id { get{return "o"+codigo;} }
            internal string Enlace { get{return L(Id,nombre);} }
        }
        static string Japones(string cadena)
        {
            // Algunos identificadores que usa el motor son claves japonesas.
            return japones.GetString(octeto.GetBytes(cadena)).Trim();
        }
        static readonly string[] etiquetas={
            "調度|Decoración","服飾|Ropa","アク|Accesorio","貴金|Metal precioso","金属|Metal","フル|Fruta",
            "夕飯|Cena","甘い|Dulce","派手|Vistoso","地味|Sencillo","珍品|Rareza","防寒|Abrigo","食品|Comida",
            "聖属|Sagrado","魔属|Siniestro"};
        static string Rasgos(string celda)
        {
            string s=Japones(celda);
            var lista=new List<string>();
            foreach(string par in etiquetas)
            {
                string[] a=par.Split('|');
                if(s.Contains(a[0]))lista.Add(a[1]);
            }
            return string.Join(", ",lista);
        }
        static string Equipo(int tipo,string celda)
        {
            if(tipo<8)return personajes[tipo+3];
            string s=Japones(celda);
            if(s=="全")return "Todos los aventureros";
            var lista=new List<string>();
            foreach(char c in s)
            {
                int j="リシカテエナグア".IndexOf(c);
                if(j<0)throw new InvalidDataException("No se reconoce una clase de equipamiento.");
                lista.Add(personajes[j+3]);
            }
            return string.Join(", ",lista);
        }
        static string Efectos(Objeto o)
        {
            if(o.Tipo>24 && o.Tipo!=40)return "";
            string[] nombres=o.Tipo==40?new[]{"Puntos de vida","Puntos de habilidad"}:
                new[]{"Ataque","Defensa","Magia","Defensa mágica"};
            var lista=new List<string>();
            for(int j=0;j<nombres.Length;j++)
            {
                int valor=o.efectos[j];
                if(valor!=0)lista.Add(nombres[j]+(valor>0?" +":" ")+valor.ToString(CultureInfo.InvariantCulture));
            }
            return string.Join(". ",lista);
        }
        static void Dato(StringBuilder b,string etiqueta,string contenido)
        {
            if(contenido.Length!=0)b.Append("<dt>"+etiqueta+"</dt><dd>"+contenido+"</dd>\n");
        }
        string Catalogo()
        {
            var b=Inicio("Catálogo y fusiones","Los 538 objetos identificados y las 101 recetas de fusión de esta edición. Cada ficha muestra el precio base en pix, antes del regateo o de cambios del mercado. Los ingredientes y los resultados son enlaces. En 89 fichas puedes abrir una descripción ampliada. Usa <kbd>Alt</kbd> y la flecha izquierda para volver después de seguir uno.");
            var t=new StringBuilder();
            var objetos=new List<Objeto>();
            var porNombre=new Dictionary<string,Objeto>(StringComparer.Ordinal);
            var porId=new Dictionary<string,Objeto>(StringComparer.Ordinal);
            var grupos=new Dictionary<int,string>();
            string grupo="";
            foreach(string s in Lineas("data/item.txt"))
            {
                if(s[0]==':')
                {
                    grupo=Fuente.Decodificar(s.Substring(1).Split('#')[0]);continue;
                }
                if(!Regex.IsMatch(s,@"^[0-9]{4}:") || s.Substring(2,2)=="00")continue;
                string[] partes=s.Substring(5).Split('#');
                var o=new Objeto();
                o.codigo=s.Substring(0,4);
                o.nombre=Fuente.Decodificar(partes[1].Split('+')[0]);
                o.precio=int.Parse(partes[2],CultureInfo.InvariantCulture);
                o.detalle=Fuente.Decodificar(string.Join(" ",partes,10,partes.Length-10).Trim());
                o.efectos=new int[4];
                for(int i=0;i<4;i++)o.efectos[i]=int.Parse(partes[i+3],CultureInfo.InvariantCulture);
                o.rasgos=Rasgos(partes[7]);
                o.equipo=Equipo(o.Tipo,partes[9]);
                grupos[o.Tipo]=grupo;
                objetos.Add(o);porId.Add(o.codigo,o);porNombre.Add(o.nombre,o);
            }
            var ampliadas=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(string fila in File.ReadLines(Path.Combine(raiz,"texto","tablas","item.txt"),utf))
            {
                if(!fila.StartsWith("#L ",StringComparison.Ordinal))continue;
                var par=fila.Substring(3).Split('\t');
                if(par.Length!=2 || !porId.ContainsKey(par[0]) || string.IsNullOrWhiteSpace(par[1]) || porId[par[0]].detalle==par[1])
                    throw new InvalidDataException("No se reconoce una descripción ampliada.");
                ampliadas.Add(par[0],par[1]);
            }
            if(ampliadas.Count!=89)throw new InvalidDataException("Faltan descripciones ampliadas.");
            grupos[2]="Varas y bastones";grupos[7]="Piezas de Arma";
            grupos[12]="Petos y corazas";grupos[13]="Armaduras";grupos[16]="Gorros y sombreros";
            grupos[20]="Amuletos";grupos[23]="Bufandas";grupos[34]="Tarjetas de platino";
            grupos[52]="Máquinas expendedoras";grupos[54]="Alfombras";
            int rango=0,recetas=0;
            foreach(string s in Lineas("data/gousei.txt"))
            {
                string[] partes=s.Split(new[]{':'},StringSplitOptions.RemoveEmptyEntries);
                if(!Regex.IsMatch(partes[0],@"^[0-9]{4}$"))
                {
                    rango=int.Parse(partes[1],CultureInfo.InvariantCulture);continue;
                }
                Objeto producto=porId[partes[0]];
                if(producto.nombre!=Fuente.Decodificar(partes[1]) || producto.rango!=0 || rango<1 || rango>5)
                    throw new InvalidDataException("No se pudo leer la receta de "+producto.nombre+".");
                producto.rango=rango;recetas++;
                for(int j=2;j<partes.Length;j++)
                {
                    string[] ingrediente=partes[j].Split('#');
                    Objeto material=porNombre[Fuente.Decodificar(ingrediente[0])];
                    int unidades=int.Parse(ingrediente[1],CultureInfo.InvariantCulture);
                    producto.receta.Add("<li>"+material.Enlace+" · "+unidades+(unidades==1?" unidad":" unidades")+"</li>");
                    material.usos.Add(producto.Enlace);
                }
            }
            if(objetos.Count!=538 || recetas!=101 || grupos.Count!=33)throw new InvalidDataException("El catálogo está incompleto.");
            Entrada(b,"fusiones","Recetas por rango");
            H2(t,"fusiones","Recetas por rango");
            t.Append("<p>Elige el producto final para consultar los materiales que pide el Gremio de Mercaderes. En la ficha de cada material también aparecen las recetas en las que se usa.</p>");
            for(int j=1;j<=5;j++)
            {
                H3(t,"rango"+j,"Fusiones de rango "+j);
                t.Append("<ul class=\"listas\">");
                foreach(var o in objetos)if(o.rango==j)Entrada(t,o.Id,o.nombre);
                t.Append("</ul></article>");
            }
            t.Append("</section>\n");
            int anterior=-1;
            string ancla="";
            foreach(var o in objetos)
            {
                if(o.Tipo!=anterior)
                {
                    if(anterior!=-1)t.Append("</section>\n");
                    anterior=o.Tipo;ancla="tipo"+anterior;
                    Entrada(b,ancla,grupos[anterior]);H2(t,ancla,grupos[anterior]);
                    t.Append("<ul class=\"listas\">");
                    foreach(var par in objetos)if(par.Tipo==anterior)Entrada(t,par.Id,par.nombre);
                    t.Append("</ul>");
                }
                H3(t,o.Id,o.nombre);
                t.Append("<p>"+E(o.detalle)+"</p>\n");
                string extra;
                if(ampliadas.TryGetValue(o.codigo,out extra))
                    t.Append("<details><summary>Descripción ampliada</summary><p>"+E(extra)+"</p></details>\n");
                t.Append("<dl class=\"datos\">");
                Dato(t,"Precio base",o.precio+" pix");
                Dato(t,"Equipo para",E(o.equipo));
                Dato(t,"Efecto",E(Efectos(o)));
                Dato(t,"Características",E(o.rasgos));
                if(o.usos.Count!=0)Dato(t,"Sirve para crear",string.Join(", ",o.usos));
                t.Append("</dl>\n");
                if(o.rango!=0)
                {
                    t.Append("<h4>Fusión de rango "+o.rango+"</h4><ul>"+string.Join("",o.receta)+"</ul>");
                }
                Regreso(t,ancla);
            }
            return b.Append("</ol></nav>\n").Append(t).Append("</section>\n").Append(fin).ToString();
        }
        void Escribir()
        {
            string catalogo=Catalogo(),tienda=Tienda(),escenas=Escenas();
            // Usar una carpeta nueva para no sustituir documentos ni anotaciones.
            string destino=Path.Combine(raiz,"Lectura");
            for(int j=2;Directory.Exists(destino) || File.Exists(destino);j++)
                destino=Path.Combine(raiz,"Lectura "+j);
            string etapa=Path.Combine(raiz,".lectura-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(etapa);
            File.WriteAllText(Path.Combine(etapa,"Catalogo.html"),catalogo,utf);
            File.WriteAllText(Path.Combine(etapa,"Tienda.html"),tienda,utf);
            File.WriteAllText(Path.Combine(etapa,"Escenas.html"),escenas,utf);
            File.Copy(Path.Combine(juego,"manual","manual.htm"),Path.Combine(etapa,"Manual.html"));
            Directory.Move(etapa,destino);
            Console.WriteLine("Listo. Abre Catalogo.html, Escenas.html, Tienda.html o Manual.html en la carpeta");
            Console.WriteLine(destino);
            Console.WriteLine("Son documentos de consulta. El juego y las partidas se mantienen sin cambios.");
        }
        internal static void Crear(string juego,string raiz)
        {
            new Lectura(juego,raiz).Escribir();
        }
    }
}
