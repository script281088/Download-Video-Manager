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
 try{InstallerDigest(hex+"  wrong.exe",sample);throw new Exception("Invalid asset accepted");}catch(System.IO.InvalidDataException){}
 if(ParseAppVersion("Download Video Manager 1.3.1 • Windows x64")!=new Version(1,3,1,0)||ParseAppVersion("Download Video Manager 1.10")<=new Version(1,9,0,0))throw new Exception("Version comparison");
 var headers=new System.Net.WebHeaderCollection();
 if(!Fetch.Describe(403,headers,true,"").Contains("Доступ запрещён"))throw new Exception("403");
 headers["X-RateLimit-Remaining"]="0";headers["X-RateLimit-Reset"]="2000000000";
 if(!Fetch.Describe(403,headers,true,"").Contains("2033"))throw new Exception("Rate reset");
 if(Fetch.Checksum(new string('f',64)+"  yt-dlp_x86.exe\n"+new string('a',64)+" *yt-dlp.exe\r\n")!="sha256:"+new string('a',64))throw new Exception("Checksum");
 var app=new Application();var w=new Downloader(true);var dir=Path.GetFullPath("work");
 w.cfg.Tools=dir;w.cfg.Dir=dir;w.cfg.Jobs.Add(new Job{Dir=dir,Url="https://example.org/error",State=5});w.cfg.Jobs.Add(new Job{Dir=dir,Url="https://example.org/?video=A&v=2",State=5});
 if(new Config().Dir!=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Video","DownloadVideoManager"))throw new Exception("Default video path");
 store=Path.Combine(dir,"profile");settings=Path.Combine(store,"queue.json");
 w.SetDestination(dir);var next=Path.Combine(dir,"video 2");w.SetDestination(next);
 var saved=json.Deserialize<Config>(File.ReadAllText(settings));
 if(!saved.FolderConfirmed||saved.Dir!=next||saved.Jobs.Any(j=>j.Dir!=dir))throw new Exception("Destination persistence");
 try{w.SetDestination("relative");throw new Exception("Relative path accepted");}
 catch(Exception ex){if(ex.Message=="Relative path accepted"||w.cfg.Dir!=next)throw;}
 var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};int tries=0;
 timer.Tick+=(o,e)=>{var a=w.cfg.Jobs[0];var b=w.cfg.Jobs[1];if(++tries>60||b.State==3||b.State==4){
 timer.Stop();File.WriteAllText("test.log",a.State+" "+a.Error+" "+b.State+" "+b.Error+" "+b.Title+" "+b.Percent+" "+b.Info);
 app.Shutdown(a.State==4&&b.State==3&&b.Percent==100&&b.Info.Contains("720")&&json.Deserialize<Config>(json.Serialize(w.cfg)).Jobs.Count==2?0:1);}};
 timer.Start();w.Dispatcher.BeginInvoke(new Action(w.Run));return app.Run();
 }catch(Exception e){File.WriteAllText("test.log",e.ToString());return 2;}}
 }
}
class Stub{
 public static int Main(string[] args){
 Console.OutputEncoding=new UTF8Encoding(false);
 if(args.Last().EndsWith("error")){Console.Error.WriteLine("Expected error");return 1;}
 if(args.Last()!="https://example.org/?video=A&v=2"||!args.Contains("--ffmpeg-location")||!args.Contains("--no-playlist"))return 2;
 Console.WriteLine("META\"Видео | тест\"|1280x720|2:12|NA");Console.WriteLine("PROG 52.3%|100MiB|NA|2MiB/s");
 var p=Path.Combine(Environment.CurrentDirectory,"demo.mp4");File.WriteAllText(p,"test");Console.WriteLine("FILE"+p);return 0;}
}
