using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Text;
partial class Downloader {
 class OfflineTest {
 [STAThread] public static int Main(){
 try{
 var dir=File.ReadAllText("last-test.txt");var bin=Path.Combine(dir,"bin");var w=new Downloader(true);w.cfg.Tools=bin;
 string[] versions={"2026.12.12","N-130574-gcd228d5f72-20261222","2.9.10"};
 for(int n=0;n<3;n++)if(Fetch.VersionOf(Path.Combine(bin,Fetch.Files[n]),n)!=versions[n])throw new Exception("Wrong version");
 if(Fetch.VersionOf(Path.Combine(bin,"ffprobe.exe"),1)!=versions[1])throw new Exception("Wrong FFprobe");
 var release=new Fetch.Release{assets=new[]{"yt-dlp.exe","ffmpeg-n8.1-latest-win64-gpl-8.1.zip","ffmpeg-n9.1-latest-win64-gpl-9.1.zip","ffmpeg-master-latest-win64-gpl.zip","deno-x86_64-pc-windows-msvc.zip"}.Select(x=>new Fetch.Asset{name=x}).ToArray()};
 if(!Fetch.Pick(release,1,"release").name.StartsWith("ffmpeg-n9.1")||!Fetch.Pick(release,1,"master").name.Contains("master")||Fetch.Pick(release,0,"nightly").name!="yt-dlp.exe"||!Fetch.Pick(release,2,"stable").name.StartsWith("deno-"))throw new Exception("Selection");
 var j=new Job{Dir=Path.GetFullPath("Проверка "+Guid.NewGuid().ToString("N")),Url="https://example.org/video"};
 var args=w.Arguments(j);args=args.Substring(0,args.LastIndexOf(" -- "))+ " --enable-file-urls --load-info-json "+Q(Path.GetFullPath("sample.json"));
 using(var p=Process.Start(new ProcessStartInfo(Path.Combine(bin,"yt-dlp.exe"),args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,StandardOutputEncoding=Encoding.UTF8})){
 string s;while((s=p.StandardOutput.ReadLine())!=null){w.LineReceived(j,s);Console.WriteLine(s);}
 p.WaitForExit();if(p.ExitCode!=0||j.Percent!=100||!File.Exists(j.FileName)||Fetch.Hash(j.FileName)!=Fetch.Hash("sample.mp4"))throw new Exception("Transfer failed");}
 Console.WriteLine("OK");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
 }
}
