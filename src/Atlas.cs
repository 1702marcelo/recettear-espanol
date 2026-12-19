using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
namespace RecettearES {
internal sealed class Atlas : IDisposable {
 public Bitmap picture;
 public byte[] orig; public string path;
 public bool tga;
 public int w,h;
 public Atlas(string filename, byte[] datos) {
  path=filename; tga=filename.EndsWith(".tga",StringComparison.OrdinalIgnoreCase);
  if(!tga){
   orig=datos;
   using(var memoria=new MemoryStream(datos,false))
   using(Bitmap img=new Bitmap(memoria)){
    w=img.Width;h=img.Height;picture=new Bitmap(w,h,PixelFormat.Format32bppArgb);
    using(Graphics g=Graphics.FromImage(picture))g.DrawImage(img,new Rectangle(0,0,w,h),0,0,w,h,GraphicsUnit.Pixel);
   }
   return;
  }
  byte[] data=orig=datos;
  w=BitConverter.ToUInt16(data,12); h=BitConverter.ToUInt16(data,14);
  int stride=w*4; byte[] raw=new byte[h*stride];
  picture=new Bitmap(w,h,PixelFormat.Format32bppArgb);
  if(data[1]!=0||(data[2]!=2&&data[2]!=10)||data[16]<24)throw new Exception("TGA "+filename);
  int pos=18+data[0],pp=data[16]/8;
  for(int i=0;i<w*h;){
   int tag=data[2]==10?data[pos++]:0;
   for(int k=0;k<=(tag&127);k++,i++) {
    int yy=i/w,xx=i%w;
    int o=((data[17]&32)!=0?yy:h-yy-1)*stride+xx*4;
    raw[o]=data[pos];raw[o+1]=data[pos+1];raw[o+2]=data[pos+2];
    raw[o+3]=(pp==4?data[pos+3]:(byte)255);
    if((tag&128)==0)pos+=pp;
   }
   if((tag&128)!=0)pos+=pp;
  }
  SetPixels(raw);
 }
 public byte[] Pixels(){
  byte[] raw=new byte[w*h*4];
  BitmapData lockdata=picture.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  Marshal.Copy(lockdata.Scan0,raw,0,raw.Length); picture.UnlockBits(lockdata);return raw;
 }
 public void SetPixels(byte[] raw){
  BitmapData lockdata=picture.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
  Marshal.Copy(raw,0,lockdata.Scan0,raw.Length);picture.UnlockBits(lockdata);
 }
 public byte[] Guardar(){
  byte[] raw=Pixels();
  if(!tga){
   int start=BitConverter.ToInt32(orig,10),bits=BitConverter.ToUInt16(orig,28),compression=BitConverter.ToInt32(orig,30);
   if((bits!=24&&bits!=32)||compression!=0)throw new Exception("BMP "+path);
   int stride=((bits*w+31)/32)*4, pp=bits/8;
   byte[] sum=(byte[])orig.Clone();
   for(int y=0;y<h;y++)
    for(int x=0;x<w;x++)for(int a=0;a<3;a++)sum[start+(h-1-y)*stride+x*pp+a]=raw[(y*w+x)*4+a];
   return sum;
  }
  if(orig[16]!=32||orig[17]!=8) throw new Exception("Formato TGA");
  byte[] dst;
  if(orig[2]==2)dst=(byte[])orig.Clone();
  else{
   dst=new byte[raw.Length+18+26];Array.Copy(orig,dst,18);dst[2]=2;Array.Copy(orig,orig.Length-26,dst,dst.Length-26,26);
  }
  for(int y=0;y<h;y++)Buffer.BlockCopy(raw,y*w*4,dst,18+(h-y-1)*w*4,w*4);
  return dst;
 }
 public void Dispose(){picture.Dispose();}
}
}
