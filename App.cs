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
 public string Url,Dir,FileName,Title,Info,Size,Speed,Error,Thumb,Channel;
 // Local time, "yyyy-MM-dd HH:mm:ss". Empty for videos added before version 1.4.4.
 public string Added;
 public int State,Quality;
 public double Percent;
 [ScriptIgnore]public Process Proc;
 [ScriptIgnore]public bool Fresh;
 [ScriptIgnore]public double Done,Total,Rate,Eta;
 [ScriptIgnore]public BitmapImage Art;
 [ScriptIgnore]public bool ArtBusy;
 [ScriptIgnore]public DateTime ArtNext;
 internal View Ui;
}
class View{
 public TextBlock Name,Detail,Loaded,Rate,Left,Percent;
 public ColumnDefinition Past,Rest;
 public Image Image;
}
public class Config{
 public string Dir=Paths.Videos;
 public bool FolderConfirmed;
 public int Parallel=2;
 public string[] Channel={"stable","master","stable"}; public string Tools=Fetch.Built;
 public List<Job> Jobs=new List<Job>();
}
partial class Downloader:Shell{
 static string store=Paths.Profile;
 static string settings=Path.Combine(store,"queue.json");
 static JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=32000000};
 Config cfg=new Config();int filter;bool closing,demo,busy,installing,cleaning,cleaned,tight,newest=true;
 string[] filters={"Все загрузки","Загружаются","На паузе","Завершены","Ошибки","В очереди"};
 string[] icons={IconList,IconLoad,IconPause,IconCheck,IconAlert,IconClock};
 static readonly int[] navOrder={0,1,5,2,3,4};
 // Queue IDs are persistent. Keep display order separate from storage order.
 static readonly int[] resolutions={0,2160,1080,720,480,1440};
 static readonly int[] qualityOrder={0,1,5,2,3,4};
 static readonly string[] levels={"Лучшее качество","До 2160p (4K)","До 1080p (Full HD)","До 720p (HD)","До 480p (SD)","До 1440p (2K / QHD)"};
 const int MaxParallel=5;
 StackPanel nav=Stack(false),rows=Stack(false);
 TextBlock heading=T("",24,null,true),notice=T("",13,Bad),speedTotal=T("",14,Muted);
 TextBox search=new TextBox{Height=34,ToolTip="Поиск по названию или ссылке"};
 TextBox links=new TextBox{AcceptsReturn=true,FontSize=15,MaxLines=4,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,ToolTip="Несколько ссылок вставляйте по одной в строке"};
 ComboBox quality;
 Button pause,play,clear,prefsButton,sortButton;
 DockPanel library;FrameworkElement prefsPage;ContentControl page=new ContentControl{Focusable=false};
 bool inPrefs;Action prefsSync;
 bool Ready(){return File.Exists(Path.Combine(Component(0),"yt-dlp.exe"));}
 int Limit(){return Math.Max(1,Math.Min(MaxParallel,cfg.Parallel));}
 void Say(string text){notice.Text=text;notice.ToolTip=text;notice.Visibility=text==""?Visibility.Collapsed:Visibility.Visible;}
 void Save(){if(demo||!cfg.FolderConfirmed)return;try{Persist();}catch(Exception e){Say("Ошибка сохранения • "+e.Message);}}
 void Persist(){Directory.CreateDirectory(store);File.WriteAllText(settings+".new",json.Serialize(cfg));if(File.Exists(settings))File.Replace(settings+".new",settings,null);else File.Move(settings+".new",settings);}
 static void OpenDir(string dir){Directory.CreateDirectory(dir);Process.Start("explorer.exe",Q(dir));}
 static FrameworkElement Hinted(TextBox box,string text,double size){
 var g=new Grid();var hint=T(text,size,Muted);hint.IsHitTestVisible=false;hint.Margin=new Thickness(3,0,0,0);g.Children.Add(box);g.Children.Add(hint);
 box.TextChanged+=(o,e)=>hint.Visibility=box.Text.Length==0?Visibility.Visible:Visibility.Hidden;
 System.Windows.Automation.AutomationProperties.SetName(box,text);return g;}
 Downloader(bool preview){
 demo=preview;Width=1260;Height=740;MinWidth=1040;MinHeight=570;
 if(!demo){Width=Math.Min(Width,SystemParameters.WorkArea.Width);Height=Math.Min(Height,SystemParameters.WorkArea.Height);
 if(File.Exists(settings))cfg=json.Deserialize<Config>(File.ReadAllText(settings));
 cfg.Tools=Fetch.Built;
 foreach(var j in cfg.Jobs)if(j.State==1||j.State==5)j.State=2;}
 var side=new DockPanel{Width=216};nav.VerticalAlignment=VerticalAlignment.Top;Put(side,Space(nav,12,14,12,0));
 prefsButton=Btn("",Prefs);var low=new Border{Child=prefsButton,Margin=new Thickness(12,0,12,14)};Put(side,low,Dock.Bottom);Put(side,new Grid());
 var root=new DockPanel();Put(root,Box(side,Side,0),Dock.Left);Put(root,page);
 library=new DockPanel();page.Content=library;Put(library,Space(AddBar(),24,18,24,0));
 notice.Visibility=Visibility.Collapsed;Put(library,Space(notice,26,8,24,0));
 var top=new DockPanel();var find=Input(search,36);search.Height=34;find.Child=null;
 var line=new DockPanel();Put(line,Pic(IconFind,Muted,16),Dock.Left);Put(line,Space(Hinted(search,"Поиск по загрузкам",14),6));find.Child=line;find.Width=212;Put(top,Space(find,8),Dock.Right);
 play=Link("Продолжить все",()=>{foreach(var j in cfg.Jobs.Where(j=>j.State==2))j.State=5;Run();});
 pause=Link("Приостановить все",PauseAll);
 clear=Link("Убрать готовые",()=>{cfg.Jobs.RemoveAll(j=>j.State==3);Refresh();});
 Put(top,Stack(true,play,pause,clear),Dock.Right);Put(top,heading);Put(library,Space(top,24,16,24,10));
 rows.VerticalAlignment=VerticalAlignment.Top;rows.Margin=new Thickness(24,0,14,12);
 Put(library,new ScrollViewer{Content=rows,Focusable=false,VerticalScrollBarVisibility=ScrollBarVisibility.Visible,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled});
 Content=root;search.TextChanged+=(o,e)=>Draw();
 PreviewKeyDown+=Keys;SizeChanged+=(o,e)=>{if(tight!=ActualWidth<1180)Draw();};
 if(!demo&&!cfg.FolderConfirmed)ContentRendered+=(o,e)=>{if(!cfg.FolderConfirmed&&!FirstRun())Close();};
 Closing+=(o,e)=>{if(busy){e.Cancel=true;return;}closing=true;foreach(var j in cfg.Jobs.Where(j=>j.State==1||j.State==5))Stop(j);Save();};
 Draw();}
 void Keys(object o,KeyEventArgs e){
 if(e.Key==Key.Escape&&search.IsFocused){search.Clear();e.Handled=true;return;}
 if(Keyboard.Modifiers!=ModifierKeys.Control)return;
 if(e.Key==Key.F){ShowLibrary();search.Focus();search.SelectAll();e.Handled=true;}
 if(e.Key==Key.V&&!search.IsFocused&&!links.IsFocused){ShowLibrary();try{links.Text=Clipboard.GetText().Trim();}catch{}links.Focus();links.CaretIndex=links.Text.Length;e.Handled=true;}}
 void ShowLibrary(){if(inPrefs){inPrefs=false;Draw();UpdateLayout();}}
 FrameworkElement AddBar(){
 var bar=new DockPanel();var go=Btn("Скачать",AddLinks,"",true);go.Height=48;go.Padding=new Thickness(24,0,24,0);go.Margin=new Thickness(8,0,0,0);go.VerticalAlignment=VerticalAlignment.Top;Put(bar,go,Dock.Right);
 quality=new ComboBox{ItemsSource=qualityOrder.Select(id=>levels[id]).ToArray(),SelectedIndex=0,Height=48,Width=176,Margin=new Thickness(8,0,0,0),VerticalAlignment=VerticalAlignment.Top,ToolTip="Качество"};
 System.Windows.Automation.AutomationProperties.SetName(quality,"Качество");Put(bar,quality,Dock.Right);
 var box=Input(links,48);box.Child=null;var line=new DockPanel();Put(line,Space(Pic(IconLink,Muted,20),4,0,8),Dock.Left);
 var keys=Space(T("Ctrl + V",12,Muted),8,0,4);Put(line,keys,Dock.Right);links.TextChanged+=(o,e)=>{keys.Visibility=links.Text==""?Visibility.Visible:Visibility.Collapsed;Say("");};
 Put(line,Hinted(links,"Вставьте одну или несколько ссылок",15));box.Child=line;box.CornerRadius=new CornerRadius(10);box.Padding=new Thickness(10,8,10,8);
 links.PreviewKeyDown+=(o,e)=>{if(e.Key==Key.Enter&&Keyboard.Modifiers==ModifierKeys.None){e.Handled=true;try{AddLinks();}catch(Exception x){Say(x.Message);}}};
 Put(bar,box);return bar;}
 void PauseAll(){foreach(var j in cfg.Jobs.Where(j=>j.State==1||j.State==5))Stop(j);Refresh();}
 void SetLimit(int n){cfg.Parallel=n;Save();Run();}
 static Grid Columns(double[] widths,params UIElement[] cells){
 var g=new Grid();for(int i=0;i<widths.Length;i++){
 g.ColumnDefinitions.Add(new ColumnDefinition{Width=widths[i]<0?new GridLength(1,GridUnitType.Star):new GridLength(widths[i])});
 if(cells[i]==null)continue;Grid.SetColumn(cells[i],i);g.Children.Add(cells[i]);}return g;}
 void Refresh(){Draw();Save();}
 bool Shown(Job j){return (filter==0||filter==j.State)&&(j.Channel+" "+j.Title+" "+j.Url).IndexOf(search.Text,StringComparison.OrdinalIgnoreCase)>=0;}
 // Videos without a date always go last. Videos added together keep their order. The queue itself is not reordered.
 static List<Job> Sorted(IEnumerable<Job> list,bool newest){
 var known=list.Where(j=>!string.IsNullOrEmpty(j.Added));
 return (newest?known.OrderByDescending(j=>j.Added,StringComparer.Ordinal):known.OrderBy(j=>j.Added,StringComparer.Ordinal)).Concat(list.Where(j=>string.IsNullOrEmpty(j.Added))).ToList();}
 static string Day(string added){return added==null||added.Length<10?"—":added.Substring(8,2)+"-"+added.Substring(5,2)+"-"+added.Substring(0,4);}
 double[] ListColumns(){return new double[]{102,-1,tight?0:78,108,tight?170:194,tight?130:140,48};}
 FrameworkElement ListHead(){
 string hint=newest?"Сначала новые. Нажмите, чтобы показать сначала старые":"Сначала старые. Нажмите, чтобы показать сначала новые";
 Button sort=null;sort=Btn("",()=>{newest=!newest;Draw();if(sortButton!=null)sortButton.Focus();});sortButton=sort;
 sort.Content=Stack(true,T("Добавлено",13,null,true),Space(Pic(newest?IconDown:IconUp,Blue,12,2.4),5));sort.Height=30;sort.Padding=new Thickness(7,0,7,0);sort.Margin=new Thickness(-8,0,0,0);sort.HorizontalAlignment=HorizontalAlignment.Left;sort.ToolTip=hint;
 System.Windows.Automation.AutomationProperties.SetName(sort,"Добавлено. "+hint);
 var g=Columns(ListColumns(),T("Видео",13,Muted),null,T("Размер",13,Muted),sort,T("Состояние",13,Muted),null,null);g.Height=36;g.Margin=new Thickness(12,0,12,0);return g;}
 void Draw(){
 tight=(ActualWidth>0?ActualWidth:Width)<1180;
 nav.Children.Clear();rows.Children.Clear();heading.Text=filters[filter];
 int[] counts=new int[6];counts[0]=cfg.Jobs.Count;foreach(var j in cfg.Jobs)counts[j.State]++;
 foreach(int n in navOrder){int k=n;var b=Btn("",()=>{filter=k;inPrefs=false;Draw();});NavLook(b,icons[k],filters[k],counts[k].ToString(),!inPrefs&&k==filter);nav.Children.Add(Space(b,0,0,0,4));}
 NavLook(prefsButton,IconTune,"Настройки","",inPrefs);
 page.Content=inPrefs?prefsPage:library;if(prefsSync!=null)prefsSync();
 pause.IsEnabled=counts[1]+counts[5]>0;play.IsEnabled=counts[2]>0;clear.IsEnabled=counts[3]>0;
 foreach(var j in cfg.Jobs)j.Ui=null;
 var shown=cfg.Jobs.Where(Shown).ToList();var active=shown.Where(j=>j.State==1).ToList();
 if(active.Count>0){rows.Children.Add(ActiveHead(counts[1]));foreach(var j in active){rows.Children.Add(Space(counts[1]==1?Large(j):Compact(j),0,0,0,8));Update(j);}rows.Children.Add(new Border{Height=6});}
 var rest=Sorted(shown.Where(j=>j.State!=1),newest);if(rest.Count>0)rows.Children.Add(ListHead());
 foreach(var j in rest){rows.Children.Add(Row(j));Update(j);}
 if(shown.Count==0)Empty(counts[0]==0);
 Totals();}
 static void NavLook(Button b,string icon,string name,string count,bool on){
 var p=new DockPanel();Put(p,T(count,13,Muted),Dock.Right);Put(p,Space(Pic(icon,on?Blue:Muted),0,0,12),Dock.Left);Put(p,T(name,14,null,on));
 b.Content=p;b.Height=42;b.Margin=new Thickness(0);b.Padding=new Thickness(11,0,11,0);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Background=b.BorderBrush=on?B(Pick):(Brush)Brushes.Transparent;
 System.Windows.Automation.AutomationProperties.SetName(b,count==""?name:name+", "+count);System.Windows.Automation.AutomationProperties.SetItemStatus(b,on?"Выбрано":"");}
 void Empty(bool first){
 var mark=Pic(first?IconLoad:IconFind,Blue,38);mark.HorizontalAlignment=HorizontalAlignment.Center;
 var center=Stack(false,mark,Space(T(first?"Добавьте первое видео":"Здесь пока нет видео",19,null,true),0,16,0,8),T(first?"Вставьте ссылку в поле выше или нажмите Ctrl + V":"Измените раздел или строку поиска",14,Muted));
 if(first&&!demo&&!Ready())center.Children.Add(Space(Btn("Настроить загрузчик",Prefs,"",true),0,22));
 foreach(FrameworkElement el in center.Children)el.HorizontalAlignment=HorizontalAlignment.Center;
 rows.Children.Add(Space(center,0,96));}
 FrameworkElement ActiveHead(int count){
 var d=new DockPanel{Height=36,Margin=new Thickness(0,0,0,6)};
 var pick=new ComboBox{ItemsSource=Enumerable.Range(1,MaxParallel).ToArray(),SelectedItem=Limit(),Width=62,Height=32,VerticalAlignment=VerticalAlignment.Center,ToolTip="Сколько роликов скачивать сразу"};
 System.Windows.Automation.AutomationProperties.SetName(pick,"Одновременные загрузки");
 pick.SelectionChanged+=(o,e)=>{int n=(int)pick.SelectedItem;Dispatcher.BeginInvoke(new Action(()=>SetLimit(n)));};
 Put(d,Space(pick,10),Dock.Right);Put(d,T("Одновременно",14,Muted),Dock.Right);
 Put(d,T("Сейчас загружается: "+count,14,null,true),Dock.Left);speedTotal=T("",14,Muted);Put(d,Space(speedTotal,10),Dock.Left);d.LastChildFill=false;return d;}
 void Totals(){var active=cfg.Jobs.Where(j=>j.State==1).ToList();double rate=active.Sum(j=>j.Rate);speedTotal.Text=active.Count>1&&rate>0?"Общая скорость "+Size(rate)+"/с":"";}
 // Percentage is shown by the panel itself: two star columns share its width.
 Border Progress(Job j,FrameworkElement content){
 var v=j.Ui;var g=new Grid();v.Past=new ColumnDefinition();v.Rest=new ColumnDefinition();
 var back=new Grid();back.ColumnDefinitions.Add(v.Past);back.ColumnDefinitions.Add(v.Rest);back.Children.Add(new Border{Background=B("#DCE5FA")});back.Children.Add(new Border{Background=B(Blue),Height=3,VerticalAlignment=VerticalAlignment.Bottom});
 g.Children.Add(back);g.Children.Add(content);var box=Box(g,"#F2F4F9",10);
 box.SizeChanged+=(o,e)=>g.Clip=new RectangleGeometry(new Rect(e.NewSize),10,10);return box;}
 FrameworkElement Picture(Job j,double w,double h,double round){
 var tile=new Grid{Width=w,Height=h,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Center,Clip=new RectangleGeometry(new Rect(0,0,w,h),round,round)};
 tile.Children.Add(new Viewbox{Child=Cover(cfg.Jobs.IndexOf(j)),Stretch=Stretch.UniformToFill});
 j.Ui.Image=new Image{Stretch=Stretch.UniformToFill};tile.Children.Add(j.Ui.Image);Thumb(j);if(j.State==4)tile.Opacity=.45;return tile;}
 FrameworkElement Caption(Job j,double size,string color){
 var v=j.Ui;v.Name=T("",size,null,true);v.Detail=T("",13,color);v.Detail.ToolTip=j.Url;return Stack(false,v.Name,Space(v.Detail,0,3));}
 Button PauseButton(Job j,int size){return Mini(IconPause,"Приостановить",()=>{Stop(j);Run();},Bg,size);}
 Button RemoveButton(Job j,int size,string color){return Mini(IconClose,"Убрать из списка, сохранив файлы",()=>{if(j.Proc!=null)Stop(j);cfg.Jobs.Remove(j);Run();},null,size,color);}
 FrameworkElement Compact(Job j){
 var v=j.Ui=new View();v.Loaded=T("",14);v.Rate=T("",14);v.Left=T("",14);v.Percent=T("",20,null,true);v.Percent.HorizontalAlignment=HorizontalAlignment.Right;
 var g=Columns(new double[]{102,-1,148,92,tight?0:92,74,88},Picture(j,86,48,5),Space(Caption(j,15,Ink),0,0,16),v.Loaded,v.Rate,v.Left,v.Percent,Space(Stack(true,PauseButton(j,36),Space(RemoveButton(j,36,Ink),4)),12));
 g.Height=72;g.Margin=new Thickness(12,0,12,0);return Progress(j,g);}
 FrameworkElement Fact(string name,TextBlock value){value.FontWeight=FontWeights.SemiBold;return Space(Stack(false,T(name,12),Space(value,0,2)),28);}
 FrameworkElement Large(Job j){
 var v=j.Ui=new View();v.Loaded=T("",15);v.Rate=T("",15);v.Left=T("",15);v.Percent=T("",40);
 var head=new DockPanel();Put(head,Space(RemoveButton(j,40,Ink),6),Dock.Right);Put(head,PauseButton(j,40),Dock.Right);Put(head,Space(Caption(j,22,Ink),0,0,16));
 var facts=Stack(true,Fact("Загружено",v.Loaded),Fact("Скорость",v.Rate),Fact("Осталось",v.Left));facts.VerticalAlignment=VerticalAlignment.Bottom;
 var low=new DockPanel();Put(low,facts,Dock.Right);Put(low,v.Percent);var text=new DockPanel();head.VerticalAlignment=VerticalAlignment.Top;low.VerticalAlignment=VerticalAlignment.Bottom;Put(text,head);Put(text,low);
 var g=Columns(new double[]{233,-1},Picture(j,213,120,7),text);g.Height=120;g.Margin=new Thickness(14,14,18,14);return Progress(j,g);}
 UIElement Row(Job j){
 var v=j.Ui=new View();string[] states={"","","На паузе","Завершено","Не загрузилось","В очереди"};string[] tones={Ink,Ink,Warn,Good,Bad,Ink};
 var status=T(states[j.State]+(j.State==2&&j.Percent>0?", "+j.Percent.ToString("0")+" %":""),14,tones[j.State],true);var info=Stack(false,status);
 if(j.State==2){var track=new Grid{Height=4,Margin=new Thickness(0,7,0,0)};track.Children.Add(new Border{Background=B(Line),CornerRadius=new CornerRadius(2)});
 var part=Columns(new double[]{-1,-1},new Border{Background=B(Warn),CornerRadius=new CornerRadius(2)},null);v.Past=part.ColumnDefinitions[0];v.Rest=part.ColumnDefinitions[1];track.Children.Add(part);info.Children.Add(track);}
 else{var note=T(j.State==3?"Сохранено на диск":j.State==4?Reason(j.Error):Clash(j)?"Ждёт ролик с тем же именем":cleaning?"Очистка кэша yt-dlp…":"Начнётся автоматически",13,Muted);info.Children.Add(Space(note,0,3));
 if(j.State==4){info.Background=Brushes.Transparent;info.Cursor=Cursors.Hand;info.ToolTip="Показать подробности";info.MouseLeftButtonUp+=(o,e)=>MessageBox.Show(j.Error??"","Ошибка загрузки");}}
 var act=Btn(j.State==3?"Открыть папку":j.State==4?"Повторить":j.State==5?"Пауза":"Продолжить",()=>{
 if(j.State==3){if(File.Exists(j.FileName))Process.Start("explorer.exe","/select,"+Q(j.FileName));else OpenDir(j.Dir);}
 else if(j.State==5){Stop(j);Run();}else{j.State=5;Run();}});act.Margin=new Thickness(0);act.Padding=new Thickness(4,0,4,0);
 var day=T(Day(j.Added));if(day.Text!="—")day.ToolTip=day.Text+" "+j.Added.Substring(11,5);
 var g=Columns(ListColumns(),Picture(j,86,48,5),Space(Caption(j,15,Muted),0,0,16),T(j.Size??"—"),day,Space(info,0,0,16),act,Space(RemoveButton(j,36,Muted),12));
 g.Height=65;g.Margin=new Thickness(12,0,12,0);
 if(j.State==3){v.Name.Cursor=Cursors.Hand;v.Name.MouseLeftButtonUp+=(o,e)=>{if(File.Exists(j.FileName)&&Regex.IsMatch(j.FileName,@"\.(mp4|webm|mkv|mov|avi|m4v)$",RegexOptions.IgnoreCase))Process.Start(j.FileName);else OpenDir(j.Dir);};
 if(j.Fresh){Reveal(status,true,0);j.Fresh=false;}}
 return new Border{Child=g,BorderBrush=B(Line),BorderThickness=new Thickness(0,1,0,0)};}
 static string Reason(string error){var s=(error??"").Split('\n').Select(x=>x.Trim()).FirstOrDefault(x=>x.StartsWith("ERROR:"))??(error??"").Trim().Split('\n')[0];s=Regex.Replace(s,@"^ERROR:\s*(\[[^\]]+\]\s*)?","").Trim();return s==""?"Подробности":s;}
 static readonly System.Globalization.CultureInfo ru=System.Globalization.CultureInfo.GetCultureInfo("ru-RU");
 static string Size(double bytes){double mb=bytes/1048576;return mb>=1024?(mb/1024).ToString("0.##",ru)+" ГБ":mb>=10?mb.ToString("0",ru)+" МБ":mb.ToString("0.#",ru)+" МБ";}
 static string Span(double s){int n=(int)Math.Round(s);return n>=3600?n/3600+" ч "+n/60%60+" мин":n>=60?n/60+" мин "+n%60+" с":n+" с";}
 void Thumb(Job j){
 if(demo||j.Thumb==null||!j.Thumb.StartsWith("https://"))return;
 if(j.Art!=null){if(j.Ui!=null&&j.Ui.Image!=null)j.Ui.Image.Source=j.Art;return;}
 if(!j.ArtBusy&&DateTime.UtcNow>=j.ArtNext)LoadArt(j);}
 // A failed preview keeps the drawn picture and is tried again a minute later, on the next redraw.
 async void LoadArt(Job j){
 string source=j.Thumb;j.ArtBusy=true;BitmapImage art=null;
 try{string url=Fetch.PickImage(new[]{source}),ff=Path.Combine(Component(1),"ffmpeg.exe");art=await Task.Run(()=>Fetch.Image(url,ff));}catch(Exception){}
 // Always return to the window thread: a preview can start loading before the message loop does.
 await Dispatcher.InvokeAsync(new Action(()=>{
 j.ArtBusy=false;if(j.Thumb==source){j.Art=art;j.ArtNext=DateTime.UtcNow.AddMinutes(1);if(art==null)return;}
 Thumb(j);}));}
 void Update(Job j){var v=j.Ui;if(v==null)return;
 v.Name.Text=j.Title??j.Url;v.Name.ToolTip=v.Name.Text;v.Detail.Inlines.Clear();
 bool named=!string.IsNullOrEmpty(j.Channel);var source=new System.Windows.Documents.Run(named?j.Channel:new Uri(j.Url).Host);if(named){source.FontWeight=FontWeights.SemiBold;source.Foreground=B(Ink);}
 v.Detail.Inlines.Add(source);v.Detail.Inlines.Add(new System.Windows.Documents.Run("  ·  "+(j.Info??levels[j.Quality]).Replace("   •   ","  ·  ")));
 if(v.Past!=null){double p=Math.Max(0,Math.Min(100,j.Percent));v.Past.Width=new GridLength(p,GridUnitType.Star);v.Rest.Width=new GridLength(100-p,GridUnitType.Star);}
 if(v.Percent==null)return;bool ending=j.Percent>=100;
 v.Percent.Text=j.Percent.ToString("0")+" %";v.Rate.Text=ending?"Обработка":j.Rate>0?Size(j.Rate)+"/с":"—";v.Left.Text=!ending&&j.Eta>0?Span(j.Eta):"—";
 v.Loaded.Text=j.Total>0?(Size(j.Done).Split(' ')[1]==Size(j.Total).Split(' ')[1]?Size(j.Done).Split(' ')[0]:Size(j.Done))+" из "+Size(j.Total):j.Title==null?"Подготовка":"—";}
}
