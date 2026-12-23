using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

class IconBuilder {
 static byte[] Draw(int size) {
  var pixels=new byte[size*size*4];
  for(int y=0;y<size;y++)for(int x=0;x<size;x++){
   double a=0,b=0,g=0,r=0;
   for(int j=0;j<4;j++)for(int i=0;i<4;i++){
    double u=Math.Abs((x+(i+.5)/4)*128/size-64),v=(y+(j+.5)/4)*128/size;
    double dx=Math.Max(0,u-32),dy=Math.Max(0,Math.Abs(v-64)-32);
    if(dx*dx+dy*dy>900)continue;
    double k=Math.Max(0,Math.Min(26,(u+80-v)/2));
    bool white=u*u+Math.Pow(Math.Max(0,Math.Abs(v-53)-26),2)<=32 ||
     (u-k)*(u-k)+Math.Pow(v-80+k,2)<=32 ||
     Math.Pow(Math.Max(0,u-30),2)+(v-101)*(v-101)<=32;
    a+=255;r+=white?255:0;g+=white?255:177-99*v/128;b+=white?255:245-60*v/128;
   }
   int q=4*(y*size+x);
   pixels[q]=(byte)(b/16);pixels[q+1]=(byte)(g/16);pixels[q+2]=(byte)(r/16);pixels[q+3]=(byte)(a/16);
  }
  var bmp=BitmapSource.Create(size,size,96,96,PixelFormats.Pbgra32,null,pixels,size*4);
  int center=4*((size/2)*size+size/2);
  if(pixels[center+3]<240||pixels[center+2]<90||pixels[4*((size/2)*size+size/8)+3]<240)
   throw new Exception("Missing icon artwork");
  var png=new PngBitmapEncoder();
  png.Frames.Add(BitmapFrame.Create(bmp));
  using(var ms=new MemoryStream()){png.Save(ms);return ms.ToArray();}
 }
 [STAThread] static int Main(){try{Build();return 0;}catch(Exception e){File.WriteAllText("icon-error.log",e.ToString());return 1;}}
 static void Build(){
  int[] sizes={16,20,24,32,40,48,64,96,128,256};
  var frames=Array.ConvertAll(sizes,Draw);
  using(var w=new BinaryWriter(File.Create("logo.ico"))){
   w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);
   int offset=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){
    byte n=(byte)(sizes[i]%256);
    w.Write(new byte[]{n,n,0,0,1,0,32,0});
    w.Write(frames[i].Length);w.Write(offset);offset+=frames[i].Length;
   }
   foreach(var frame in frames)w.Write(frame);
  }
 }
}
