using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Diagnostics;
using System.Reflection;
[assembly:AssemblyVersion("1.1.0.0")]
[assembly:AssemblyProduct("Download Video Manager")]
static class Paths {
 public static readonly string Base=AppDomain.CurrentDomain.BaseDirectory;
 public static readonly bool Portable=File.Exists(Path.Combine(Base,"portable.flag"));
 public static readonly string Installed=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DownloadVideoManager");
 public static readonly string Profile=Portable?Path.Combine(Base,"Data"):Installed;
 public static readonly string Videos=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Video","DownloadVideoManager");
 public static string Writable(string value){
  string path=Environment.ExpandEnvironmentVariables(value.Trim());
  if(!System.Text.RegularExpressions.Regex.IsMatch(path,@"^(?:[A-Za-z]:[\\/]|\\\\[^\\]+\\[^\\]+)"))throw new Exception("Укажите полный путь к папке.");
  var dir=Directory.CreateDirectory(path).FullName;
  using(new FileStream(Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp"),FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){}
  return dir;
 }
}
partial class Shell:Window {

 protected static string Blue="#235DD8", Ink="#192535", Muted="#576779", Line="#E0E6ED";
 protected static SolidColorBrush B(string s){return Paint(s);}
 protected static TextBlock T(string s,double size=14,string color=null,bool bold=false){
 return new TextBlock{Text=s,FontSize=size,Foreground=B(color??Ink),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};}
 protected static StackPanel Stack(bool row,params UIElement[] items){var p=new StackPanel{Orientation=row?Orientation.Horizontal:Orientation.Vertical,VerticalAlignment=VerticalAlignment.Center};foreach(var i in items)p.Children.Add(i);return p;}
 protected static Border Box(UIElement child,string bg,int radius,int pad=0){return new Border{Child=child,Background=B(bg),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};}
 protected static T Space<T>(T c,double l,double t=0,double r=0,double b=0) where T:FrameworkElement {c.Margin=new Thickness(l,t,r,b);return c;}
 protected static TextBlock I(string glyph,string color=null,int size=17){var t=T(glyph,size,color??Blue);t.FontFamily=new FontFamily("Segoe Fluent Icons, Segoe MDL2 Assets");return t;}
 protected static Button Btn(string label,Action action,string icon="",bool primary=false,string color=null){
 var p=Stack(true);if(icon!="")p.Children.Add(Space(I(icon,primary?"#FFFFFF":color),0,0,label==""?0:8));if(label!="")p.Children.Add(T(label,13,primary?"#FFFFFF":Ink,true));
 var b=new Button{Content=p,Background=B(primary?"#235DD7":"White"),BorderBrush=B(primary?"#235DD7":Line),Padding=new Thickness(13,0,13,0),Height=36,Margin=new Thickness(0,0,8,0),Cursor=System.Windows.Input.Cursors.Hand};
 b.Click+=(o,e)=>{try{action();}catch(Exception x){MessageBox.Show(x.Message,"Download Video");}};return b;}
 protected static void Put(DockPanel p,UIElement c,Dock dock=Dock.Top){DockPanel.SetDock(c,dock);p.Children.Add(c);}
 public Shell(){SetupTheme();
 FontFamily=new FontFamily("Segoe UI");FontSize=14;Title="Download Video Manager";WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=B("#F3F6FB");UseLayoutRounding=true;
 Resources.Add(typeof(Button),XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Name='edge' CornerRadius='7' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Padding='{TemplateBinding Padding}'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='edge' Property='BorderBrush' Value='#459EEE'/><Setter TargetName='edge' Property='Opacity' Value='0.8'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='edge' Property='Opacity' Value='0.6'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='edge' Property='Opacity' Value='0.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>"));}
 protected static UIElement Logo(int n){var i=I("\uE896","#FFFFFF",n/2);i.HorizontalAlignment=HorizontalAlignment.Center;var b=Box(i,Blue,n/4);b.Width=b.Height=n;b.Background=new LinearGradientBrush(B("#00A6EE").Color,B("#0057BA").Color,70);return b;}
 public void Render(string path){var c=(FrameworkElement)Content;((Panel)c).Background=Background;var size=new Size(Width,Height-32);c.Measure(size);c.Arrange(new Rect(size));c.UpdateLayout();var bmp=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);bmp.Render(c);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))png.Save(f);}
 protected static string Q(string value){return "\""+value.TrimEnd('\\')+"\"";}
}
