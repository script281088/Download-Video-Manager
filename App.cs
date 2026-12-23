using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Input;
using System.Web.Script.Serialization;
using System.IO;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text;
using System.Text.RegularExpressions;
using Forms=System.Windows.Forms;
public class Job{
 public string Url,Dir,FileName,Title,Info,Size,Speed,Error,Thumb;
 public int State,Quality;
 public double Percent;
 [ScriptIgnore]public Process Proc;
 [ScriptIgnore]public TextBlock Detail,Progress,Status,Name,Bytes;
 [ScriptIgnore]internal Dial Dial;[ScriptIgnore]public bool Fresh;
 [ScriptIgnore]public Image Image;
}
public class Config{
 public string Dir=Paths.Videos;
 public bool FolderConfirmed;
 public string[] Channel={"stable","master","stable"}; public string Tools=Fetch.Built;
 public List<Job> Jobs=new List<Job>();
}
partial class Downloader:Shell{
 static string store=Paths.Profile;
 static string settings=Path.Combine(store,"queue.json");
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32000000};
 Config cfg=new Config();int filter;bool closing,demo,busy;
 string[] filters={"Все загрузки","Загружаются","На паузе","Завершены","Ошибки","В очереди"};
 string[] icons={"\uE8FD","\uE896","\uE769","\uE73E","\uE783","\uE823"};
 string[] colors={Blue,Blue,"#AB6000","#09834D","#C33838",Muted};
 // Queue IDs are persistent. Keep display order separate from storage order.
 static readonly int[] resolutions={0,2160,1080,720,480,1440};
 static readonly int[] qualityOrder={0,1,5,2,3,4};
 static readonly string[] levels={"Лучшее качество","До 2160p (4K)","До 1080p (Full HD)","До 720p (HD)","До 480p (SD)","До 1440p (2K / QHD)"};
 StackPanel nav=Stack(false),rows=Stack(false);
 TextBlock heading=T("",25,null,true),foot=T("",12,Muted),dest=T("",12,Muted);
 TextBox search=new TextBox{Width=166,Height=34,VerticalContentAlignment=VerticalAlignment.Center,BorderThickness=new Thickness(0),ToolTip="Поиск по названию или ссылке"};
 Button pause,play,clear;
 bool Ready(){return File.Exists(Path.Combine(Component(0),"yt-dlp.exe"));}
 void Save(){if(demo||!cfg.FolderConfirmed)return;try{Persist();}catch(Exception e){foot.Text="Ошибка сохранения • "+e.Message;}}
 void Persist(){Directory.CreateDirectory(store);File.WriteAllText(settings+".new",json.Serialize(cfg));if(File.Exists(settings))File.Replace(settings+".new",settings,null);else File.Move(settings+".new",settings);}
 static void OpenDir(string dir){Directory.CreateDirectory(dir);Process.Start("explorer.exe",Q(dir));}
 Downloader(bool preview){
 demo=preview;Width=1260;Height=740;MinWidth=1040;MinHeight=570;
 if(!demo){Width=Math.Min(Width,SystemParameters.WorkArea.Width);Height=Math.Min(Height,SystemParameters.WorkArea.Height);
 if(File.Exists(settings))cfg=json.Deserialize<Config>(File.ReadAllText(settings));
 cfg.Tools=Fetch.Built;
 foreach(var j in cfg.Jobs)if(j.State==1||j.State==5)j.State=2;}
 var side=new DockPanel{Width=218};Put(side,Space(Stack(true,Logo(36),Space(T("Download Video",17,null,true),10)),18,24,0,36));
 Put(side,Space(T("БИБЛИОТЕКА",11,Muted,true),22,0,0,10));Put(side,nav);
 var prefs=Btn("Настройки",Prefs,"\uE713");prefs.HorizontalContentAlignment=HorizontalAlignment.Left;
 Put(side,Space(prefs,12,0,4,18),Dock.Bottom);
 Put(side,new Grid());var root=new DockPanel();Put(root,Box(side,"White",0),Dock.Left);var body=new DockPanel();Put(root,Space(body,26,22,26,14));
 var lookup=new Grid();var hint=T("Поиск по загрузкам",13,Muted);hint.IsHitTestVisible=false;lookup.Children.Add(search);lookup.Children.Add(hint);search.Background=Brushes.Transparent;search.TextChanged+=(o,e)=>hint.Visibility=search.Text.Length==0?Visibility.Visible:Visibility.Hidden;var top=new DockPanel();Put(top,Box(Stack(true,Space(I("\uE721",Muted,15),10,0,8),lookup),"White",7),Dock.Right);Put(top,heading);Put(body,top);
 pause=Btn("Пауза",()=>{foreach(var j in cfg.Jobs.Where(j=>j.State==1||j.State==5))Stop(j);Refresh();},"\uE769",false,colors[2]);
 play=Btn("Продолжить",()=>{foreach(var j in cfg.Jobs.Where(j=>j.State==2))j.State=5;Run();},"\uE768",false,colors[3]);
 clear=Btn("Убрать готовые",()=>{cfg.Jobs.RemoveAll(j=>j.State==3);Refresh();},"\uE74D");
 Put(body,Space(Stack(true,Btn("Вставить ссылку",Add,"\uE710",true),play,pause,clear),0,22,0,20));
 var bottom=new DockPanel();Put(bottom,foot,Dock.Right);Put(bottom,Space(I("\uE838",Muted,15),0,0,8),Dock.Left);dest.Cursor=Cursors.Hand;dest.MouseLeftButtonUp+=(o,e)=>OpenDir(cfg.Dir);Put(bottom,dest);Put(body,Space(bottom,0,12,0,0),Dock.Bottom);
 Put(body,Space(Columns(T("ПРЕВЬЮ",11,Muted,true),T("ВИДЕО И ИСТОЧНИК",11,Muted,true),T("РАЗМЕР",11,Muted,true),T("СОСТОЯНИЕ",11,Muted,true),T("")),14,0,14,9));
 rows.VerticalAlignment=VerticalAlignment.Top;Put(body,new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
 Content=root;search.TextChanged+=(o,e)=>Draw();
 PreviewKeyDown+=(o,e)=>{if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.F){search.Focus();search.SelectAll();e.Handled=true;}if(e.Key==Key.Escape&&search.IsFocused){search.Clear();e.Handled=true;}if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.V&&!search.IsFocused){Add();e.Handled=true;}};
 if(!demo&&!cfg.FolderConfirmed)ContentRendered+=(o,e)=>{if(!cfg.FolderConfirmed&&!FirstRun())Close();};
 Closing+=(o,e)=>{if(busy){e.Cancel=true;return;}closing=true;foreach(var j in cfg.Jobs.Where(j=>j.State==1||j.State==5))Stop(j);Save();};
 Draw();}
 static Grid Columns(params UIElement[] cells){
 var g=new Grid();int i=0;foreach(int width in new[]{152,0,98,150,96}){
 g.ColumnDefinitions.Add(new ColumnDefinition{Width=width==0?new GridLength(1,GridUnitType.Star):new GridLength(width)});
 Grid.SetColumn(cells[i],i);g.Children.Add(cells[i++]);}return g;}
 void Refresh(){Draw();Save();}
 void Draw(){
 nav.Children.Clear();rows.Children.Clear();heading.Text=filters[filter];dest.Text=cfg.Dir;dest.ToolTip=cfg.Dir;
 int[] counts=new int[6];counts[0]=cfg.Jobs.Count;foreach(var j in cfg.Jobs)counts[j.State]++;
 for(int n=0;n<6;n++){int k=n;var b=Btn("",()=>{filter=k;Draw();});b.Height=42;b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
 var panel=new DockPanel();Put(panel,T(counts[k].ToString(),12,Muted),Dock.Right);Put(panel,Space(I(icons[k],colors[k]),0,0,10),Dock.Left);Put(panel,T(filters[k],14,k==filter?Blue:Ink,k==filter));b.Content=panel;b.BorderBrush=b.Background=B(k==filter?"#E5F2FF":"White");nav.Children.Add(Space(b,10,0,10,4));}
 foot.Text="Всего  "+counts[0]+"     •     Завершено  "+counts[3]+"     •     Активно  "+counts[1];
 pause.IsEnabled=counts[1]+counts[5]>0;play.IsEnabled=counts[2]>0;clear.IsEnabled=counts[3]>0;
 foreach(var j in cfg.Jobs.Where(x=>(filter==0||filter==x.State)&&((x.Title+" "+x.Url).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0)))Card(j);
 if(rows.Children.Count==0){
 bool empty=counts[0]==0;
 var mark=I(empty?"\uE896":"\uE721",Blue,34);mark.HorizontalAlignment=HorizontalAlignment.Center;
 var center=Stack(false,mark,Space(T(empty?"Добавьте первое видео":"Здесь пока нет видео",19,null,true),0,16,0,8),T(empty?"Вставьте ссылку с помощью Ctrl + V":"Измените фильтр или строку поиска",14,Muted));
 if(empty)center.Children.Add(Space(Btn(Ready()?"Вставить ссылку":"Настроить загрузчик",()=>{if(Ready())Add();else Prefs();},"",true),0,22));
 foreach(FrameworkElement el in center.Children)el.HorizontalAlignment=HorizontalAlignment.Center;
 rows.Children.Add(Space(Box(center,"White",14,52),0,12));}}
 void Card(Job j){
 var tile=new Grid{Width=136,Height=78,HorizontalAlignment=HorizontalAlignment.Left};
 
 tile.Children.Add(Cover(cfg.Jobs.IndexOf(j)));
 j.Image=new Image{Stretch=Stretch.UniformToFill,Clip=new RectangleGeometry(new Rect(0,0,136,78),7,7)};tile.Children.Add(j.Image);Thumb(j);
 var title=j.Name=T("",15,null,true);j.Detail=T("",12,Muted);var origin=T(new Uri(j.Url).Host,12,Blue);origin.ToolTip=j.Url;
 var meta=Space(Stack(false,title,Space(origin,0,5,0,6),j.Detail),0,0,12);
 j.Bytes=T("",13);j.Status=T("",13,colors[j.State],true);j.Progress=T("",12,Muted);
 var label=Box(j.Status,new[]{"White","#E9F1FF","#FFF2DA","#DEF6ED","#FFE8EC","#EEF1F7"}[j.State],8);label.HorizontalAlignment=HorizontalAlignment.Left;label.Padding=new Thickness(9,4,9,4);
 var stats=Space(Stack(false,label,Space(j.Progress,3,6)),0,0,12);
 var act=Btn("",()=>{if(j.State==3){if(File.Exists(j.FileName))Process.Start("explorer.exe","/select,"+Q(j.FileName));else OpenDir(j.Dir);}else if(j.State==1||j.State==5){Stop(j);Run();}else{j.State=5;Run();}},j.State==3?"\uE838":j.State==1||j.State==5?"\uE769":"\uE768");
 act.ToolTip=j.State==3?"Показать в папке":j.State==1||j.State==5?"Приостановить":"Продолжить";
 var del=Btn("",()=>{Stop(j);cfg.Jobs.Remove(j);Run();},"\uE74D",false,Muted);del.ToolTip="Убрать из списка, сохранив файлы";
 foreach(var b in new[]{act,del}){b.Padding=new Thickness(0);b.Width=34;}Ring(j,act);del.BorderBrush=Brushes.Transparent;
 if(j.State==3){title.Cursor=Cursors.Hand;title.MouseLeftButtonUp+=(o,e)=>{if(File.Exists(j.FileName)&&Regex.IsMatch(j.FileName,@"\.(mp4|webm|mkv|mov|avi|m4v)$",RegexOptions.IgnoreCase))Process.Start(j.FileName);else OpenDir(j.Dir);};}
 if(j.State==4){stats.Cursor=Cursors.Hand;stats.MouseLeftButtonUp+=(o,e)=>MessageBox.Show(j.Error??"","Ошибка загрузки");}
 if(j.State==3){j.Progress.Foreground=B(Blue);j.Progress.Cursor=Cursors.Hand;j.Progress.MouseLeftButtonUp+=(o,e)=>act.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}var card=Box(Columns(tile,meta,j.Bytes,stats,Stack(true,act,del)),"White",10,13);card.BorderBrush=B(j.State==1?"#A5C7FF":Line);card.BorderThickness=new Thickness(1);rows.Children.Add(Space(card,0,0,0,10));Update(j);}
 void Thumb(Job j){try{if(!demo&&j.Thumb!=null&&j.Thumb.StartsWith("https://"))j.Image.Source=new BitmapImage(new Uri(j.Thumb));}catch{}}
 void Update(Job j){if(j.Name==null)return;j.Name.Text=j.Title??j.Url;j.Name.ToolTip=j.Name.Text;j.Detail.Text=j.Info??levels[j.Quality];j.Bytes.Text=j.Size??"—";j.Dial.Set(j.State==3?100:j.State==4?0:j.Percent);
 j.Status.Text=new[]{"","Скачивание","На паузе","Завершено","Ошибка","В очереди"}[j.State];j.Status.ToolTip=j.Error;
 j.Progress.Text=j.State==4?"Подробности":j.State==3?"Открыть папку":j.State==5?"Ожидание":j.State==1&&j.Percent>=100?"Обработка…":j.Percent.ToString("0")+" %  "+j.Speed;}
}






