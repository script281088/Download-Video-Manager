using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Text.RegularExpressions;
using Forms=System.Windows.Forms;
partial class Downloader{
 Shell Dialog(string title,StackPanel p){var w=new Shell{Title=title,Width=564,SizeToContent=SizeToContent.Height,WindowStartupLocation=WindowStartupLocation.CenterOwner,Owner=demo?null:this,ResizeMode=ResizeMode.NoResize,Content=Space(p,26,22,26,26)};p.Children.Add(Space(T(title,21,null,true),0,0,0,18));return w;}
 void SetDestination(string path){
  var previous=cfg.Dir;bool confirmed=cfg.FolderConfirmed;
  cfg.Dir=Paths.Writable(path);cfg.FolderConfirmed=true;
  try{Persist();}catch{cfg.Dir=previous;cfg.FolderConfirmed=confirmed;throw;}
  Draw();
 }
 bool FirstRun(){
  var p=Stack(false);var w=Dialog("Куда сохранять видео?",p);
  p.Children.Add(Space(T("Вы сможете изменить эту папку в настройках программы.",14,Muted),0,0,0,18));
  var field=PathField(p,"Папка для новых загрузок",cfg.Dir);
  var ok=Btn("Продолжить",()=>{SetDestination(field.Text);w.DialogResult=true;},"",true);
  ok.IsDefault=true;var cancel=Btn("Отмена",w.Close);cancel.IsCancel=true;
  p.Children.Add(Stack(true,ok,cancel));
  if(demo){w.SizeToContent=SizeToContent.Manual;w.Height=285;var panel=new Grid();var c=(UIElement)w.Content;w.Content=null;panel.Children.Add(c);w.Content=panel;w.Render("first-run.png");return true;}
  return w.ShowDialog()==true;
 }
 TextBox PathField(StackPanel p,string label,string path){
 p.Children.Add(T(label,13,Muted,true));var field=new TextBox{Text=path,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(7,0,7,0),BorderBrush=B(Line)};
 var line=new DockPanel();Put(line,Space(Btn("Обзор",()=>{using(var d=new Forms.FolderBrowserDialog{SelectedPath=field.Text})if(d.ShowDialog()==Forms.DialogResult.OK)field.Text=d.SelectedPath;}),8),Dock.Right);Put(line,field);p.Children.Add(Space(line,0,6,0,16));return field;}
 void Add(){
 if(!demo&&!Ready()){Prefs();if(!Ready())return;}
 var p=Stack(false);var w=Dialog("Новая загрузка",p);p.Children.Add(T("Ссылки на видео, по одной в строке",13,Muted));
 var input=new TextBox{Height=100,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(8),BorderBrush=B(Line)};
 try{var s=demo?"https://example.org/video":Clipboard.GetText().Trim();if(s.StartsWith("http",StringComparison.OrdinalIgnoreCase))input.Text=s;}catch{}
 p.Children.Add(Space(input,0,6,0,15));var dir=PathField(p,"Сохранить в",cfg.Dir);var quality=new ComboBox{ItemsSource=qualityOrder.Select(id=>levels[id]).ToArray(),SelectedIndex=0,Padding=new Thickness(8),Height=36};p.Children.Add(Space(quality,0,0,0,18));
 p.Children.Add(Stack(true,Btn("Скачать",()=>{
 var urls=input.Text.Split('\n').Select(x=>x.Trim()).Where(x=>x!="").Distinct().ToList();
 if(urls.Count==0||urls.Any(x=>!Valid(x)))throw new Exception("Проверьте ссылки HTTP или HTTPS.");
 var folder=Paths.Writable(dir.Text);
 foreach(var x in urls)cfg.Jobs.Add(new Job{Url=x,Dir=folder,Quality=qualityOrder[quality.SelectedIndex],State=5});filter=0;search.Clear();w.Close();Run();},"\uE896",true),Btn("Отмена",w.Close)));if(demo){var outer=new Grid();w.Content=null;outer.Children.Add(p);w.Content=outer;w.SizeToContent=SizeToContent.Manual;w.Height=462;w.Render("new-dark.png");return;}w.Loaded+=(o,e)=>{input.Focus();input.SelectAll();};w.ShowDialog();}
 static bool Valid(string x){Uri u;return !Regex.IsMatch(x,"[\"\\s\\\\]")&&Uri.TryCreate(x,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https")&&u.Host!="";}
 void Stop(Job j){var proc=j.Proc;if(proc!=null&&!proc.HasExited){
 using(var kill=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"taskkill.exe"),"/PID "+proc.Id+" /T /F"){UseShellExecute=false,CreateNoWindow=true}))kill.WaitForExit(3000);
 if(!proc.HasExited)proc.Kill();}
 j.Proc=null;j.State=2;j.Speed="";}
 void Run(){if(closing)return;Refresh();if(cfg.Jobs.Any(x=>x.State==1))return;var j=cfg.Jobs.FirstOrDefault(x=>x.State==5);if(j!=null)Start(j);}
 string Arguments(Job j){
 string limit=j.Quality==0?"":" -S res:"+resolutions[j.Quality];
 string ff=File.Exists(Path.Combine(Component(1),"ffmpeg.exe"))?" --ffmpeg-location "+Q(Path.Combine(Component(1),"ffmpeg.exe")):"";
 string deno=File.Exists(Path.Combine(Component(2),"deno.exe"))?" --js-runtimes "+Q("deno:"+Path.Combine(Component(2),"deno.exe")):"";
 return "--ignore-config --no-playlist --no-simulate --no-overwrites --continue --progress --newline --encoding utf-8 --windows-filenames --trim-filenames 170 "+
 "--print "+Q("before_dl:META%(title)j|%(resolution)s|%(duration_string)s|%(thumbnail)s")+" --print "+Q("after_move:FILE%(filepath)s")+
 " --progress-template "+Q("download:PROG%(progress._percent_str)s|%(progress._total_bytes_str)s|%(progress._total_bytes_estimate_str)s|%(progress._speed_str)s")+
 ff+deno+limit+" -P "+Q(j.Dir.Replace("%","%%")+"\\.")+" -o "+Q("%(title)s.%(ext)s")+" -- "+Q(j.Url);}
 void LineReceived(Job j,string line){
 if(line.StartsWith("META")){var a=line.Substring(4).Split('|');if(a.Length>=4){j.Title=json.Deserialize<string>(string.Join("|",a.Take(a.Length-3)));j.Info=a[a.Length-3]+"   •   "+a[a.Length-2];j.Thumb=a.Last();Thumb(j);}}
 else if(line.StartsWith("FILE"))j.FileName=line.Substring(4);
 else if(line.StartsWith("PROG")){var a=line.Substring(4).Split('|');double value;if(a.Length>=4&&double.TryParse(a[0].Trim().TrimEnd('%'),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out value)){j.Percent=value;j.Size=(a[1].Trim()=="NA"||a[1].Trim()=="N/A"?a[2]:a[1]).Trim();j.Speed=a[3].Trim();}}
 Update(j);}
 async void Start(Job j){
 j.State=1;j.Error=null;j.FileName=null;Refresh();var proc=new Process();j.Proc=proc;
 try{
 Directory.CreateDirectory(j.Dir);var psi=new ProcessStartInfo(Path.Combine(Component(0),"yt-dlp.exe"),Arguments(j)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=Component(0)};
 proc.StartInfo=psi;proc.Start();var err=proc.StandardError.ReadToEndAsync();string line;
 while((line=await proc.StandardOutput.ReadLineAsync())!=null)if(j.Proc==proc)try{LineReceived(j,line);}catch{}
 string errors=await err;await Task.Run(()=>proc.WaitForExit());if(j.Proc!=proc)return;
 if(proc.ExitCode!=0||!File.Exists(j.FileName))throw new Exception(string.IsNullOrWhiteSpace(errors)?"Не найден итоговый файл. Проверьте версию yt-dlp и ссылку.":errors);
 j.Size=(new FileInfo(j.FileName).Length/1048576d).ToString("0.#")+" МБ";j.Fresh=true;j.State=3;j.Title=Path.GetFileName(j.FileName);j.Percent=100;
 }catch(Exception e){if(j.Proc!=proc)return;j.Error=e.Message;j.State=4;}
 finally{proc.Dispose();}
 j.Proc=null;await Dispatcher.InvokeAsync(new Action(Run));}
 [STAThread]static int Main(string[] args){try{
 var test=args.Length>0&&args[0]=="/test";var w=new Downloader(test);if(test)w.cfg.Dir=@"C:\Users\User\Video\DownloadVideoManager";
 if(test){TestTheme();w.FirstRun();w.Prefs();CheckMotion();foreach(var state in new[]{3,1,2,5}){var j=new Job{State=state,Url="https://example.org/video",Quality=2,Dir=@"C:\Мои видео",Percent=state==3?100:state==5?0:46};
 w.cfg.Jobs.Add(j);w.LineReceived(j,"META\""+new[]{"","Северное побережье","Ночная съёмка в городе","Основы монтажа • Урок 01.mp4","", "Путешествие в горы"}[state]+"\"|1920×1080|12:43|NA");if(state==1)w.LineReceived(j,"PROG 46.1%|210 MiB|NA|3 MiB/s");if(state==2)j.Size="86 МБ";if(state==3)j.Size="154 МБ";}
 if(w.cfg.Jobs[1].Percent!=46.1||Valid("file:///C:/test")||!Valid("https://example.org/?a=1&b=2"))throw new Exception("Test");
 w.Draw();w.Render("preview.png");w.Width=1040;w.Render("small.png");ApplyTheme(2,false);w.Render("dark.png");w.Prefs();w.Add();ApplyTheme(1,false);w.Render("restored.png");return 0;}
 using(var m=new System.Threading.Mutex(false,@"Local\DownloadVideoUI1")){if(!m.WaitOne(0)){MessageBox.Show("Программа уже открыта.");return 0;}new Application().Run(w);}return 0;
 }catch(Exception e){if(args.Length>0)File.WriteAllText("failure.log",e.ToString());else MessageBox.Show(e.Message,"Download Video");return 1;}}
}







