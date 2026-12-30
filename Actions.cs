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
 p.Children.Add(T(label,13,Muted,true));var field=new TextBox{Text=path};
 var line=new DockPanel();Put(line,Space(Browse(()=>field.Text,label,x=>field.Text=x),8),Dock.Right);Put(line,Input(field));p.Children.Add(Space(line,0,6,0,16));return field;}
 void AddLinks(){
 var urls=links.Text.Split('\n').Select(x=>x.Trim()).Where(x=>x!="").Distinct().ToList();
 if(urls.Count==0||urls.Any(x=>!Valid(x))){Say(urls.Count==0?"Вставьте ссылку на видео.":"Проверьте ссылки HTTP или HTTPS: по одной в строке.");links.Focus();return;}
 if(!demo&&!Ready()){Prefs();return;}
 var folder=Paths.Writable(cfg.Dir);
 var now=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture);
 foreach(var x in urls)cfg.Jobs.Add(new Job{Url=x,Added=now,Dir=folder,Quality=qualityOrder[quality.SelectedIndex],State=5});
 filter=0;search.Clear();links.Clear();Run();}
 static bool Valid(string x){Uri u;return !Regex.IsMatch(x,"[\"\\s\\\\]")&&Uri.TryCreate(x,UriKind.Absolute,out u)&&(u.Scheme=="http"||u.Scheme=="https")&&u.Host!="";}
 void Stop(Job j){var proc=j.Proc;if(proc!=null&&!proc.HasExited){
 using(var kill=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"taskkill.exe"),"/PID "+proc.Id+" /T /F"){UseShellExecute=false,CreateNoWindow=true}))kill.WaitForExit(3000);
 if(!proc.HasExited)proc.Kill();}
 j.Proc=null;j.State=2;j.Speed="";j.Rate=j.Eta=0;}
 // Videos added before version 1.4.4 keep the old name, so that their partial files are found.
 static string OutputName(Job j){return (string.IsNullOrEmpty(j.Added)?"":"%(channel&{} - |)s")+"%(title)s.%(ext)s";}
 static string FileTitle(Job j){return (string.IsNullOrEmpty(j.Added)||string.IsNullOrEmpty(j.Channel)?"":j.Channel+" - ")+j.Title;}
 // Two jobs that would write the same file must not run together.
 bool Clash(Job j){return cfg.Jobs.Any(x=>x!=j&&x.State==1&&string.Equals(x.Dir,j.Dir,StringComparison.OrdinalIgnoreCase)&&(x.Url==j.Url||(j.Title!=null&&string.Equals(FileTitle(x),FileTitle(j),StringComparison.OrdinalIgnoreCase))));}
 // The yt-dlp cache is shared by all downloads, so it is cleared only while none of them is running.
 async void CleanCache(){
 cleaning=true;Refresh();var folder=Component(0);
 try{await Task.Run(()=>Fetch.CleanCache(folder));}catch(Exception){}
 cleaning=false;cleaned=true;Run();}
 void Run(){
 if(closing)return;
 bool ready=cleaned;cleaned=false;
 if(cleaning){Refresh();return;}
 if(!ready&&!installing&&cfg.Jobs.Any(x=>x.State==5)&&!cfg.Jobs.Any(x=>x.State==1||x.Proc!=null)){CleanCache();return;}
 while(!installing&&cfg.Jobs.Count(x=>x.State==1)<Limit()){
 var j=cfg.Jobs.FirstOrDefault(x=>x.State==5&&!Clash(x));if(j==null)break;Start(j);}
 Refresh();}
 string Arguments(Job j){
 string limit=j.Quality==0?"":" -S res:"+resolutions[j.Quality];
 string ff=File.Exists(Path.Combine(Component(1),"ffmpeg.exe"))?" --ffmpeg-location "+Q(Path.Combine(Component(1),"ffmpeg.exe")):"";
 string deno=File.Exists(Path.Combine(Component(2),"deno.exe"))?" --js-runtimes "+Q("deno:"+Path.Combine(Component(2),"deno.exe")):"";
 return "--ignore-config --no-playlist --no-simulate --no-overwrites --continue --progress --newline --encoding utf-8 --windows-filenames --trim-filenames 170 "+
 "--print "+Q("before_dl:PICS%(thumbnails.:.url)j")+" --print "+Q("before_dl:CHAN%(channel|)j")+" --print "+Q("before_dl:META%(title)j|%(resolution)s|%(duration_string)s|%(thumbnail)s")+" --print "+Q("after_move:FILE%(filepath)s")+
 " --progress-template "+Q("download:PROG%(progress._percent_str)s|%(progress.downloaded_bytes)s|%(progress.total_bytes)s|%(progress.total_bytes_estimate)s|%(progress.speed)s|%(progress.eta)s")+
 ff+deno+limit+" -P "+Q(j.Dir.Replace("%","%%")+"\\.")+" -o "+Q(OutputName(j))+" -- "+Q(j.Url);}
 static double Number(string s){double n;return double.TryParse(s.Trim().TrimEnd('%'),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out n)&&!double.IsNaN(n)&&!double.IsInfinity(n)?n:-1;}
 void SetThumb(Job j,string[] list){
 var url=Fetch.PickImage(list);if(url==null)return;
 if(j.Thumb!=url){j.Thumb=url;j.Art=null;j.ArtNext=DateTime.MinValue;}Thumb(j);}
 void LineReceived(Job j,string line){
 if(line.StartsWith("META")){var a=line.Substring(4).Split('|');if(a.Length>=4){j.Title=json.Deserialize<string>(string.Join("|",a.Take(a.Length-3)));j.Info=a[a.Length-3]+"   •   "+a[a.Length-2];if(j.Thumb==null)SetThumb(j,new[]{a.Last()});
 if(j.Proc!=null&&Clash(j)){Stop(j);j.State=5;Run();return;}}}
 else if(line.StartsWith("CHAN"))j.Channel=json.Deserialize<string>(line.Substring(4));
 else if(line.StartsWith("PICS"))SetThumb(j,json.Deserialize<string[]>(line.Substring(4)));
 else if(line.StartsWith("FILE"))j.FileName=line.Substring(4);
 else if(line.StartsWith("PROG")){var a=line.Substring(4).Split('|');if(a.Length>=6){
 double p=Number(a[0]),total=Number(a[2]);if(total<=0)total=Number(a[3]);if(p>=0)j.Percent=p;
 j.Done=Math.Max(0,Number(a[1]));if(total>0){j.Total=total;j.Size=Size(total);}j.Rate=Math.Max(0,Number(a[4]));j.Eta=Math.Max(0,Number(a[5]));Totals();}}
 Update(j);}
 async void Start(Job j){
 j.State=1;j.Error=null;j.FileName=null;j.Done=j.Total=j.Rate=j.Eta=0;var proc=new Process();j.Proc=proc;
 try{
 Directory.CreateDirectory(j.Dir);var psi=new ProcessStartInfo(Path.Combine(Component(0),"yt-dlp.exe"),Arguments(j)){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=Component(0)};
 proc.StartInfo=psi;proc.Start();var err=proc.StandardError.ReadToEndAsync();string line;
 while((line=await proc.StandardOutput.ReadLineAsync())!=null)if(j.Proc==proc)try{LineReceived(j,line);}catch{}
 string errors=await err;await Task.Run(()=>proc.WaitForExit());if(j.Proc!=proc)return;
 if(proc.ExitCode!=0||!File.Exists(j.FileName))throw new Exception(string.IsNullOrWhiteSpace(errors)?"Не найден итоговый файл. Проверьте версию yt-dlp и ссылку.":errors);
 j.Size=Size(new FileInfo(j.FileName).Length);j.Fresh=true;j.State=3;j.Title=j.Title??Path.GetFileName(j.FileName);j.Percent=100;
 }catch(Exception e){if(j.Proc!=proc)return;j.Error=e.Message;j.State=4;}
 finally{proc.Dispose();}
 j.Proc=null;await Dispatcher.InvokeAsync(new Action(Run));}
 [STAThread]static int Main(string[] args){try{
 System.Net.ServicePointManager.SecurityProtocol=System.Net.SecurityProtocolType.Tls12;
 System.Threading.SynchronizationContext.SetSynchronizationContext(new System.Windows.Threading.DispatcherSynchronizationContext(System.Windows.Threading.Dispatcher.CurrentDispatcher));
 var test=args.Length>0&&args[0]=="/test";var w=new Downloader(test);if(test)w.cfg.Dir=@"C:\Users\User\Video\DownloadVideoManager";
 if(test){w.TestShots();return 0;}
 using(var m=new System.Threading.Mutex(false,@"Local\DownloadVideoUI1")){if(!m.WaitOne(0)){MessageBox.Show("Программа уже открыта.");return 0;}new Application().Run(w);}return 0;
 }catch(Exception e){if(args.Length>0)File.WriteAllText("failure.log",e.ToString());else MessageBox.Show(e.Message,"Download Video");return 1;}}
 Job Sample(int state,string title,double percent,double total,double rate,string channel="",string added=null){
 var j=new Job{State=state,Url="https://example.org/video/"+cfg.Jobs.Count,Quality=2,Dir=@"C:\Мои видео",Percent=percent,Added=added};cfg.Jobs.Add(j);LineReceived(j,"CHAN"+json.Serialize(channel));
 LineReceived(j,"META"+json.Serialize(title)+"|1920×1080|12:43|NA");double all=total*1048576,done=all*percent/100;
 if(total>0)LineReceived(j,string.Format(System.Globalization.CultureInfo.InvariantCulture,"PROG {0:0.0}%|{1:0}|{2:0}|NA|{3:0}|{4:0}",percent,done,all,rate*1048576,rate>0?(all-done)/(rate*1048576):0));return j;}
 void TestShots(){
 TestTheme();FirstRun();CheckMotion();cfg.Parallel=3;
 var first=Sample(1,"Северное побережье",46.1,210,3,"Дальние маршруты","2026-12-31 00:05:00");var second=Sample(1,"Лесные тропы",72,320,2.4,"Тихий лес","2026-12-31 00:05:00");var third=Sample(1,"Зимняя дорога",15,140,1.8,"Дальние маршруты","2026-12-31 00:06:00");
 Sample(3,"Основы монтажа. Урок 01",100,154,0);Sample(2,"Ночная съёмка в городе",46,86,0,"Городской кадр","2026-12-29 18:12:00");
 var bad=Sample(4,"Архитектура старых кварталов",0,0,0,"Городской кадр","2026-12-24 09:30:00");bad.Error="ERROR: [generic] Нет ответа от сайта";Sample(5,"Путешествие в горы",0,180,0,"Дальние маршруты","2026-12-30 21:40:00");
 if(first.Percent!=46.1||Valid("file:///C:/test")||!Valid("https://example.org/?a=1&b=2")||Reason(bad.Error)!="Нет ответа от сайта")throw new Exception("Test");
 ApplyTheme(1,false);Draw();Render("preview.png");Width=1040;Draw();Render("small.png");Width=1260;ApplyTheme(2,false);Draw();Render("dark.png");
 Prefs();Render("updates-dark.png");ApplyTheme(1,false);Render("updates.png");inPrefs=false;
 cfg.Jobs.Remove(second);cfg.Jobs.Remove(third);cfg.Parallel=1;Draw();Render("single.png");cfg.Jobs.Clear();Draw();Render("empty.png");}
}
