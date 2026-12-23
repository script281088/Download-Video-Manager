using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
class IconBuilder:Shell{
[STAThread]static void Main(){
var l=Logo(128);l.Measure(new Size(128,128));l.Arrange(new Rect(0,0,128,128));l.UpdateLayout();
var bmp=new RenderTargetBitmap(128,128,96,96,PixelFormats.Pbgra32);bmp.Render(l);
var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
using(var ms=new MemoryStream())using(var w=new BinaryWriter(File.Create("logo.ico"))){
png.Save(ms);w.Write(new byte[]{0,0,1,0,1,0,128,128,0,0,1,0,32,0});w.Write((int)ms.Length);w.Write(22);w.Write(ms.ToArray());}}}
