using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
class Fetch{
 public class Release{public string tag_name{get;set;}public Asset[] assets{get;set;}}
 public class Asset{public string name{get;set;}public string digest{get;set;}public string browser_download_url{get;set;}public string updated_at{get;set;}}
 public static string[][] Channels={new[]{"stable","nightly","master"},new[]{"master","release"},new[]{"stable","lts","rc","canary"}};
 public static string[] Names={"yt-dlp","FFmpeg + FFprobe","Deno"};
 public static string[] Files={"yt-dlp.exe","ffmpeg.exe","deno.exe"};
 public static string[] Versions={"2026.12.12","N-130574 · 22.12.26","2.9.10"};
 public static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DownloadVideo","components");
 public static string Built=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"bin");
 public static string Active(int i){
 var p=Path.Combine(Root,i+".active");if(File.Exists(p)){var id=File.ReadAllText(p);if(Regex.IsMatch(id,"^[0-9a-f]{32}$")){var dir=Path.Combine(Root,id);if(File.Exists(Path.Combine(dir,Files[i]))&&(i!=1||File.Exists(Path.Combine(dir,"ffprobe.exe"))))return dir;}}return Built;}
 public static string Current(int i){string path=Active(i);if(path==Built||!File.Exists(Path.Combine(path,"version.txt")))return Versions[i]+"  /  "+Channels[i][0];return File.ReadAllText(Path.Combine(path,"version.txt"));}
 static void Retire(string folder){
 if(folder==Built||Path.GetDirectoryName(folder)!=Root||!Regex.IsMatch(Path.GetFileName(folder),"^[0-9a-f]{32}$"))return;
 try{if((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)return;
 foreach(string f in new[]{"yt-dlp.exe","ffmpeg.exe","ffprobe.exe","deno.exe","version.txt"})File.Delete(Path.Combine(folder,f));Directory.Delete(folder);}catch(IOException){}catch(UnauthorizedAccessException){}}
 public static void Reset(int i){var old=Active(i);if(Directory.Exists(Root))File.Delete(Path.Combine(Root,i+".active"));Retire(old);}
 static string Exec(string exe,string args,int timeout){
 var psi=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardError=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=Path.GetDirectoryName(exe)};
 psi.EnvironmentVariables["NO_COLOR"]="1";
 using(var p=Process.Start(psi)){var a=p.StandardOutput.ReadToEndAsync();var b=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(timeout)){p.Kill();throw new Exception("Превышено время ожидания.");}
 string s=(a.Result+"\n"+b.Result).Trim();if(p.ExitCode!=0)throw new Exception(s);return s;}}
 public static string VersionOf(string exe,int i){
 string v=Exec(exe,i==0?"--ignore-config --version":i==1?"-version":"--version",30000).Split('\n')[0].Trim();
 if(i==1)v=v.Split(' ')[2];if(i==2)v=v.Split(' ')[1];if(v.Length==0)throw new Exception("Пустая версия.");return v;}
 public static string Hash(string path){using(var h=SHA256.Create())using(var f=File.OpenRead(path))return "sha256:"+BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
 public static Asset Pick(Release r,int i,string c){
 if(i==1&&c=="release")return r.assets.Where(a=>Regex.IsMatch(a.name,@"^ffmpeg-n\d+(\.\d+)+-latest-win64-gpl(-[\d.]+)?\.zip$")).OrderByDescending(a=>new Version(a.name.Split('-')[1].Substring(1))).First();
 return r.assets.Single(a=>a.name==(i==0?"yt-dlp.exe":i==1?"ffmpeg-master-latest-win64-gpl.zip":"deno-x86_64-pc-windows-msvc.zip"));}
 public static string ProcessUpdate(int i,string c,bool apply,Action<string> progress){
 if(!Channels[i].Contains(c))throw new Exception("Неизвестный канал");
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 string id=Guid.NewGuid().ToString("N"),dir=Path.Combine(Root,id),exe=Path.Combine(dir,Files[i]);
 bool committed=false;
 try{
 if(apply)Directory.CreateDirectory(dir);
 if(i==2&&c!="stable"){
 var baseDeno=Path.Combine(Built,"deno.exe");
 if(!apply)return Exec(baseDeno,"upgrade --dry-run "+c,90000).Replace("\r"," ").Replace("\n"," ");
 progress("Deno • загрузка через deno upgrade");Exec(baseDeno,"upgrade --force --no-delta --output \""+exe+"\" "+c,300000);
 }else using(var web=new WebClient()){
 web.Headers["User-Agent"]="DownloadVideoManager/1.0";
 string repo=i==0?"yt-dlp/yt-dlp"+(c=="stable"?"":"-"+c+"-builds"):i==1?(c=="master"?"yt-dlp/FFmpeg-Builds":"FFmpeg-Builds/FFmpeg-Builds"):"denoland/deno";
 var j=new JavaScriptSerializer{MaxJsonLength=32000000};
 var release=j.Deserialize<Release>(web.DownloadString("https://api.github.com/repos/"+repo+"/releases/"+(i==1?"tags/latest":"latest")));
 var a=Pick(release,i,c);
 if(!a.browser_download_url.StartsWith("https://github.com/"+repo+"/releases/download/",StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(a.digest??"","^sha256:[a-f0-9]{64}$"))throw new Exception("Нет подтверждённого источника или SHA-256.");
 if(!apply)return i==1?(c=="master"?"master":a.name.Split('-')[1])+" · "+a.updated_at.Substring(0,10):release.tag_name;
 string file=i==0?exe:Path.Combine(dir,"archive.zip");progress("Загрузка • "+a.name);web.DownloadFile(a.browser_download_url,file);
 progress("Проверка SHA-256 и распаковка…");if(Hash(file)!=a.digest)throw new Exception("Ошибка SHA-256");
 if(i!=0){using(var zip=ZipFile.OpenRead(file))foreach(var n in i==1?new[]{"ffmpeg.exe","ffprobe.exe"}:new[]{"deno.exe"})zip.Entries.Single(e=>e.Name==n).ExtractToFile(Path.Combine(dir,n));File.Delete(file);}
 }
 var version=VersionOf(exe,i);if(i==1&&VersionOf(Path.Combine(dir,"ffprobe.exe"),1)!=version)throw new Exception("Разные версии FFmpeg и FFprobe");
 File.WriteAllText(Path.Combine(dir,"version.txt"),version+"  /  "+c);
 var old=Active(i);string pointer=Path.Combine(Root,i+".active"),tmp=Path.Combine(Root,id+".tmp");File.WriteAllText(tmp,id);if(File.Exists(pointer))File.Replace(tmp,pointer,null);else File.Move(tmp,pointer);committed=true;Retire(old);return version;
 }finally{if(!committed&&Directory.Exists(dir))Directory.Delete(dir,true);}
 }
}
partial class Downloader{
 string Component(int i){return demo?cfg.Tools:Fetch.Active(i);}
 void Prefs(){
 var p=Stack(false);var w=Dialog("Настройки",p);w.Width=700;p.Children.Add(Space(ThemePicker(demo),0,0,0,18));
 var dir=PathField(p,"Папка для скачанных видео",cfg.Dir);
 p.Children.Add(Space(T("Обновление компонентов",18,null,true),0,4,0,10));
 var msg=T("Выберите канал и нажмите «Проверить». Обновления действуют для текущего пользователя.",13,Muted);msg.TextWrapping=TextWrapping.Wrap;msg.MaxHeight=62;
 var choices=new ComboBox[3];var current=new TextBlock[3];var latest=new TextBlock[3];
 var table=Stack(false);table.HorizontalAlignment=HorizontalAlignment.Stretch;
 var head=Stack(true);foreach(var h in new[]{"Компонент","Установлено","Канал","Доступно"}){var t=T(h,12,Muted,true);t.Width=new[]{145,191,110,171}[head.Children.Count];head.Children.Add(t);}table.Children.Add(Space(head,12,0,0,6));
 Button check=null;
 Action<bool> lockUi=on=>{busy=on;table.IsEnabled=check.IsEnabled=!on;};
 Action<string> status=s=>Dispatcher.Invoke(()=>{msg.Text=s;msg.ToolTip=s;});
 Func<int,bool,Task> run=async(i,apply)=>{
 string c=(string)choices[i].SelectedItem;
 try{msg.Text="Проверка • "+Fetch.Names[i];string result=await Task.Run(()=>Fetch.ProcessUpdate(i,c,apply,status));latest[i].Text=result;latest[i].ToolTip=result;
 if(apply){current[i].Text=Fetch.Current(i);current[i].ToolTip=current[i].Text;msg.Text="Установлено • "+Fetch.Names[i]+" "+result;}}
 catch(Exception ex){latest[i].Text="Ошибка";latest[i].ToolTip=ex.Message;msg.Text=ex.Message;msg.ToolTip=ex.Message;}};
 for(int n=0;n<3;n++){int i=n;var name=T(Fetch.Names[i],14,null,true);name.Width=145;
 var cur=current[i]=T(demo?Fetch.Versions[i]+"  /  "+Fetch.Channels[i][0]:Fetch.Current(i),13);cur.Width=191;cur.ToolTip=cur.Text;
 var sel=choices[i]=new ComboBox{Width=96,Height=32,Padding=new Thickness(7,5,0,0),ItemsSource=Fetch.Channels[i],SelectedIndex=Math.Max(0,Array.IndexOf(Fetch.Channels[i],cfg.Channel[i]))};
 var ver=latest[i]=T("—",13,Blue);ver.Width=168;sel.SelectionChanged+=(o,e)=>{ver.Text="—";ver.ToolTip=null;};
 var update=Btn("Обновить",()=>{},"\uE895");update.Height=30;
 update.Click+=async(o,e)=>{if(cfg.Jobs.Any(x=>x.Proc!=null)){msg.Text="Сначала приостановите загрузки.";return;}
 lockUi(true);try{cfg.Channel[i]=(string)sel.SelectedItem;Save();await run(i,true);}finally{lockUi(false);}};
 var reset=Btn("Вернуть встроенную версию",()=>{if(cfg.Jobs.Any(x=>x.Proc!=null)){msg.Text="Сначала приостановите загрузки.";return;}Fetch.Reset(i);sel.SelectedIndex=0;cfg.Channel[i]=Fetch.Channels[i][0];cur.Text=Fetch.Current(i);cur.ToolTip=cur.Text;msg.Text="Используется комплект установщика • "+Fetch.Names[i];Save();});reset.Height=30;
 var line=Stack(true,name,cur,Space(sel,0,0,14),ver);table.Children.Add(Space(Box(Stack(false,line,Space(Stack(true,update,reset),0,6)),"White",9,12),0,0,0,8));}
 p.Children.Add(table);p.Children.Add(Space(msg,0,4,0,13));check=Btn("Проверить",()=>{},"\uE72C");
 check.Click+=async(o,e)=>{lockUi(true);try{for(int n=0;n<3;n++)await run(n,false);msg.Text=latest.Any(x=>x.Text=="Ошибка")?"Не все версии получены. Наведите мышь на «Ошибка» для подробностей.":"Проверка завершена. Для установки нажмите «Обновить» в нужной строке.";}finally{lockUi(false);}};
 w.Closing+=(o,e)=>e.Cancel=busy;
 p.Children.Add(Stack(true,check,Btn("Сохранить",()=>{if(busy)return;if(!Path.IsPathRooted(dir.Text))throw new Exception("Укажите полный путь.");cfg.Dir=Directory.CreateDirectory(dir.Text).FullName;for(int n=0;n<3;n++)cfg.Channel[n]=(string)choices[n].SelectedItem;Refresh();w.Close();},"",true),Btn("Закрыть",w.Close)));
 if(demo){var outer=new Grid();w.Content=null;outer.Children.Add(p);w.Content=outer;w.SizeToContent=SizeToContent.Manual;w.Height=702;w.Render(Dark?"updates-dark.png":"updates.png");return;}
 w.MaxHeight=SystemParameters.WorkArea.Height;var content=(FrameworkElement)w.Content;w.Content=null;w.Content=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};w.ShowDialog();}
}
