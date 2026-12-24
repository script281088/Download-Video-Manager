using System.Windows.Media.Imaging;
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
 static readonly string Agent="DownloadVideoManager/"+typeof(Fetch).Assembly.GetName().Version.ToString(3);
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
 static string Repo(int i,string c){return i==0?"yt-dlp/yt-dlp"+(c=="stable"?"":"-"+c+"-builds"):i==1?(c=="master"?"yt-dlp/FFmpeg-Builds":"FFmpeg-Builds/FFmpeg-Builds"):"denoland/deno";}
 static string Base(string repo,int i){return "https://github.com/"+repo+(i==1?"/releases/download/latest/":"/releases/latest/download/");}
 // Published checksum lists have no request limit, unlike the GitHub API.
 public static Release Listed(string data,string repo,int i){
  string url=Base(repo,i);var list=new List<Asset>();
  Action<string,string> add=(name,hash)=>list.Add(new Asset{name=name,digest="sha256:"+hash.ToLowerInvariant(),browser_download_url=url+name});
  foreach(Match m in Regex.Matches(data,@"(?im)^([0-9a-f]{64})[ \t]+\*?([\w.+-]+)[ \t]*\r?$"))add(m.Groups[2].Value,m.Groups[1].Value);
  if(i==2&&list.Count==0){var m=Regex.Match(data,@"(?im)^Hash[ \t]*:[ \t]*([0-9a-f]{64})[ \t]*\r?$");if(m.Success)add(DenoFile,m.Groups[1].Value);}
  if(list.Count==0)throw new Exception("В релизе нет контрольных сумм SHA-256.");
  return new Release{assets=list.ToArray()};
 }
 static Release Api(WebClient web,string repo,int i,string c){
  string key=repo+"/"+c;
  Tuple<DateTime,Release> hit;
  if(cache.TryGetValue(key,out hit)&&hit.Item1>DateTime.UtcNow){Log(i,c,"Версия получена из кеша");return hit.Item2;}
  if(DateTime.UtcNow<retryUtc){Log(i,c,blocked);throw new Exception(blocked);}
  try{
   string raw=web.DownloadString("https://api.github.com/repos/"+repo+"/releases/"+(i==1?"tags/latest":"latest"));
   var release=new JavaScriptSerializer{MaxJsonLength=32000000}.Deserialize<Release>(raw);
   Pick(release,i,c);
   cache[key]=Tuple.Create(DateTime.UtcNow.AddMinutes(10),release);
   return release;
  }catch(WebException e){string reason=Explain(e,true);Log(i,c,reason);throw new Exception(reason);}
 }
 static Release Lookup(WebClient web,string repo,int i,string c){
  try{
   var release=Listed(web.DownloadString(Base(repo,i)+(i==0?"SHA2-256SUMS":i==1?"checksums.sha256":DenoFile+".sha256sum")),repo,i);
   Pick(release,i,c);Log(i,c,"GitHub Releases • получена SHA-256");return release;
  }catch(WebException e){Log(i,c,Explain(e,false));}
  catch(InvalidOperationException){Log(i,c,"В списке SHA-256 нет нужного файла");}
  return Api(web,repo,i,c);
 }

 public class Release{public string tag_name{get;set;}public Asset[] assets{get;set;}}
 public class Asset{public string name{get;set;}public string digest{get;set;}public string browser_download_url{get;set;}public string updated_at{get;set;}}
 public static string[][] Channels={new[]{"stable","nightly","master"},new[]{"master","release"},new[]{"stable","lts","rc","canary"}};
 public static string[] Names={"yt-dlp","FFmpeg + FFprobe","Deno"};
 public static string[] Files={"yt-dlp.exe","ffmpeg.exe","deno.exe"};
 const string DenoFile="deno-x86_64-pc-windows-msvc.zip";
 // SHA-256 of the archives in the installer. yt-dlp is a single file and is hashed directly.
 static readonly string[] Packages={null,"sha256:51ae6b6504f94d19d21c76995dfa990866bd145bd95789ef24ec46aca8bcbf21","sha256:a450f28de01bcad49005eb4a1963883e871c19a0a1f642292882e5d079f3482d"};
 public static string[] Versions={"2026.12.12","N-130574 · 22.12.26","2.9.10"};
 public static string Root=Path.Combine(Paths.Profile,"components");
 public static string Built=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"bin");
 public static string Active(int i){
 var p=Path.Combine(Root,i+".active");if(File.Exists(p)){var id=File.ReadAllText(p);if(Regex.IsMatch(id,"^[0-9a-f]{32}$")){var dir=Path.Combine(Root,id);if(File.Exists(Path.Combine(dir,Files[i]))&&(i!=1||File.Exists(Path.Combine(dir,"ffprobe.exe"))))return dir;}}return Built;}
 public static string Current(int i){string path=Active(i);if(path==Built||!File.Exists(Path.Combine(path,"version.txt")))return Versions[i]+"  /  "+Channels[i][0];return File.ReadLines(Path.Combine(path,"version.txt")).First();}
 // Digest of the installed package, or null when an older version of the app did not record it.
 public static string Digest(int i){
  string path=Active(i);if(i==0)return Hash(Path.Combine(path,Files[0]));if(path==Built)return Packages[i];
  var note=Path.Combine(path,"version.txt");var line=File.Exists(note)?File.ReadLines(note).Skip(1).FirstOrDefault():null;
  return line!=null&&Regex.IsMatch(line,"^sha256:[a-f0-9]{64}$")?line:null;}
// Build date of an FFmpeg package: 20261222, 22.12.26 or 2026-12-22.
 static DateTime BuiltDate(string s){
 var m=Regex.Match(s,@"(\d{4})-?(\d\d)-?(\d\d)$");if(m.Success)return new DateTime(int.Parse(m.Groups[1].Value),int.Parse(m.Groups[2].Value),int.Parse(m.Groups[3].Value));
 m=Regex.Match(s,@"(\d\d)\.(\d\d)\.(\d\d)$");return m.Success?new DateTime(2000+int.Parse(m.Groups[3].Value),int.Parse(m.Groups[2].Value),int.Parse(m.Groups[1].Value)):DateTime.MinValue;}
 // Decides whether to offer an update. When versions cannot be compared, the update is offered.
 public static bool Newer(int i,string current,string channel,string found){
 var now=current.Split(new[]{"  /  "},StringSplitOptions.None);if(now.Length>1&&now[1]!=channel)return true;
 if(i==1)return BuiltDate(found)>BuiltDate(now[0]).AddDays(1);
 return found.TrimStart('v')!=now[0].TrimStart('v');}
 public static string Label(int i,string channel,string found){return i==1?"от "+BuiltDate(found).ToString("dd.MM.yyyy"):found.TrimStart('v');}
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
 // yt-dlp lists pictures from worst to best and prefers WebP, which Windows may be unable to open.
 public static string PickImage(string[] list){
  if(list==null)return null;var urls=list.Where(u=>u!=null&&u.StartsWith("https://")).ToArray();if(urls.Length==0)return null;
  var tube=urls.Select(u=>Regex.Match(u,@"^https://i\d*\.ytimg\.com/vi(?:_webp)?/([\w-]{11})/")).FirstOrDefault(m=>m.Success);
  if(tube!=null)return "https://i.ytimg.com/vi/"+tube.Groups[1].Value+"/mqdefault.jpg";
  return urls.LastOrDefault(u=>Regex.IsMatch(u,@"^[^?#]+\.(jpe?g|png)(?:[?#]|$)",RegexOptions.IgnoreCase))??urls.Last();
 }
 public static BitmapImage Image(string url,string ffmpeg){
  Exception last=null;
  for(int n=0;n<2;n++)try{
   if(n>0)System.Threading.Thread.Sleep(2000);
   var web=(HttpWebRequest)WebRequest.Create(url);web.UserAgent=Agent;web.Timeout=web.ReadWriteTimeout=15000;
   using(var answer=web.GetResponse())using(var stream=answer.GetResponseStream())using(var data=new MemoryStream()){
    var part=new byte[65536];int size;while((size=stream.Read(part,0,part.Length))>0){data.Write(part,0,size);if(data.Length>20000000)throw new Exception("Картинка больше 20 МБ");}
    return Decode(data.ToArray(),ffmpeg);}
  }catch(Exception e){last=e;}
  Log(0,"превью",Regex.Replace(last.Message.Trim(),@"\s+"," ")+" • "+new Uri(url).Host);throw last;
 }
 public static BitmapImage Decode(byte[] data,string ffmpeg){
  try{return Bitmap(data);}catch(Exception){if(!File.Exists(ffmpeg))throw;}
  string file=Path.Combine(Path.GetTempPath(),"dvm-"+Guid.NewGuid().ToString("N")),ready=file+".jpg";
  try{File.WriteAllBytes(file,data);Exec(ffmpeg,"-v error -y -i \""+file+"\" -frames:v 1 -vf scale=640:-2 \""+ready+"\"",20000);return Bitmap(File.ReadAllBytes(ready));}
  finally{try{File.Delete(file);File.Delete(ready);}catch(IOException){}}
 }
 static BitmapImage Bitmap(byte[] data){
  using(var stream=new MemoryStream(data)){var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.DecodePixelWidth=640;b.StreamSource=stream;b.EndInit();b.Freeze();return b;}
 }
 // A failed cleanup is only logged: the download must start anyway.
 public static void CleanCache(string folder){
  try{Exec(Path.Combine(folder,Files[0]),"--ignore-config --rm-cache-dir",30000);Log(0,"кэш","Очищен");}
  catch(Exception e){Log(0,"кэш","Не очищен • "+e.Message.Trim().Split('\n').Last().Trim());}
 }
 public static string VersionOf(string exe,int i){
 string v=Exec(exe,i==0?"--ignore-config --version":i==1?"-version":"--version",30000).Split('\n')[0].Trim();
 if(i==1)v=v.Split(' ')[2];if(i==2)v=v.Split(' ')[1];if(v.Length==0)throw new Exception("Пустая версия.");return v;}
 public static string Hash(string path){using(var h=SHA256.Create())using(var f=File.OpenRead(path))return "sha256:"+BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();}
 public static Asset Pick(Release r,int i,string c){
 if(i==1&&c=="release")return r.assets.Where(a=>Regex.IsMatch(a.name,@"^ffmpeg-n\d+(\.\d+)+-latest-win64-gpl(-[\d.]+)?\.zip$")).OrderByDescending(a=>new Version(a.name.Split('-')[1].Substring(1))).First();
 return r.assets.Single(a=>a.name==(i==0?"yt-dlp.exe":i==1?"ffmpeg-master-latest-win64-gpl.zip":DenoFile));}
 static T Logged<T>(int i,string c,Func<T> work,Func<T,string> done){
  try{var result=work();Log(i,c,done(result));return result;
  }catch(WebException e){var msg=Explain(e,false);Log(i,c,msg);throw new Exception(msg);}
  catch(Exception e){Log(i,c,e.Message.Contains("SHA-256")?"Ошибка SHA-256":e.Message.StartsWith("HTTP ")?e.Message:e.GetType().Name+" • операция не завершена");throw;}
 }
 public static string Install(int i,string c,Action<string> progress){return Logged(i,c,()=>UpdateCore(i,c,progress),r=>"Установлено "+r);}
 // Returns null when the installed build is current, otherwise a label for the available one.
 public static string Check(int i,string c){return Logged(i,c,()=>CheckCore(i,c),r=>r==null?"Установлена последняя версия":"Доступна "+r);}
 static string CheckCore(int i,string c){
  if(!Channels[i].Contains(c))throw new Exception("Неизвестный канал");
  if(i==2&&c!="stable"){Exec(Path.Combine(Built,"deno.exe"),"upgrade --dry-run "+c,90000);return "сборка "+c;}
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  using(var web=new WebClient()){
   web.Headers["User-Agent"]=Agent;string repo=Repo(i,c),mine=Digest(i);
   var asset=Pick(Lookup(web,repo,i,c),i,c);
   if(mine==asset.digest)return null;
   // The API only adds a readable version. Without it the update is still available.
   string found=null;
   try{var release=Api(web,repo,i,c);found=i==1?(c=="master"?"master":Pick(release,i,c).name.Split('-')[1])+" · "+Pick(release,i,c).updated_at.Substring(0,10):release.tag_name;}catch(Exception){}
   if(found==null)return "новая сборка";
   return mine==null&&!Newer(i,Current(i),c,found)?null:Label(i,c,found);
  }
 }
 static string UpdateCore(int i,string c,Action<string> progress){
 if(!Channels[i].Contains(c))throw new Exception("Неизвестный канал");
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 string id=Guid.NewGuid().ToString("N"),dir=Path.Combine(Root,id),exe=Path.Combine(dir,Files[i]);
 bool committed=false;string digest=null;
 try{
 Directory.CreateDirectory(dir);
 if(i==2&&c!="stable"){
 var baseDeno=Path.Combine(Built,"deno.exe");
 progress("Deno • загрузка через deno upgrade");Exec(baseDeno,"upgrade --force --no-delta --output \""+exe+"\" "+c,300000);
 }else using(var web=new WebClient()){
 web.Headers["User-Agent"]=Agent;
 string repo=Repo(i,c);var release=Lookup(web,repo,i,c);
 var a=Pick(release,i,c);
 if(a.browser_download_url!=Base(repo,i)+a.name&&!a.browser_download_url.StartsWith("https://github.com/"+repo+"/releases/download/",StringComparison.OrdinalIgnoreCase)||!Regex.IsMatch(a.digest??"","^sha256:[a-f0-9]{64}$"))throw new Exception("Нет подтверждённого источника или SHA-256.");
 string file=i==0?exe:Path.Combine(dir,"archive.zip");progress("Загрузка • "+a.name);web.DownloadFile(a.browser_download_url,file);digest=a.digest;
 progress("Проверка SHA-256 и распаковка…");if(Hash(file)!=a.digest){cache.Remove(repo+"/"+c);throw new Exception("Ошибка SHA-256. Обновление отклонено, кеш очищен.");}
 if(i!=0){using(var zip=ZipFile.OpenRead(file))foreach(var n in i==1?new[]{"ffmpeg.exe","ffprobe.exe"}:new[]{"deno.exe"})zip.Entries.Single(e=>e.Name==n).ExtractToFile(Path.Combine(dir,n));File.Delete(file);}
 }
 var version=VersionOf(exe,i);if(i==1&&VersionOf(Path.Combine(dir,"ffprobe.exe"),1)!=version)throw new Exception("Разные версии FFmpeg и FFprobe");
 File.WriteAllText(Path.Combine(dir,"version.txt"),version+"  /  "+c+(digest==null?"":Environment.NewLine+digest));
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
    web.DownloadFile("https://github.com/script281088/Download-Video-Manager/releases/download/v"+ShortVersion(v)+"/"+name,path);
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
 static string ShortVersion(Version v){return v.ToString(v.Revision>0?4:v.Build>0?3:2);}
 static DockPanel Setting(string title,string about,params FrameworkElement[] controls){
 var d=new DockPanel{MinHeight=60};for(int i=controls.Length-1;i>=0;i--)Put(d,Space(controls[i],8),Dock.Right);
 var text=Stack(false,T(title,14,null,true));if(about!=null)text.Children.Add(Space(T(about,13,Muted),0,2));Put(d,text);return d;}
 static Border Ruled(UIElement child,bool last=false){return new Border{Child=child,BorderBrush=B(Line),BorderThickness=new Thickness(0,1,0,last?1:0)};}
 class Part{
 public string Found;public string State="idle";public string Error;
 public TextBlock Now=T("",13),Status=T("",14);public Button Update,Reset;public ComboBox Channel;
 }
 void Prefs(){if(prefsPage==null)prefsPage=BuildPrefs();Say("");inPrefs=true;Draw();}
 FrameworkElement BuildPrefs(){
 var p=new StackPanel{Margin=new Thickness(24,14,14,16)};
 var title=new DockPanel{Margin=new Thickness(0,0,0,10)};Put(title,T("Настройки",24,null,true),Dock.Left);Put(title,Space(T("Изменения сохраняются сразу",13,Muted),14,6));p.Children.Add(title);
 var dirText=T(cfg.Dir,14);var dirBox=Box(Space(dirText,0),Field,8);dirBox.Height=40;dirBox.Width=390;dirBox.Padding=new Thickness(12,0,12,0);dirBox.Cursor=System.Windows.Input.Cursors.Hand;
 dirBox.MouseLeftButtonUp+=(o,e)=>{try{OpenDir(cfg.Dir);}catch(Exception x){MessageBox.Show(x.Message,"Download Video");}};
 p.Children.Add(Ruled(Setting("Папка для новых загрузок","Добавленные ранее ролики сохранят свои папки",dirBox,Browse(()=>cfg.Dir,"Папка для новых загрузок",SetDestination))));
 Action limitPaint;var limit=Segments(Enumerable.Range(1,MaxParallel).Select(n=>n.ToString()).ToArray(),()=>Limit()-1,i=>SetLimit(i+1),48,out limitPaint);
 p.Children.Add(Ruled(Setting("Одновременные загрузки","Если сайт отвечает ошибками, уменьшите число",limit)));
 p.Children.Add(Ruled(Setting("Тема оформления",null,ThemeChoice(demo)),true));
 var head=new DockPanel{Margin=new Thickness(0,20,0,10)};var message=T("Проверяются только вручную",13,Muted);
 var check=Btn("Проверить обновления",()=>{});check.Margin=new Thickness(4,0,0,0);Put(head,check,Dock.Right);
 Put(head,Link("Журнал",()=>{if(!File.Exists(Fetch.LogPath)){MessageBox.Show("Записей пока нет.");return;}Process.Start("notepad.exe",Q(Fetch.LogPath));}),Dock.Right);
 Put(head,T("Обновления",18,null,true),Dock.Left);Put(head,Space(message,14,3,8));p.Children.Add(head);
 var stop=Btn("Приостановить все",PauseAll);stop.Background=stop.BorderBrush=B(Bg);stop.Margin=new Thickness(0);
 var warn=new DockPanel();Put(warn,stop,Dock.Right);Put(warn,T("Идут загрузки. Чтобы установить обновление, приостановите их."));
 var banner=Box(warn,"#DCE5FA",10);banner.Padding=new Thickness(16,6,6,6);banner.Margin=new Thickness(0,0,0,8);p.Children.Add(banner);
 var widths=new double[]{-1,216,132,186,112};
 p.Children.Add(Space(Columns(widths,T("Компонент",13,Muted),T("Установлено",13,Muted),T("Канал",13,Muted),T("Состояние",13,Muted),null),0,4,0,8));
 string[] names={"Download Video Manager","yt-dlp","FFmpeg и FFprobe","Deno"};string[] about={"Само приложение","Получает и скачивает видео","Соединяют видео и звук","Нужен для некоторых сайтов"};
 var parts=new Part[4];Version appFound=null;
 Func<bool> active=()=>cleaning||cfg.Jobs.Any(j=>j.State==1);
 Action sync=()=>{
 dirText.Text=cfg.Dir;dirBox.ToolTip="Открыть папку • "+cfg.Dir;limitPaint();bool any=false,run=active();
 for(int i=0;i<4;i++){var x=parts[i];int n=i-1;
 x.Now.Text=i==0?ShortVersion(installedApp):demo?Fetch.Versions[n]:Fetch.Current(n).Split(new[]{"  /  "},StringSplitOptions.None)[0];x.Now.ToolTip=x.Now.Text;
 if(x.Reset!=null){x.Reset.Visibility=!demo&&Fetch.Active(n)!=Fetch.Built?Visibility.Visible:Visibility.Collapsed;x.Reset.IsEnabled=!busy&&!run;x.Channel.IsEnabled=!busy;}
 bool fresh=x.State=="new";any|=fresh;x.Update.Visibility=fresh?Visibility.Visible:Visibility.Hidden;x.Update.IsEnabled=fresh&&!busy&&!run;
 x.Status.Text=x.State=="idle"?"Не проверялось":x.State=="wait"?"Проверяется…":x.State=="load"?"Устанавливается…":x.State=="same"?"Последняя версия":x.State=="done"?"Обновлено":x.State=="error"?"Ошибка":"Доступна "+x.Found;
 x.Status.ToolTip=x.State=="error"?x.Error:x.Status.Text;x.Status.Foreground=B(fresh?Blue:x.State=="done"?Good:x.State=="error"?Bad:Muted);x.Status.FontWeight=fresh||x.State=="done"||x.State=="error"?FontWeights.SemiBold:FontWeights.Normal;}
 check.IsEnabled=!busy;banner.Visibility=run&&any?Visibility.Visible:Visibility.Collapsed;};
 Action<string> tell=s=>Dispatcher.Invoke(()=>{message.Text=s;message.ToolTip=s;});
 Action<Part,Exception> fail=(x,e)=>{x.State="error";x.Error=e.Message;tell(e.Message);};
 for(int n=0;n<4;n++){int i=n,k=n-1;var x=parts[i]=new Part();
 var now=Stack(false,x.Now);FrameworkElement channel=Space(T("main"),12);
 if(i>0){
 x.Channel=new ComboBox{Width=116,Height=36,HorizontalAlignment=HorizontalAlignment.Left,ItemsSource=Fetch.Channels[k],SelectedIndex=Math.Max(0,Array.IndexOf(Fetch.Channels[k],cfg.Channel[k]))};channel=x.Channel;
 System.Windows.Automation.AutomationProperties.SetName(x.Channel,"Канал "+names[i]);
 x.Channel.SelectionChanged+=(o,e)=>{cfg.Channel[k]=(string)x.Channel.SelectedItem;x.State="idle";Save();sync();};
 x.Reset=Link("Вернуть встроенную версию",()=>{if(cfg.Jobs.Any(j=>j.Proc!=null))return;Fetch.Reset(k);x.Channel.SelectedIndex=0;x.State="idle";Save();sync();});
 x.Reset.Content=T("Вернуть встроенную версию",13,Blue);x.Reset.Height=20;x.Reset.Padding=new Thickness(0);x.Reset.HorizontalAlignment=HorizontalAlignment.Left;now.Children.Add(x.Reset);}
 x.Update=Btn("Обновить",()=>{},"",true);x.Update.Width=112;x.Update.Padding=x.Update.Margin=new Thickness(0);
 x.Update.Click+=async(o,e)=>{
 if(busy||active())return;busy=installing=true;x.State="load";sync();
 try{
 if(i==0){tell("Загрузка установщика и проверка SHA-256…");var path=await Task.Run(()=>GetInstaller(appFound));
 if(Process.Start(new ProcessStartInfo(path){UseShellExecute=true})==null)throw new Exception("Не удалось запустить установщик.");busy=false;Close();return;}
 string c=cfg.Channel[k];await Task.Run(()=>Fetch.Install(k,c,tell));x.State="done";tell("Установлено • "+names[i]);
 }catch(Exception ex){fail(x,ex);}
 finally{busy=installing=false;sync();}
 Run();};
 var row=Columns(widths,Space(Stack(false,T(names[i],14,null,true),Space(T(about[i],13,Muted),0,2)),0,0,12),Space(now,0,0,12),channel,Space(x.Status,0,0,12),x.Update);row.Height=61;p.Children.Add(Ruled(row));}
 check.Click+=async(o,e)=>{
 if(busy)return;busy=true;int errors=0,found=0;
 for(int i=0;i<4;i++)parts[i].State="wait";sync();
 try{for(int n=0;n<4;n++){int i=n;var x=parts[i];tell("Проверка • "+names[i]);
 try{
 if(i==0){var v=await Task.Run(()=>CheckApp());bool newer=v>installedApp;appFound=newer?v:null;x.Found=ShortVersion(v);x.State=newer?"new":"same";}
 else{string c=cfg.Channel[i-1];x.Found=await Task.Run(()=>Fetch.Check(i-1,c));x.State=x.Found==null?"same":"new";}
 if(x.State=="new")found++;
 }catch(Exception ex){errors++;fail(x,ex);}sync();}}
 finally{busy=false;if(errors==0)tell(found>0?"Найдены обновления":"Установлены последние версии");sync();}};
 if(demo){string[] sample={"same","new","same","same"};for(int i=0;i<4;i++)parts[i].State=sample[i];parts[1].Found="2026.12.20";}
 prefsSync=sync;sync();
 return new ScrollViewer{Content=p,Focusable=false,VerticalScrollBarVisibility=ScrollBarVisibility.Visible,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};}
}
