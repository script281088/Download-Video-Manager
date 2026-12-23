using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Markup;
using System.Windows.Interop;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.IO;
partial class Shell {
 static readonly Dictionary<string,string> DarkColors=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
 {"#FFFFFFFF","#141517"},{"White","#222428"},{"#F5F6F7","#1A1C1F"},{"#F0F1F3","#222428"},{"#E2E4E8","#2E3136"},
 {"#16181D","#F2F3F5"},{"#5D636E","#A4A8B0"},{"#2F5FE0","#8FAAF5"},{"#E4E6EA","#2A2D33"},{"#F2F4F9","#1D2027"},
 {"#DCE5FA","#28334D"},{"#FFFFFFFE","#3A3E46"},{"#C6CAD1","#454A53"},{"#0B7A4B","#7FD8A8"},{"#915400","#F0BE72"},{"#BF2F2A","#FF9C94"}};
 static Dictionary<string,SolidColorBrush> cache=new Dictionary<string,SolidColorBrush>();
 static Color ParseColor(string key){string mapped;return (Color)ColorConverter.ConvertFromString(Dark&&DarkColors.TryGetValue(key,out mapped)?mapped:key);}
 internal static SolidColorBrush Paint(string key){
 SolidColorBrush brush;
 if(!cache.TryGetValue(key,out brush))cache.Add(key,brush=new SolidColorBrush(ParseColor(key)));
 return brush;}
 static string themeFile=Path.Combine(Paths.Profile,"appearance.txt");
 static int LoadTheme(){try{int n;if(int.TryParse(File.ReadAllText(themeFile),out n)&&n>=0&&n<=2)return n;}catch{}return 0;}
 static bool SystemDark(){try{return (int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)==0;}catch{return false;}}
 protected static int mode=LoadTheme();
 protected static bool Dark=mode==2||(mode==0&&SystemDark());
 static readonly List<WeakReference> windows=new List<WeakReference>();
 [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h,int id,ref int value,int size);
 void Caption(){try{var h=new WindowInteropHelper(this).Handle;if(h!=IntPtr.Zero){int dark=Dark?1:0;DwmSetWindowAttribute(h,20,ref dark,4);}}catch{}}
 protected static void ApplyTheme(int n,bool save){
 if(save){Directory.CreateDirectory(Path.GetDirectoryName(themeFile));File.WriteAllText(themeFile,n.ToString());}
 mode=n;Dark=mode==2||(mode==0&&SystemDark());
 foreach(var pair in cache)pair.Value.Color=ParseColor(pair.Key);
 foreach(var item in windows.ToArray()){var w=item.Target as Shell;if(w!=null){w.SetPalette();w.Caption();}else windows.Remove(item);}
 }
 protected static void TestTheme(){
 var old=themeFile;themeFile=Path.GetFullPath("test-theme-"+Guid.NewGuid().ToString("N")+".txt");
 try{foreach(var n in new[]{2,1,0}){ApplyTheme(n,true);if(LoadTheme()!=n||Paint(Ink).Color==Paint("White").Color)throw new Exception("Theme persistence failed");}}
 finally{File.Delete(themeFile);themeFile=old;ApplyTheme(1,false);}}
 // A row of mutually exclusive choices. The returned action repaints the selection.
 protected static Border Segments(string[] names,Func<int> current,Action<int> pick,double width,out Action repaint){
 var line=new StackPanel{Orientation=Orientation.Horizontal};var buttons=new Button[names.Length];Action paint=()=>{
 for(int i=0;i<buttons.Length;i++){bool on=i==current();buttons[i].Background=buttons[i].BorderBrush=on?B("#FFFFFFFE"):(Brush)Brushes.Transparent;
 var t=(TextBlock)buttons[i].Content;t.Foreground=B(on?Ink:Muted);t.FontWeight=on?FontWeights.SemiBold:FontWeights.Normal;
 System.Windows.Automation.AutomationProperties.SetItemStatus(buttons[i],on?"Выбрано":"");}};
 for(int n=0;n<names.Length;n++){int index=n;var b=buttons[n]=Btn(names[n],()=>{pick(index);paint();});b.Content=T(names[n],14);
 System.Windows.Automation.AutomationProperties.SetName(b,names[n]);b.Height=34;b.Margin=new Thickness(0,0,n==names.Length-1?0:2,0);b.Padding=new Thickness(16,0,16,0);if(width>0){b.Width=width;b.Padding=new Thickness(0);}line.Children.Add(b);}
 paint();repaint=paint;var box=Box(line,Field,9,3);box.VerticalAlignment=VerticalAlignment.Center;return box;}
 protected static FrameworkElement ThemeChoice(bool preview){Action skip;
 return Segments(new[]{"Как в системе","Светлая","Тёмная"},()=>mode,i=>ApplyTheme(i,!preview),0,out skip);}
 protected static FrameworkElement ThemePicker(bool preview){
 var line=new DockPanel();Put(line,ThemeChoice(preview),Dock.Right);Put(line,T("Тема оформления",14,null,true));return line;}
 void SetPalette(){ Resources["PanelColor"]=CopyBrush("White");Resources["FieldColor"]=CopyBrush(Field);Resources["TextColor"]=CopyBrush(Ink);Resources["AccentColor"]=CopyBrush(Blue);Resources["LineColor"]=CopyBrush(Line);Resources["SelectionColor"]=CopyBrush(Pick);Resources["ScrollColor"]=CopyBrush("#C6CAD1");
}
 static Brush CopyBrush(string k){return new SolidColorBrush(ParseColor(k));}
 void SetupTheme(){
 windows.RemoveAll(x=>!x.IsAlive);windows.Add(new WeakReference(this));SourceInitialized+=(o,e)=>Caption();
 Activated+=(o,e)=>{if(mode==0&&Dark!=SystemDark())ApplyTheme(0,false);};
 Foreground=B(Ink);
 SetPalette();
 var textStyle=new Style(typeof(TextBox));textStyle.Setters.Add(new Setter(Control.BackgroundProperty,new DynamicResourceExtension("FieldColor")));textStyle.Setters.Add(new Setter(Control.ForegroundProperty,new DynamicResourceExtension("TextColor")));textStyle.Setters.Add(new Setter(TextBox.CaretBrushProperty,new DynamicResourceExtension("TextColor")));Resources.Add(typeof(TextBox),textStyle);
 var check=new Style(typeof(CheckBox));check.Setters.Add(new Setter(Control.ForegroundProperty,new DynamicResourceExtension("TextColor")));Resources.Add(typeof(CheckBox),check);
 Resources.Add(typeof(ComboBox),XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='ComboBox'>
 <Setter Property='Foreground' Value='{DynamicResource TextColor}'/>
 <Setter Property='ItemContainerStyle'><Setter.Value><Style TargetType='ComboBoxItem'>
 <Setter Property='Foreground' Value='{DynamicResource TextColor}'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBoxItem'><Border Name='row' Background='{DynamicResource PanelColor}' Padding='9,7' CornerRadius='4'><ContentPresenter/></Border><ControlTemplate.Triggers><Trigger Property='IsHighlighted' Value='True'><Setter TargetName='row' Property='Background' Value='{DynamicResource SelectionColor}'/></Trigger><Trigger Property='IsSelected' Value='True'><Setter Property='Foreground' Value='{DynamicResource AccentColor}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter></Style></Setter.Value></Setter>
 <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ComboBox'>
 <Grid><ToggleButton Focusable='False' ClickMode='Press' IsChecked='{Binding IsDropDownOpen,Mode=TwoWay,RelativeSource={RelativeSource TemplatedParent}}'>
 <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Name='edge' BorderThickness='1' BorderBrush='{DynamicResource FieldColor}' CornerRadius='8' Background='{DynamicResource FieldColor}'><Path Data='M0 0 L4 4 8 0' Stroke='{DynamicResource TextColor}' StrokeThickness='1.3' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,12,0'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='edge' Property='BorderBrush' Value='{DynamicResource AccentColor}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></ToggleButton.Template></ToggleButton>
 <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' IsHitTestVisible='False' VerticalAlignment='Center' Margin='12,0,28,0'/>
 <Popup Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False'><Border Background='{DynamicResource PanelColor}' BorderThickness='1' BorderBrush='{DynamicResource LineColor}' MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' CornerRadius='7' Padding='3'><ScrollViewer MaxHeight='270'><ItemsPresenter/></ScrollViewer></Border></Popup>
 </Grid></ControlTemplate></Setter.Value></Setter></Style>"));
 Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar),XamlReader.Parse(@"<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>
 <Style.Triggers><Trigger Property='Orientation' Value='Vertical'><Setter Property='Width' Value='10'/><Setter Property='MinWidth' Value='10'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
 <Grid Background='Transparent'><Track Name='PART_Track' IsDirectionReversed='True'><Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border CornerRadius='3' Margin='2,0,2,0' Background='{DynamicResource ScrollColor}'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb></Track></Grid></ControlTemplate></Setter.Value></Setter></Trigger></Style.Triggers></Style>"));
 }
}
