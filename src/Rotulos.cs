using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
// Composición de textos en las coordenadas de las hojas de sprites.
namespace RecettearES {
internal static class Rotulos {
 static Atlas a;
 static string file;
 static Edicion edicion;
 static Dictionary<string,byte[]> creados;
 static int etiquetas, hojas;
 static Dictionary<string,string[]> styles=new Dictionary<string,string[]>();
 static Encoding utf=new UTF8Encoding(false,true);
 static Color C(string code){
  if(code=="-"||code=="0")return Color.FromArgb(0,0,0,0);
  if(code.Length==6)code="FF"+code;
  return Color.FromArgb(unchecked((int)Convert.ToUInt32(code,16)));
 }
 static int N(string s){return int.Parse(s,CultureInfo.InvariantCulture);}
 static float F(string s){return float.Parse(s,CultureInfo.InvariantCulture);}
 static int[] nums(string[] s,int from,int n){return s.Skip(from).Take(n).Select(N).ToArray();}
 static Rectangle Box(string[] s,int from=1){return new Rectangle(N(s[from]),N(s[from+1]),N(s[from+2]),N(s[from+3]));}
 static Graphics OpenG(Bitmap b,int sc=1){
  Graphics g=Graphics.FromImage(b);
  g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  g.CompositingQuality=CompositingQuality.HighQuality;
  g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  if(sc>1)g.ScaleTransform(sc,sc);return g;
 }
 static FontFamily Fuente(string name){
  string real=name.Replace('_',' ');
  try { return new FontFamily(real); }
  catch(ArgumentException) { return FontFamily.GenericSansSerif; }
 }
 static void Check(Rectangle r){
  if(r.Left<0||r.Top<0||r.Right>a.w||r.Bottom>a.h||r.Width<=0||r.Height<=0)throw new Exception(file+" "+r.ToString());
 }
 static void Guardar(){
  if(a==null)return;
  creados.Add(file,a.Guardar());
  a.Dispose();a=null;hojas++;
 }

 static void Begin(string f){
  Guardar();
  file=(f.StartsWith("xfile")?"":"bmp/")+f;
  if(!Path.HasExtension(file))file+=".tga";
  a=new Atlas(file,edicion.Leer(file));
 }
 public static string[] opts;
 static bool flag(string n){return Array.IndexOf(opts,n)>=0;}
 static string opt(string key,string def){
  foreach(string word in opts) if(word.StartsWith(key+"="))return word.Substring(key.Length+1);
  return def;
 }
 static float opt(string n,float d){return F(opt(n,d.ToString(CultureInfo.InvariantCulture)));}
 static void withLayer(Rectangle r,Action<Graphics> draw,int density=4){
  Check(r);
  using(Bitmap big=new Bitmap(density*r.Width,density*r.Height,PixelFormat.Format32bppPArgb)){
   using(Graphics g=OpenG(big,density)){
    g.TranslateTransform(-r.X,-r.Y);
    draw(g);
   }
   using(Graphics g=OpenG(a.picture)){
    g.DrawImage(big,r,new Rectangle(0,0,big.Width,big.Height),GraphicsUnit.Pixel);
   }
  }
 }
 static void Stroke(Graphics g, GraphicsPath shape,Color c,float radius){
  if(radius<=0||c.A==0)return;
  using(Pen pen=new Pen(c,radius*2)){
   pen.LineJoin=LineJoin.Round;pen.StartCap=pen.EndCap=LineCap.Round;
   g.DrawPath(pen,shape);
  }
 }
 static void Put(Graphics g,Rectangle r,string text,string[] style,float height){
  bool bold=style[2].Contains("b"),italic=style[2].Contains("i");
  FontStyle fs=(bold?FontStyle.Bold:FontStyle.Regular)|(italic?FontStyle.Italic:FontStyle.Regular);
  using(FontFamily family=Fuente(style[1]))
  using(GraphicsPath raw=new GraphicsPath(FillMode.Winding)){
   var format=StringFormat.GenericTypographic;
   raw.AddString(text,family,(int)fs,100,PointF.Empty,format);
   RectangleF bounds=raw.GetBounds();
   if(bounds.Width<=0||bounds.Height<=0)throw new Exception("Glifo vacío "+text);
   float padding=opt("p",2);
   float sy=height/bounds.Height;
   if(flag("font"))sy=height/100f;
   float target=(r.Width-2*padding);
   float sx=flag("fit")?target/bounds.Width:Math.Min(sy*opt("w",1),target/bounds.Width);
   float wid=sx*bounds.Width,hei=sy*bounds.Height;
   float cx=r.X+r.Width/2f+opt("dx",0),cy=r.Y+r.Height/2f+opt("dy",0);
   if(flag("l"))cx=r.X+wid/2+padding;
   if(flag("r"))cx=r.Right-wid/2-padding;
   double rad=opt("tilt",0)*Math.PI/180.0,ang=opt("arc",0);
   float pendiente=opt("skew",0),sin=opt("sin",0),warp=opt("curve",0),slant=opt("slant",0);
   PointF[] coords=raw.PathPoints;
   for(int i=0;i<coords.Length;i++){
    float xx=(coords[i].X-bounds.Left)*sx-wid/2,yy=(coords[i].Y-bounds.Top)*sy-hei/2;
    xx+=-yy*slant;yy+=xx*pendiente;
    if(sin!=0)yy-=sin*(float)Math.Cos(xx*Math.PI/opt("period",73));
    if(warp!=0)yy+=warp*(float)(Math.Pow(xx*2/wid,2)-0.5);
    if(ang!=0){
     double arc=xx/ang;
     xx=(float)((ang-yy)*Math.Sin(arc));
     yy=(float)(ang-(ang-yy)*Math.Cos(arc));
    }
    coords[i]=new PointF(cx+(float)(xx*Math.Cos(rad)-yy*Math.Sin(rad)),cy+(float)(xx*Math.Sin(rad)+yy*Math.Cos(rad)));
   }
   using(GraphicsPath path=new GraphicsPath(coords,raw.PathTypes,FillMode.Winding)){
    var box=path.GetBounds();
    for(int j=4;j<style.Length;j++){
     string[] st=style[j].Split(':');
     if(st[0]=="-")continue;
     float thick=F(st[1]);
     if(st.Length==4){
      using(var shade=(GraphicsPath)path.Clone())using(Matrix m=new Matrix()){
       m.Translate(F(st[2]),F(st[3]));shade.Transform(m);
       Stroke(g,shade,C(st[0]),thick);using(SolidBrush br=new SolidBrush(C(st[0])))g.FillPath(br,shade);
      }
     }else {Stroke(g,path,C(st[0]),thick);}
    }
    // Los trazos pueden llegar hasta el borde del recorte de la etiqueta.
    string[] fill=style[3].Split('/');
    if(fill.Length==1){
     using(var fb=new SolidBrush(C(fill[0])))g.FillPath(fb,path);
    }else{
     bool hor=flag("hor");
     using(var gradient=new LinearGradientBrush(new RectangleF(box.X-1,box.Y-1,box.Width+2,box.Height+2),C(fill[0]),C(fill[fill.Length-1]),hor?0f:90f)){
      ColorBlend mix=new ColorBlend(fill.Length);
      mix.Colors=fill.Select(C).ToArray();
      mix.Positions=Enumerable.Range(0,fill.Length).Select(i=>i/(fill.Length-1f)).ToArray();
      gradient.InterpolationColors=mix; g.FillPath(gradient,path);
     }
    }
   }
  }
 }
 static void Texto(Rectangle r,string sty,string spec,string label){
  string[] lines=label.Split('|');opts=spec.Split(',');
  float height=F(opts[0]);float leading=opt("gap",(float)r.Height/lines.Length);
  float middle=r.Top+r.Height/2f;
  withLayer(r,g=>{
   for(int i=0;i<lines.Length;i++){
    if(lines[i].Length==0)continue;
    Rectangle q=new Rectangle(r.X,(int)Math.Round(middle+leading*(i-lines.Length/2f)),r.Width,(int)Math.Round(leading));
    Put(g,q,lines[i],styles[sty],height);
   }
  });
  etiquetas+=lines.Length;
 }
 static void Fondo(Rectangle r,Color c,int var,float wave){
  Check(r);
  int seed=r.X+1299*r.Y;
  var rnd=new Random(seed);
  for(int u=0;u<r.Width;u++) for(int v=0;v<r.Height;v++){
   int x=r.X+u,y=r.Y+v-(int)Math.Round(wave*Math.Cos((x-256)*Math.PI/73.0));
   int k=rnd.Next(-var,var+1);
   Func<int,int> limit=z=>Math.Max(0,Math.Min(255,z+k));
   a.picture.SetPixel(x,y,Color.FromArgb(c.A,limit(c.R),limit(c.G),limit(c.B)));
  }
 }
 static void Copiar(Rectangle r,string[] words){
  Rectangle z=Box(words,5); Check(r);Check(z);
  using(Bitmap image=a.picture.Clone(z,PixelFormat.Format32bppArgb)){
   if(words.Length>9){
    if(words[9].Contains("v"))image.RotateFlip(RotateFlipType.RotateNoneFlipY);
    if(words[9].Contains("h"))image.RotateFlip(RotateFlipType.RotateNoneFlipX);
   }
   using(Graphics g=OpenG(a.picture)){
    g.CompositingMode=CompositingMode.SourceCopy;
    if(r.Size==z.Size)g.DrawImageUnscaled(image,r.X,r.Y);
    else{
     using(var ia=new ImageAttributes()){ia.SetWrapMode(WrapMode.TileFlipXY);g.DrawImage(image,r,0,0,image.Width,image.Height,GraphicsUnit.Pixel,ia);}
    }
   }
  }
 }
 static void Linea(string[] s){
  if(s[0]=="@"){Begin(s[1]);return;}
  if(s[0]=="use"){a.Dispose();a=new Atlas(s[1],edicion.Leer(s[1]));return;}
  if(s[0].StartsWith("=")){styles[s[0].Substring(1)]=s;return;}
  Rectangle r=Box(s);Check(r);
  switch(s[0]){
  case "t": Texto(r,s[5],s[6],string.Join(" ",s.Skip(7)));break;
  case "x":
   using(Graphics g=Graphics.FromImage(a.picture)){
    g.CompositingMode=CompositingMode.SourceCopy;
    using(SolidBrush br=new SolidBrush(Color.FromArgb(0,0,0,0)))g.FillRectangle(br,r);
   }
   break;
  case "a":
   for(int y=0;y<r.Height;y++)
    for(int x=0;x<r.Width;x++){
     var px=a.picture.GetPixel(r.X+x,r.Y+y);
     if(px.A==N(s[7]))continue;
     int sx=N(s[5])+x,sy=N(s[6])+y;
     int intentos=0;
     while(a.picture.GetPixel(sx,sy).A!=N(s[7])){
       if(++intentos>a.w) throw new InvalidDataException("Falta una muestra de color en "+file);
       sx=(sx+13)%a.w;
     }
     a.picture.SetPixel(r.X+x,r.Y+y,a.picture.GetPixel(sx,sy));
    }
   break;
  case "hole":
   using(Graphics g=OpenG(a.picture)){
    g.CompositingMode=CompositingMode.SourceCopy;
    using(var br=new SolidBrush(Color.FromArgb(0,0,0,0)))g.FillEllipse(br,r);
   }break;
  case "p":Fondo(r,C(s[5]),s.Length>6?N(s[6]):0,s.Length>7?F(s[7]):0);break;
  case "c":Copiar(r,s);break;
  case "from":
   using(var old=new Atlas(a.path,a.orig))using(var g=Graphics.FromImage(a.picture)){
    g.CompositingMode=CompositingMode.SourceCopy;g.SetClip(r);
    g.DrawImageUnscaled(old.picture,r.X-N(s[5]),r.Y-N(s[6]));
   }break;
  case "chip":
   withLayer(r,g=>{
    int l=r.X+2,t=r.Y+2,v=r.Bottom-2,e=r.Right-2,cut=N(s[8]);
    using(var shape=new GraphicsPath()){
     shape.AddPolygon(new[]{new Point(l+cut,t),new Point(e-cut,t),new Point(e,t+cut),new Point(e,v-cut),new Point(e-cut,v),new Point(l+cut,v),new Point(l,v-cut),new Point(l,t+cut)});
     using(var brush=new LinearGradientBrush(r,C(s[5]),C(s[6]),90f))
     using(var pen=new Pen(C(s[7]),1.6f)){g.FillPath(brush,shape);g.DrawPath(pen,shape);}
    }
   });break;
  case "orig":
   using(var old=new Atlas(a.path,a.orig))using(var g=Graphics.FromImage(a.picture)){
    g.CompositingMode=CompositingMode.SourceCopy;g.SetClip(r);g.DrawImageUnscaled(old.picture,0,0);
   }break;
  case "stamp":
   withLayer(r,g=>{
    float w=F(s[5]),h=F(s[6]);
    g.TranslateTransform(r.Left+r.Width/2,r.Top+r.Height/2);
    g.RotateTransform(F(s[7]));
    using(var border=new Pen(C(s[8]),F(s[9]))){
     border.LineJoin=LineJoin.Round;
     g.DrawRectangle(border,-w/2f,-h/2f,w,h);
    }
   },3);break;
  case "tinta": {
   Color nueva=C(s[5]),min=C(s[6]),max=C(s[7]);
   for(int y=r.Top;y<r.Bottom;y++)for(int x=r.Left;x<r.Right;x++){
    var col=a.picture.GetPixel(x,y);
    if(col.R>=min.R&&col.R<=max.R&&col.G>=min.G&&col.G<=max.G&&col.B>=min.B&&col.B<=max.B)a.picture.SetPixel(x,y,nueva);
   }
   break; }
  case "keepalpha":
   using(var old=new Atlas(a.path,a.orig)){
    var pixels=a.Pixels();var prev=old.Pixels();
    for(int y=r.Top;y<r.Bottom;y++) for(int x=r.Left;x<r.Right;x++){
     int idx=(y*a.w+x)*4+3;
     pixels[idx]=prev[idx];
    }
    a.SetPixels(pixels);
   }break;
  case "alpha":
   for(int y=r.Top;y<r.Bottom;y++) for(int x=r.Left;x<r.Right;x++){
    var col=a.picture.GetPixel(x,y);
    if(col.A>N(s[5]))a.picture.SetPixel(x,y,Color.FromArgb(N(s[5]),col.R,col.G,col.B));
   }
   break;
  case "material":
   using(Graphics g=OpenG(a.picture))
   using(var paint=new LinearGradientBrush(r,C(s[5]),C(s[6]),F(s[7]))){
    if(s.Length==8)g.FillRectangle(paint,r);else{
     var p=new List<Point>();
     for(int k=8;k<s.Length;k+=2)p.Add(new Point(N(s[k]),N(s[k+1])));
     g.FillPolygon(paint,p.ToArray());
    }
   }
   break;
  case "q":
   using(Graphics g=OpenG(a.picture))
   using(var paint=new SolidBrush(C(s[5]))){
    var p=new List<Point>();
    for(int k=6;k<s.Length;k+=2)p.Add(new Point(N(s[k]),N(s[k+1])));
    g.FillPolygon(paint,p.ToArray());
   }
   break;
  case "o":
   withLayer(r,g=>{
    var q=new RectangleF(r.X+2,r.Y+2,r.Width-4,r.Height-4);
    using(var grad=new LinearGradientBrush(q,C(s[5]),C(s[6]),90f))g.FillEllipse(grad,q);
    if(s.Length>7){using(Pen p=new Pen(C(s[7]),F(s[8])))g.DrawEllipse(p,q);}
   });break;
  case "glow":
   using(Graphics g=OpenG(a.picture))using(var shape=new GraphicsPath()){
    shape.AddEllipse(r);
    using(var brush=new PathGradientBrush(shape)){
     brush.CenterColor=C(s[5]);brush.SurroundColors=new[]{C("00000000")};brush.FocusScales=new PointF(F(s[6]),F(s[7]));
     g.FillEllipse(brush,r);
    }
   }break;
  default:throw new Exception("Instrucción "+s[0]);
  }
 }

 internal static int Componer(Edicion original,string carpeta)
 {
  edicion=original;
  creados=new Dictionary<string,byte[]>(StringComparer.Ordinal);
  hojas=etiquetas=0;
  styles.Clear();
  try
  {
   for(int i=0;i<=14;i++)
   {
    string txt=Path.Combine(carpeta,"rotulos",i.ToString("00")+".txt");
    int linea=0;
    foreach(string l in File.ReadAllLines(txt,utf))
    {
     linea++;
     if(l.Trim().Length==0||l.StartsWith("#"))continue;
     try {Linea(l.Trim().Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries));}
     catch(Exception ex) {throw new InvalidDataException("No se pudo componer "+Path.GetFileName(txt)+", línea "+linea+". "+ex.Message,ex);}
    }
   }
   Guardar();
   if(hojas!=157)throw new InvalidDataException("Faltan gráficos traducidos.");
   foreach(var par in creados) edicion.Sustituir(par.Key,par.Value);
   Console.WriteLine("Se compusieron {0} gráficos y {1} líneas de texto.",hojas,etiquetas);
   return hojas;
  }
  finally
  {
   if(a!=null){a.Dispose();a=null;}
   edicion=null;
   creados=null;
  }
 }
}
}
