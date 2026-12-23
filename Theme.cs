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
 {"#F3F6FB","#10151E"},{"White","#1B2330"},{"#192535","#F1F5FC"},{"#576779","#B2C0D4"},{"#E0E6ED","#374457"},
 {"#235DD8","#87B8FF"},{"#E3EDFF","#192F4A"},{"#E5F2FF","#203B5D"},{"#A5C7FF","#497AB9"},
 {"#AB6000","#FFBF67"},{"#09834D","#68E7B2"},{"#C33838","#FF999D"},{"#E9F1FF","#223D60"},
 {"#FFF2DA","#47331E"},{"#DEF6ED","#133D33"},{"#FFE8EC","#512934"},{"#EEF1F7","#2B3647"},
 {"#E2E8F2","#3F5067"},{"#FBFCFE","#111A27"},{"#235DD7","#245FCF"}};
 static Dictionary<string,SolidColorBrush> cache=new Dictionary<string,SolidColorBrush>();
 static Color ParseColor(string key){string mapped;return (Color)ColorConverter.ConvertFromString(Dark&&DarkColors.TryGetValue(key,out mapped)?mapped:key);}
 internal static SolidColorBrush Paint(string key){
 SolidColorBrush brush;
 if(!cache.TryGetValue(key,out brush))cache.Add(key,brush=new SolidColorBrush(ParseColor(key)));
 return brush;}
 static string themeFile=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DownloadVideo","appearance.txt");
 static int LoadTheme(){try{int n;if(int.TryParse(File.ReadAllText(themeFile),out n)&&n>=0&&n<=2)return n;}catch{}return 0;}
 static bool SystemDark(){try{return (int)Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize","AppsUseLightTheme",1)==0;}catch{return false;}}
 static int mode=LoadTheme();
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
 protected static FrameworkElement ThemePicker(bool preview){
 var options=Stack(true);var buttons=new Button[3];Action refresh=()=>{
 for(int i=0;i<3;i++){var b=buttons[i];b.Background=B(i==mode?"#E5F2FF":"White");b.BorderBrush=B(i==mode?Blue:Line);System.Windows.Automation.AutomationProperties.SetItemStatus(b,i==mode?"Выбрано":"");}};
 for(int i=0;i<3;i++){int index=i;buttons[i]=Btn(new[]{"Как в Windows","Светлая","Тёмная"}[i],()=>{ApplyTheme(index,!preview);refresh();},new[]{"\uE7F4","\uE706","\uE708"}[i]);options.Children.Add(buttons[i]);}
 refresh();var line=new DockPanel();Put(line,options,Dock.Right);Put(line,T("Тема оформления",14,null,true));return line;}
 void SetPalette(){ Resources["PanelColor"]=CopyBrush("White");Resources["FieldColor"]=CopyBrush("#FBFCFE");Resources["TextColor"]=CopyBrush(Ink);Resources["AccentColor"]=CopyBrush(Blue);Resources["LineColor"]=CopyBrush(Line);Resources["SelectionColor"]=CopyBrush("#E5F2FF");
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
 <ToggleButton.Template><ControlTemplate TargetType='ToggleButton'><Border Name='edge' BorderThickness='1' BorderBrush='{DynamicResource LineColor}' CornerRadius='6' Background='{DynamicResource FieldColor}'><Path Data='M0 0 L4 4 8 0' Stroke='{DynamicResource TextColor}' StrokeThickness='1.3' HorizontalAlignment='Right' VerticalAlignment='Center' Margin='0,0,10,0'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='edge' Property='BorderBrush' Value='{DynamicResource AccentColor}'/></Trigger></ControlTemplate.Triggers></ControlTemplate></ToggleButton.Template></ToggleButton>
 <ContentPresenter Content='{TemplateBinding SelectionBoxItem}' IsHitTestVisible='False' VerticalAlignment='Center' Margin='9,0,24,0'/>
 <Popup Name='PART_Popup' Placement='Bottom' IsOpen='{TemplateBinding IsDropDownOpen}' AllowsTransparency='True' Focusable='False'><Border Background='{DynamicResource PanelColor}' BorderThickness='1' BorderBrush='{DynamicResource LineColor}' MinWidth='{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}' CornerRadius='7' Padding='3'><ScrollViewer MaxHeight='270'><ItemsPresenter/></ScrollViewer></Border></Popup>
 </Grid></ControlTemplate></Setter.Value></Setter></Style>"));
 }
}


