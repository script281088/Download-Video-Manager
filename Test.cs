using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
partial class Downloader {
 class Verify{
 [STAThread] public static int Main(){
 try{
 if(!qualityOrder.Select(id=>resolutions[id]).SequenceEqual(new[]{0,2160,1440,1080,720,480})||resolutions[2]!=1080||resolutions[5]!=1440)throw new Exception("Quality mapping");
 var sample=InstallerName(new Version(1,3,2,0));var hex=new string('a',64);
 if(sample!="DVM-1.3.2-Setup-x64.exe"||InstallerDigest(hex+"  "+sample+"\n",sample)!="sha256:"+hex)throw new Exception("Installer manifest");
 if(ShortVersion(new Version(1,4,0,0))!="1.4"||ShortVersion(new Version(1,4,1,0))!="1.4.1"||InstallerName(new Version(1,4,0,0))!="DVM-1.4.0-Setup-x64.exe")throw new Exception("Release name");
 try{InstallerDigest(hex+"  wrong.exe",sample);throw new Exception("Invalid asset accepted");}catch(System.IO.InvalidDataException){}
 if(ParseAppVersion("Download Video Manager 1.3.1 • Windows x64")!=new Version(1,3,1,0)||ParseAppVersion("Download Video Manager 1.10")<=new Version(1,9,0,0))throw new Exception("Version comparison");
 var headers=new System.Net.WebHeaderCollection();
 if(!Fetch.Describe(403,headers,true,"").Contains("Доступ запрещён"))throw new Exception("403");
 headers["X-RateLimit-Remaining"]="0";headers["X-RateLimit-Reset"]="2000000000";
 if(!Fetch.Describe(403,headers,true,"").Contains("2033"))throw new Exception("Rate reset");
 var sums=Fetch.Listed(new string('f',64)+"  yt-dlp_x86.exe\n"+new string('a',64)+" *yt-dlp.exe\r\n","yt-dlp/yt-dlp",0);var file=Fetch.Pick(sums,0,"stable");
 if(sums.assets.Length!=2||file.digest!="sha256:"+new string('a',64)||file.browser_download_url!="https://github.com/yt-dlp/yt-dlp/releases/latest/download/yt-dlp.exe")throw new Exception("Checksum");
 var builds=Fetch.Listed(new string('b',64)+"  ffmpeg-n8.1-latest-win64-gpl-8.1.zip\n"+new string('c',64)+"  ffmpeg-n9.1-latest-win64-gpl-9.1.zip\n"+new string('d',64)+"  ffmpeg-master-latest-win64-gpl.zip\n","FFmpeg-Builds/FFmpeg-Builds",1);
 if(Fetch.Pick(builds,1,"release").digest!="sha256:"+new string('c',64)||!Fetch.Pick(builds,1,"master").browser_download_url.Contains("/releases/download/latest/"))throw new Exception("FFmpeg checksums");
 if(Fetch.Pick(Fetch.Listed("\r\nAlgorithm : SHA256\r\nHash      : "+new string('E',64)+"\r\nPath      : C:\\a\r\n","denoland/deno",2),2,"stable").digest!="sha256:"+new string('e',64))throw new Exception("Deno checksum");
 var app=new Application();var w=new Downloader(true);var dir=Path.GetFullPath("work");
 w.cfg.Tools=dir;w.cfg.Dir=dir;w.cfg.Jobs.Add(new Job{Dir=dir,Url="https://example.org/error",State=5});w.cfg.Jobs.Add(new Job{Dir=dir,Url="https://example.org/?video=A&v=2",State=5});
 if(new Config().Dir!=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Video","DownloadVideoManager"))throw new Exception("Default video path");
 store=Path.Combine(dir,"profile");settings=Path.Combine(store,"queue.json");
 w.SetDestination(dir);var next=Path.Combine(dir,"video 2");w.SetDestination(next);
 var saved=json.Deserialize<Config>(File.ReadAllText(settings));
 if(!saved.FolderConfirmed||saved.Dir!=next||saved.Jobs.Any(j=>j.Dir!=dir))throw new Exception("Destination persistence");
 try{w.SetDestination("relative");throw new Exception("Relative path accepted");}
 catch(Exception ex){if(ex.Message=="Relative path accepted"||w.cfg.Dir!=next)throw;}
 if(json.Deserialize<Config>("{\"Dir\":\"C:\\\\Old\",\"FolderConfirmed\":true,\"Jobs\":[]}").Parallel!=2)throw new Exception("Limit in an old queue");
 if(Fetch.Newer(0,"2026.12.12  /  stable","stable","2026.12.12")||!Fetch.Newer(0,"2026.12.12  /  stable","stable","2026.12.20")||!Fetch.Newer(0,"2026.12.12  /  stable","nightly","2026.12.12"))throw new Exception("yt-dlp comparison");
 if(Fetch.Newer(1,"N-130574 · 22.12.26  /  master","master","master · 2026-12-22")||!Fetch.Newer(1,"N-130574-gcd228d5f72-20261222  /  master","master","master · 2026-12-28"))throw new Exception("FFmpeg comparison");
 if(Fetch.Newer(2,"2.9.10  /  stable","stable","v2.9.10")||!Fetch.Newer(2,"2.9.10  /  stable","stable","v2.10.0"))throw new Exception("Deno comparison");
 if(Fetch.PickImage(new[]{"https://i.ytimg.com/vi/abcdefghijk/default.jpg","https://i.ytimg.com/vi_webp/abcdefghijk/maxresdefault.webp"})!="https://i.ytimg.com/vi/abcdefghijk/mqdefault.jpg")throw new Exception("YouTube preview");
 if(Fetch.PickImage(new[]{"https://a.org/1.jpg?x=1","https://a.org/2.webp"})!="https://a.org/1.jpg?x=1"||Fetch.PickImage(new[]{"https://a.org/2.webp"})!="https://a.org/2.webp"||Fetch.PickImage(new[]{"NA"})!=null||Fetch.PickImage(null)!=null)throw new Exception("Preview choice");
 var old=json.Deserialize<Config>("{\"Jobs\":[{\"Url\":\"https://a.org/1\",\"Title\":\"Old.mp4\",\"State\":3}]}").Jobs[0];
 var one=new Job{Title="1",Added="2026-12-09 10:00:00"};var two=new Job{Title="2",Added="2026-12-10 09:00:00"};var three=new Job{Title="3",Added="2026-12-10 09:00:00"};var all=new[]{old,one,two,three};
 if(string.Concat(Sorted(all,true).Select(j=>j.Title))!="231Old.mp4"||string.Concat(Sorted(all,false).Select(j=>j.Title))!="123Old.mp4")throw new Exception("Sorting");
 if(Day(old.Added)!="—"||Day(one.Added)!="09-12-2026"||OutputName(old)!="%(title)s.%(ext)s"||FileTitle(new Job{Title="A",Channel="C"})!="A"||FileTitle(new Job{Title="A",Channel="C",Added=one.Added})!="C - A")throw new Exception("Date or name");
 w.search.Text="канал";if(!w.Shown(new Job{Url="https://a.org/1",Channel="Мой Канал"})||w.Shown(old))throw new Exception("Channel search");w.search.Clear();
 // Four slow jobs check the limit. Two jobs with one title must take turns.
 w.cfg.Parallel=2;foreach(var tail in new[]{"slow/1","slow/2","slow/3","same/1","same/2"})w.cfg.Jobs.Add(new Job{Dir=dir,Url="https://example.org/"+tail,Added=one.Added,State=5});
 int peak=0;
 var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(50)};var clock=System.Diagnostics.Stopwatch.StartNew();
 timer.Tick+=(o,e)=>{var a=w.cfg.Jobs[0];var b=w.cfg.Jobs[1];peak=Math.Max(peak,w.cfg.Jobs.Count(j=>j.State==1));
 if(clock.Elapsed.TotalSeconds>60||w.cfg.Jobs.All(j=>j.State==3||j.State==4)){
 timer.Stop();var states=string.Join(",",w.cfg.Jobs.Select(j=>j.State));File.WriteAllText("test.log","states "+states+" peak "+peak+" "+a.Error+" "+b.Error+" "+b.Title+" "+b.Percent+" "+b.Info+" "+string.Join(" ",w.cfg.Jobs.Skip(2).Select(j=>j.Error)));
 app.Shutdown(File.Exists(Path.Combine(dir,"clean.log"))&&!File.Exists(Path.Combine(dir,"clean.bad"))&&states=="4,3,3,3,3,3,3"&&peak==2&&b.Percent==100&&b.Info.Contains("720")&&json.Deserialize<Config>(json.Serialize(w.cfg)).Jobs.Count==7&&b.Title=="Видео | тест"&&w.cfg.Jobs.Skip(2).All(j=>j.Channel=="Канал | 1"&&!j.Title.Contains("Канал"))&&json.Deserialize<Config>(json.Serialize(w.cfg)).Jobs[2].Added==one.Added?0:1);}};
 timer.Start();w.Dispatcher.BeginInvoke(new Action(w.Run));return app.Run();
 }catch(Exception e){File.WriteAllText("test.log",e.ToString());return 2;}}
 }
}
class Stub{
 public static int Main(string[] args){
 Console.OutputEncoding=new UTF8Encoding(false);
 if(args.Contains("--rm-cache-dir")){File.AppendAllText(Directory.GetFiles(".","*.lock").Length>0?"clean.bad":"clean.log","x");Console.Error.WriteLine("Expected cleanup error");return 1;}
 if(args.Last().EndsWith("error")){Console.Error.WriteLine("Expected error");return 1;}
 var parts=args.Last().Split('/');
 if(parts.Length==5){
 if(!args.Contains("%(channel&{} - |)s%(title)s.%(ext)s"))return 3;
 Console.WriteLine("CHAN\"Канал | 1\"");
 bool same=parts[3]=="same";string name=same?"Same":"Slow "+parts[4],gate=name+".lock";
 Console.WriteLine("META\""+name+"\"|1280x720|2:12|NA");System.Threading.Thread.Sleep(500);
 if(File.Exists(gate)){Console.Error.WriteLine("Two writers");return 9;}
 File.WriteAllText(gate,"");Console.WriteLine("PROG 50.0%|52428800|104857600|NA|2097152|25");System.Threading.Thread.Sleep(700);
 var file=Path.Combine(Environment.CurrentDirectory,name+".mp4");File.WriteAllText(file,"test");File.Delete(gate);Console.WriteLine("FILE"+file);return 0;}
 if(args.Last()!="https://example.org/?video=A&v=2"||!args.Contains("--ffmpeg-location")||!args.Contains("--no-playlist")||!args.Contains("%(title)s.%(ext)s"))return 2;
 Console.WriteLine("META\"Видео | тест\"|1280x720|2:12|NA");Console.WriteLine("PROG 52.3%|54840524|104857600|NA|2097152|24");
 var p=Path.Combine(Environment.CurrentDirectory,"demo.mp4");File.WriteAllText(p,"test");Console.WriteLine("FILE"+p);return 0;}
}
