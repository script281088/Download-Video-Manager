using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Markup;
using System.Diagnostics;
using System.Reflection;
[assembly:AssemblyVersion("1.4.4.0")]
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

 protected static string Blue="#2F5FE0", Ink="#16181D", Muted="#5D636E", Line="#E2E4E8", Bg="#FFFFFFFF", Side="#F5F6F7", Field="#F0F1F3", Pick="#E4E6EA", Good="#0B7A4B", Warn="#915400", Bad="#BF2F2A";
 // Line icons on an 18 x 18 grid. They look the same on every system.
 protected const string IconList="M3,4.5 H15 M3,9 H15 M3,13.5 H15",IconLoad="M9,3 V12 M5.5,8.5 L9,12 12.5,8.5 M4,15 H14",IconClock="M9,2.5 A6.5,6.5 0 1 1 8.99,2.5 M9,5.5 V9 L11.5,10.5",IconPause="M6.5,4 V14 M11.5,4 V14",
 IconDown="M9,3 V15 M4.5,10.5 L9,15 13.5,10.5",IconUp="M9,15 V3 M4.5,7.5 L9,3 13.5,7.5",
 IconCheck="M3.5,9.5 L7,13 14.5,5",IconAlert="M9,2.5 A6.5,6.5 0 1 1 8.99,2.5 M9,5.8 V9.5 M9,12.2 V12.3",IconClose="M4.5,4.5 L13.5,13.5 M13.5,4.5 L4.5,13.5",
 IconFind="M11.6,7.2 A4.6,4.6 0 1 1 11.59,7.1 M10.6,10.6 L15,15",IconTune="M2,5 H9.5 M14,5 H16 M2,13 H4 M8.5,13 H16 M13.8,5 A2.1,2.1 0 1 1 13.79,4.9 M8.4,13 A2.1,2.1 0 1 1 8.39,12.9",
 IconLink="M7.6,10.4 A3.2,3.2 0 0 0 12.1,10.4 L14.8,7.7 A3.2,3.2 0 0 0 10.3,3.2 L9.4,4.1 M10.4,7.6 A3.2,3.2 0 0 0 5.9,7.6 L3.2,10.3 A3.2,3.2 0 0 0 7.7,14.8 L8.6,13.9";
 protected static SolidColorBrush B(string s){return Paint(s);}
 protected static TextBlock T(string s,double size=14,string color=null,bool bold=false){
 return new TextBlock{Text=s,FontSize=size,Foreground=B(color??Ink),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};}
 protected static StackPanel Stack(bool row,params UIElement[] items){var p=new StackPanel{Orientation=row?Orientation.Horizontal:Orientation.Vertical,VerticalAlignment=VerticalAlignment.Center};foreach(var i in items)p.Children.Add(i);return p;}
 protected static Border Box(UIElement child,string bg,int radius,int pad=0){return new Border{Child=child,Background=B(bg),CornerRadius=new CornerRadius(radius),Padding=new Thickness(pad)};}
 protected static T Space<T>(T c,double l,double t=0,double r=0,double b=0) where T:FrameworkElement {c.Margin=new Thickness(l,t,r,b);return c;}
 protected static FrameworkElement Pic(string data,string color=null,double size=18,double weight=1.5){
 var c=new Canvas{Width=18,Height=18};c.Children.Add(new System.Windows.Shapes.Path{Data=Geometry.Parse(data),Stroke=B(color??Muted),StrokeThickness=weight,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round});
 return new Viewbox{Width=size,Height=size,Child=c,VerticalAlignment=VerticalAlignment.Center,IsHitTestVisible=false};}
 protected static Button Btn(string label,Action action,string icon="",bool primary=false){
 var p=Stack(true);if(icon!="")p.Children.Add(Space(Pic(icon,primary?"#FFFFFF":null),0,0,label==""?0:9));if(label!="")p.Children.Add(T(label,14,primary?"#FFFFFF":Ink,true));
 var fill=B(primary?"#2F5FE1":Field);
 var b=new Button{Content=p,Background=fill,BorderBrush=fill,Tag=new CornerRadius(8),Padding=new Thickness(14,0,14,0),Height=36,Margin=new Thickness(0,0,8,0),Cursor=System.Windows.Input.Cursors.Hand};
 b.Click+=(o,e)=>{try{action();}catch(Exception x){MessageBox.Show(x.Message,"Download Video");}};return b;}
 protected static Button Link(string label,Action action){var b=Btn(label,action);b.Content=T(label,14,Blue);b.Background=b.BorderBrush=Brushes.Transparent;b.Padding=new Thickness(9,0,9,0);b.Margin=new Thickness(0);return b;}
 protected static Button Mini(string icon,string tip,Action action,string bg=null,int size=36,string color=null){
 var b=Btn("",action);b.Content=Pic(icon,color??Ink,size*.42,icon==IconPause?3:1.8);b.Width=b.Height=size;b.Padding=b.Margin=new Thickness(0);b.Tag=new CornerRadius(size/2);b.Background=b.BorderBrush=bg==null?(Brush)Brushes.Transparent:B(bg);b.ToolTip=tip;System.Windows.Automation.AutomationProperties.SetName(b,tip);return b;}
 protected static Button Browse(Func<string> path,string hint,Action<string> done){
 var b=Btn("Обзор",()=>{using(var d=new System.Windows.Forms.FolderBrowserDialog{Description=hint,SelectedPath=path()})if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK)done(d.SelectedPath);});b.Height=40;b.Margin=new Thickness(0);return b;}
 // Rounded holder for a borderless text box.
 protected static Border Input(TextBox box,double height=40){box.BorderThickness=new Thickness(0);box.Background=Brushes.Transparent;box.VerticalContentAlignment=VerticalAlignment.Center;box.VerticalAlignment=VerticalAlignment.Center;
 var b=Box(box,Field,8);b.MinHeight=height;b.Padding=new Thickness(10,0,10,0);return b;}
 protected static void Put(DockPanel p,UIElement c,Dock dock=Dock.Top){DockPanel.SetDock(c,dock);p.Children.Add(c);}
 public Shell(){SetupTheme();
 FontFamily=new FontFamily("Segoe UI");FontSize=14;Title="Download Video Manager";WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=B(Bg);UseLayoutRounding=true;
 Resources.Add(typeof(Button),XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'><Border Name='edge' CornerRadius='{Binding Tag,RelativeSource={RelativeSource TemplatedParent}}' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1' Padding='{TemplateBinding Padding}'><ContentPresenter VerticalAlignment='Center' HorizontalAlignment='{TemplateBinding HorizontalContentAlignment}'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='edge' Property='Opacity' Value='0.78'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='edge' Property='Opacity' Value='0.6'/></Trigger><Trigger Property='IsEnabled' Value='False'><Setter TargetName='edge' Property='Opacity' Value='0.4'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style>"));}
 protected static UIElement Logo(int n){var i=Pic(IconLoad,"#FFFFFF",n*.62,1.7);i.HorizontalAlignment=HorizontalAlignment.Center;var b=Box(i,"#2F5FE1",n/4);b.Width=b.Height=n;return b;}
 public void Render(string path){var c=(FrameworkElement)Content;((Panel)c).Background=Background;var size=new Size(Width,Height-32);c.Measure(size);c.Arrange(new Rect(size));c.UpdateLayout();var bmp=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);bmp.Render(c);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));using(var f=File.Create(path))png.Save(f);}
 protected static string Q(string value){return "\""+value.TrimEnd('\\')+"\"";}
}
