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
using System.Collections.Generic;
class Fetch{
 static readonly Dictionary<string,Tuple<DateTime,Release>> cache=new Dictionary<string,Tuple<DateTime,Release>>();
 static DateTime retryUtc;
 static string blocked;
 public static readonly string LogPath=Path.Combine(Paths.Profile,"updates.log");
 static void Log(int i,string c,string message){
  try{
   Directory.CreateDirectory(Paths.Profile);
   if(File.Exists(LogPath)&&new FileInfo(LogPath).Length>524288)File.Delete(LogPath);
   File.AppendAllText(LogPath,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+" "+Names[i]+" / "+c+" | "+message+Environment.NewLine);
  }catch(IOException){}catch(UnauthorizedAccessException){}
 }
 public static string Describe(int code,WebHeaderCollection h,bool api,string body){
  bool limit=h["X-RateLimit-Remaining"]=="0"||code==429||h["Retry-After"]!=null||body.IndexOf("rate limit",StringComparison.OrdinalIgnoreCase)>=0;
  string msg="HTTP "+code+" • "+(api?"GitHub API":"Файл релиза")+" • ";
  if(!limit)return msg+(code==403?"Доступ запрещён. Сервер не подтвердил исчерпание лимита.":"Ошибка запроса.");
  var until=DateTime.UtcNow.AddMinutes(1);long n;
  if(long.TryParse(h["Retry-After"],out n)&&n>0&&n<31536000)until=DateTime.UtcNow.AddSeconds(n);
  else if(h["X-RateLimit-Remaining"]=="0"&&long.TryParse(h["X-RateLimit-Reset"],out n)&&n>0&&n<253402300799L)until=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(n);
  msg+="Лимит запросов. Повторите после "+until.ToLocalTime().ToString("dd.MM.yyyy HH:mm:ss")+" (местное время).";
  if(api){retryUtc=until;blocked=msg;}
  return msg;
 }
 static string Explain(WebException e,bool api){
  using(var response=e.Response as HttpWebResponse){
   if(response==null)return (api?"GitHub API":"Файл релиза")+" • "+e.Status;
   string body="";
   try{using(var reader=new StreamReader(response.GetResponseStream())){var buf=new char[4096];body=new string(buf,0,reader.Read(buf,0,buf.Length));}}catch{}
   return Describe((int)response.StatusCode,response.Headers,api,body);
  }
 }
 static Release Lookup(WebClient web,string repo,int i,string c,bool apply,Action<string> progress){
  string key=repo+"/"+c;
  Tuple<DateTime,Release> hit;
  if(cache.TryGetValue(key,out hit)&&hit.Item1>DateTime.UtcNow){Log(i,c,"Версия получена из кеша");return hit.Item2;}
  string reason=blocked;bool native=false;
  if(DateTime.UtcNow>=retryUtc){
   try{
    string raw=web.DownloadString("https://api.github.com/repos/"+repo+"/releases/"+(i==1?"tags/latest":"latest"));
    var release=new JavaScriptSerializer{MaxJsonLength=32000000}.Deserialize<Release>(raw);
    Pick(release,i,c);
    cache[key]=Tuple.Create(DateTime.UtcNow.AddMinutes(10),release);
    return release;
   }catch(WebException e){native=e.Response==null;reason=Explain(e,true);}
  }
  Log(i,c,reason);
  if(i!=0)throw new Exception(reason);
  progress("yt-dlp • проверка через GitHub Releases");
  try{
   string url="https://github.com/"+repo+"/releases/latest/download/";
   string digest=Checksum(web.DownloadString(url+"SHA2-256SUMS"));
   var release=new Release{tag_name="Доступно через Releases",assets=new[]{new Asset{name="yt-dlp.exe",digest=digest,browser_download_url=url+"yt-dlp.exe"}}};
   if(!native)cache[key]=Tuple.Create(DateTime.UtcNow.AddMinutes(10),release);
   release.native=native&&apply;
   Log(i,c,"GitHub Releases • получена SHA-256");
   return release;
  }catch(WebException ex){throw new Exception(reason+" "+Explain(ex,false));}
 }
 public static string Checksum(string data){
  var m=Regex.Match(data,@"(?im)^([0-9a-f]{64})[ \t]+\*?yt-dlp\.exe[ \t]*\r?$");
  if(!m.Success)throw new Exception("В SHA2-256SUMS нет контрольной суммы yt-dlp.exe.");
  return "sha256:"+m.Groups[1].Value.ToLowerInvariant();
 }
 static void Download(WebClient web,Release release,Asset a,string file,string c,Action<string> progress){
  if(release.native){
   progress("yt-dlp • штатное обновление временной копии");
   File.Copy(Path.Combine(Built,"yt-dlp.exe"),file);
   try{
    Exec(file,"--ignore-config --no-plugin-dirs --update-to "+c,120000);
    if(Hash(file)==a.digest)return;
   }catch(Exception){Log(0,c,"Штатное обновление не завершено");}
   File.Delete(file);
  }
  web.DownloadFile(a.browser_download_url,file);
 }

 public class Release{[ScriptIgnore]public bool native;public string tag_name{get;set;}public Asset[] assets{get;set;}}
 public class Asset{public string name{get;set;}public string digest{get;set;}public string browser_download_url{get;set;}public string updated_at{get;set;}}
 public static string[][] Channels={new[]{"stable","nightly","master"},new[]{"master","release"},new[]{"stable","lts","rc","canary"}};
 public static string[] Names={"yt-dlp","FFmpeg + FFprobe","Deno"};
 public static string[] Files={"yt-dlp.exe","ffmpeg.exe","deno.exe"};
 public static string[] Versions={"2026.12.12","N-130574 · 22.12.26","2.9.10"};
 public static string Root=Path.Combine(Paths.Profile,"components");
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
  try{
   var result=UpdateCore(i,c,apply,progress);
   Log(i,c,apply?"Установлено "+result:"Проверка завершена");return result;
  }catch(WebException e){var msg=Explain(e,false);Log(i,c,msg);throw new Exception(msg);}
  catch(Exception e){Log(i,c,e.Message.Contains("SHA-256")?"Ошибка SHA-256":e.Message.StartsWith("HTTP ")?e.Message:e.GetType().Name+" • операция не завершена");throw;}
 }
 static string UpdateCore(int i,string c,bool apply,Action<string> progress){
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
 web.Headers["User-Agent"]="DownloadVideoManager/1.3.2";
 string repo=i==0?"yt-dlp/yt-dlp"+(c=="stable"?"":"-"+c+"-builds"):i==1?(c=="master"?"yt-dlp/FFmpeg-Builds":"FFmpeg-Builds/FFmpeg-Builds"):"denoland/deno";
 var release=Lookup(web,repo,i,c,apply,progress);
 var a=Pick(release,i,c);
 if(!(i==0&&a.browser_download_url=="https://github.com/"+repo+"/releases/latest/download/yt-dlp.exe")&&!a.browser_download_url.StartsWith("https://github.com/"+repo+"/releases/download/",StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(a.digest??"","^sha256:[a-f0-9]{64}$"))throw new Exception("Нет подтверждённого источника или SHA-256.");
 if(!apply)return i==1?(c=="master"?"master":a.name.Split('-')[1])+" · "+a.updated_at.Substring(0,10):release.tag_name;
 string file=i==0?exe:Path.Combine(dir,"archive.zip");progress("Загрузка • "+a.name);Download(web,release,a,file,c,progress);
 progress("Проверка SHA-256 и распаковка…");if(Hash(file)!=a.digest){cache.Remove(repo+"/"+c);throw new Exception("Ошибка SHA-256. Обновление отклонено, кеш очищен.");}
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
 static readonly Version installedApp=typeof(Downloader).Assembly.GetName().Version;
 static Version availableApp;
 static DateTime nextAppCheck;
 static Version ParseAppVersion(string line){
  var m=Regex.Match(line??"", @"^Download Video Manager (\d+\.\d+(?:\.\d+){0,2})(?:\s|$)");
  Version v;
  if(!m.Success||!Version.TryParse(m.Groups[1].Value,out v))throw new FormatException("Не удалось определить версию в main.");
  return new Version(v.Major,v.Minor,Math.Max(0,v.Build),Math.Max(0,v.Revision));
 }
 static string InstallerName(Version v){return "DVM-"+v.ToString(v.Revision==0?3:4)+"-Setup-x64.exe";}
 static string InstallerDigest(string sums,string name){
  foreach(string line in sums.Split('\n')){
   var parts=Regex.Split(line.Trim(),@"\s+");
   if(parts.Length==2&&parts[1]==name&&Regex.IsMatch(parts[0],"^[a-fA-F0-9]{64}$"))return "sha256:"+parts[0].ToLowerInvariant();
  }
  throw new InvalidDataException("Нет контрольной суммы для этой версии. Повторите проверку позже.");
 }
 static string GetInstaller(Version v){
  if(v<=installedApp)throw new InvalidOperationException();
  string name=InstallerName(v),folder=Path.Combine(Path.GetTempPath(),"DVM-"+Guid.NewGuid().ToString("N"));
  using(var web=new WebClient()){
   web.Headers["User-Agent"]="DownloadVideoManager/"+installedApp.ToString(3);
   string digest=InstallerDigest(Encoding.UTF8.GetString(web.DownloadData("https://raw.githubusercontent.com/script281088/Download-Video-Manager/main/SHA256SUMS.txt")).TrimStart('﻿'),name);
   Directory.CreateDirectory(folder);
   string path=Path.Combine(folder,name);
   try{
    web.DownloadFile("https://github.com/script281088/Download-Video-Manager/releases/download/v"+v.ToString(v.Revision==0?3:4)+"/"+name,path);
    if(Fetch.Hash(path)!=digest)throw new InvalidDataException("Ошибка SHA-256. Запуск отменён.");
    return path;
   }catch{if(File.Exists(path))File.Delete(path);throw;}
  }
 }
 static Version CheckApp(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  if(availableApp!=null&&DateTime.UtcNow<nextAppCheck)return availableApp;
  var request=(HttpWebRequest)WebRequest.Create("https://raw.githubusercontent.com/script281088/Download-Video-Manager/main/Components.txt");
  request.Timeout=request.ReadWriteTimeout=12000;
  request.AllowAutoRedirect=false;
  request.UserAgent="DownloadVideoManager/"+installedApp.ToString(3);
  using(var response=(HttpWebResponse)request.GetResponse())
  using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8,true)){
   availableApp=ParseAppVersion(reader.ReadLine());
   nextAppCheck=DateTime.UtcNow.AddMinutes(10);
   return availableApp;
  }
 }
 void Prefs(){
 var p=Stack(false);var w=Dialog("Настройки",p);w.Width=732;p.Children.Add(Space(ThemePicker(demo),0,0,0,18));
 var dir=PathField(p,"Папка для новых загрузок • существующие задания сохранят свои пути",cfg.Dir);
 p.Children.Add(Space(T("Обновление приложения",18,null,true),0,2,0,9));
 var appStatus=T("Только вручную",13,Muted);appStatus.Width=300;
 var appCheck=Btn("Проверить версию",()=>{});var upgrade=Btn("Обновить",()=>{},"\uE895");
 upgrade.IsEnabled=false;upgrade.Height=appCheck.Height=30;
 Version target=null;
 var appHead=Stack(true);var appLine=Stack(true);
 var values=new[]{"Download Video Manager",installedApp.ToString(3),"main","—"};
 var avail=T("—",13,Blue);
 foreach(var title in new[]{"Приложение","Установлено","Канал","Доступно"}){
  int i=appHead.Children.Count;var label=T(title,12,Muted,true);
  var value=i==3?avail:T(values[i],14,null,i==0);
  label.Width=value.Width=new[]{210,126,110,171}[i];appHead.Children.Add(label);appLine.Children.Add(value);
 }
 p.Children.Add(Space(appHead,12,0,0,6));
 p.Children.Add(Space(Box(Stack(false,appLine,Space(Stack(true,upgrade,appCheck,Space(appStatus,8)),0,9)),"White",9,12),0,0,0,13));
 p.Children.Add(Space(T("Обновление компонентов",18,null,true),0,4,0,10));
 var msg=T("Выберите канал и нажмите «Проверить». Обновления действуют для текущего пользователя.",13,Muted);msg.TextWrapping=TextWrapping.Wrap;msg.MaxHeight=62;
 var choices=new ComboBox[3];var current=new TextBlock[3];var latest=new TextBlock[3];
 var table=Stack(false);table.HorizontalAlignment=HorizontalAlignment.Stretch;
 var head=Stack(true);foreach(var h in new[]{"Компонент","Установлено","Канал","Доступно"}){var t=T(h,12,Muted,true);t.Width=new[]{145,191,110,171}[head.Children.Count];head.Children.Add(t);}table.Children.Add(Space(head,12,0,0,6));
 Button check=null;
 Action<bool> lockUi=on=>{busy=on;upgrade.IsEnabled=!on&&target!=null;table.IsEnabled=appCheck.IsEnabled=check.IsEnabled=!on;};
 appCheck.Click+=async(o,e)=>{
  if(busy)return;
  lockUi(true);appStatus.Text="Проверка версии в main…";appStatus.ToolTip=null;
  target=null;avail.Text="—";
  try{
   var v=await Task.Run(()=>CheckApp());
   bool newer=v>installedApp;
   avail.Text=v.ToString(v.Revision==0?3:4);
   appStatus.Text=newer?"Доступна новая версия":"Новых версий нет";
   if(newer)target=v;
  }catch(Exception ex){appStatus.Text="Проверка не удалась. Подробности при наведении.";appStatus.ToolTip=ex.Message;}
  finally{lockUi(false);}
 };
 upgrade.Click+=async(o,e)=>{
  if(busy||target==null)return;
  lockUi(true);appStatus.Text="Загрузка и проверка SHA-256…";
  try{
   var path=await Task.Run(()=>GetInstaller(target));
   if(Process.Start(new ProcessStartInfo(path){UseShellExecute=true})==null)throw new Exception("Не удалось запустить установщик.");
   lockUi(false);w.Close();Close();
  }catch(Exception ex){appStatus.Text="Обновление прервано";appStatus.ToolTip=ex.Message;MessageBox.Show(w,ex.Message,"Download Video Manager");}
  finally{lockUi(false);}
 };
 Action<string> status=s=>Dispatcher.Invoke(()=>{msg.Text=s;msg.ToolTip=s;});
 Func<int,bool,Task> run=async(i,apply)=>{
 string c=(string)choices[i].SelectedItem;
 try{msg.Text="Проверка • "+Fetch.Names[i];string result=await Task.Run(()=>Fetch.ProcessUpdate(i,c,apply,status));latest[i].Text=result;latest[i].ToolTip=result;
 if(result=="Доступно через Releases")latest[i].ToolTip="GitHub API недоступен. Версия определяется после установки. Подробнее в журнале.";if(apply){current[i].Text=Fetch.Current(i);current[i].ToolTip=current[i].Text;msg.Text="Установлено • "+Fetch.Names[i]+" "+result;}}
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
 check.Click+=async(o,e)=>{lockUi(true);try{for(int n=0;n<3;n++)await run(n,false);msg.Text=latest.Any(x=>x.Text=="Ошибка")?(string)latest.First(x=>x.Text=="Ошибка").ToolTip:"Проверка завершена. Для установки нажмите «Обновить» в нужной строке.";}finally{lockUi(false);}};
 w.Closing+=(o,e)=>e.Cancel=busy;
 p.Children.Add(Stack(true,check,Btn("Журнал",()=>{if(!File.Exists(Fetch.LogPath)){MessageBox.Show("Записей пока нет.");return;}Process.Start("notepad.exe",Q(Fetch.LogPath));}),Btn("Сохранить",()=>{if(busy)return;for(int n=0;n<3;n++)cfg.Channel[n]=(string)choices[n].SelectedItem;SetDestination(dir.Text);w.Close();},"",true),Btn("Закрыть",w.Close)));
 if(demo){var outer=new Grid();w.Content=null;outer.Children.Add(p);w.Content=outer;w.SizeToContent=SizeToContent.Manual;w.Height=825;w.Render(Dark?"updates-dark.png":"updates.png");return;}
 w.SizeToContent=SizeToContent.Manual;w.Height=Math.Min(868,SystemParameters.WorkArea.Height);var content=(FrameworkElement)w.Content;w.Content=null;w.Content=new ScrollViewer{Content=content,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};w.ShowDialog();}
}
