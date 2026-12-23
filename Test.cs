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
