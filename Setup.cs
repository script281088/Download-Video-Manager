using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Reflection;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Security.Principal;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
class Setup:Shell{
 const string product="Download Video Manager",key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\DownloadVideoManager";
 static readonly string self=Assembly.GetExecutingAssembly().Location;
 static readonly string[] files={"DownloadVideo.exe","Uninstall.exe",@"bin\yt-dlp.exe",@"bin\ffmpeg.exe",@"bin\ffprobe.exe",@"bin\deno.exe",@"bin\FFmpeg-LICENSE.txt","Components.txt"};
 static readonly string[] notices={"LICENSE","THIRD_PARTY_NOTICES.md","SOURCE_CODE.md","BUILD.md",@"licenses\GPL-3.0.txt",@"licenses\Deno-MIT.txt",@"licenses\yt-dlp-THIRD_PARTY_LICENSES.txt",@"licenses\FFmpeg-buildconf.txt"};
 static readonly string[] hashes={"4ECF269CF8D492DF9A1E5C8B52658A2B531BB18CB7739045229707FA3D8C76B6","E596FC8C1B35D163671D1CEF7173FCCF847E5A2A1BB9FEABDA1C7986B637AF4D","54E3C7049356B6655D656CD500DEE93DB26D1AA6E31D0FA0A67595D4188150F4","428008EA031E5DE664A50D321E1F628BDE45D6D40D333E861868B1AF412340B2"};
 static string Registered(){using(var k=Registry.LocalMachine.OpenSubKey(key))return k==null?null:k.GetValue("InstallLocation") as string;}
 static string Validate(string value){
 if(!System.Text.RegularExpressions.Regex.IsMatch(value,@"^[a-zA-Z]:\\")||value.Substring(2).Contains(":"))throw new Exception("Выберите локальный диск и отдельную папку.");
 var p=Path.GetFullPath(value).TrimEnd('\\');if(p.Length<4||p.Length>190||p.EndsWith(".")||p.EndsWith(" "))throw new Exception("Недопустимый путь установки.");
 for(var d=new DirectoryInfo(p);d!=null;d=d.Parent)if(d.Exists&&(d.Attributes&FileAttributes.ReparsePoint)!=0)throw new Exception("Выберите путь без ссылок и точек подключения.");
 return p;}
 static string Hash(string path){using(var h=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
 static Stream Resource(string name){return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);}
 static void Write(Stream input,string target){using(input)using(var output=new FileStream(target,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);}
 static void Deploy(string dir){
 if(Directory.Exists(dir)&&Directory.EnumerateFileSystemEntries(dir).Any())throw new Exception("Выберите пустую папку. Для переустановки сначала удалите предыдущую версию.");
 Directory.CreateDirectory(dir);Directory.CreateDirectory(Path.Combine(dir,"bin"));
 try{
 Directory.CreateDirectory(Path.Combine(dir,"licenses"));
 foreach(string n in notices)Write(Resource(Path.GetFileName(n)),Path.Combine(dir,n));
 Write(Resource("payload"),Path.Combine(dir,files[0]));Write(Resource("remove"),Path.Combine(dir,files[1]));Write(Resource("yt"),Path.Combine(dir,files[2]));Write(Resource("notes"),Path.Combine(dir,files[7]));
 using(var zip=new ZipArchive(Resource("ff"),ZipArchiveMode.Read)){
 foreach(int i in new[]{3,4,6}){var n=i==6?"LICENSE.txt":Path.GetFileName(files[i]);Write(zip.Entries.Single(e=>e.Name==n).Open(),Path.Combine(dir,files[i]));}}
 using(var zip=new ZipArchive(Resource("deno"),ZipArchiveMode.Read))Write(zip.GetEntry("deno.exe").Open(),Path.Combine(dir,files[5]));
 for(int i=0;i<4;i++)if(Hash(Path.Combine(dir,files[i+2]))!=hashes[i])throw new Exception("Неверная контрольная сумма "+files[i+2]);
 }catch{Clean(dir);throw;}}
 static void Clean(string dir){
 var sub=Path.Combine(dir,"bin");if(Directory.Exists(sub))Validate(sub);
 var legal=Path.Combine(dir,"licenses");if(Directory.Exists(legal))Validate(legal);
 foreach(string f in files.Concat(notices))File.Delete(Path.Combine(dir,f));
 foreach(string p in new[]{legal,sub,dir})if(Directory.Exists(p)&&!Directory.EnumerateFileSystemEntries(p).Any())Directory.Delete(p);}
 static void Links(string dir,bool desktop,bool remove){
 dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 foreach(var where in new[]{Environment.SpecialFolder.CommonPrograms,Environment.SpecialFolder.CommonDesktopDirectory}){
 if(where==Environment.SpecialFolder.CommonDesktopDirectory&&!desktop)continue;
 string p=Path.Combine(Environment.GetFolderPath(where),product+".lnk"),app=Path.Combine(dir,files[0]);
 dynamic l=sh.CreateShortcut(p);if(remove){if(File.Exists(p)&&l.TargetPath==app)File.Delete(p);}
 else{l.TargetPath=app;l.WorkingDirectory=dir;l.Save();}}}
 static void Install(string dir,bool desktop){
 if(Registered()!=null)throw new Exception("Сначала удалите существующую установку Download Video Manager через параметры Windows.");
 Deploy(dir);
 try{using(var k=Registry.LocalMachine.CreateSubKey(key)){
 k.SetValue("DisplayName",product);k.SetValue("DisplayVersion","1.0");k.SetValue("InstallLocation",dir);k.SetValue("DisplayIcon",Path.Combine(dir,files[0]));k.SetValue("UninstallString",Q(Path.Combine(dir,files[1]))+" /remove");k.SetValue("EstimatedSize",460500);}
 Links(dir,desktop,false);}catch{try{Links(dir,true,true);}catch{}Registry.LocalMachine.DeleteSubKeyTree(key,false);Clean(dir);throw;}}
 static void Remove(){
 string dir=Validate(Registered()??"");if(!File.Exists(Path.Combine(dir,files[1]))||Hash(self)!=Hash(Path.Combine(dir,files[1])))throw new Exception("Не удалось подтвердить путь установки.");
 if(MessageBox.Show("Удалить "+product+" из "+dir+"?\nВидео, очередь и обновления в профиле сохранятся.",product,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
 Links(dir,true,true);Clean(dir);Registry.LocalMachine.DeleteSubKeyTree(key,false);MessageBox.Show("Программа удалена.",product);}
 bool working;TextBox folder;CheckBox shortcut;Button start;TextBlock desc;
 void Page(bool done){
 Title="Установка "+product;
 var badge=(FrameworkElement)(done?Confirm(56):Logo(56));
 var top=Box(Stack(true,badge,Space(Stack(false,T(done?"Установка завершена":product,23,null,true),Space(T("Версия 1.0   •   Windows x64   •   Автономная установка",13,Muted),0,4)),16)),"#E3EDFF",0,26);
 var p=Stack(false);p.VerticalAlignment=VerticalAlignment.Top;
 var bar=Stack(true);bar.HorizontalAlignment=HorizontalAlignment.Right;
 if(!done){
 p.Children.Add(Space(ThemePicker(false),0,0,0,16));p.Children.Add(T("Папка установки",16,null,true));
 folder=new TextBox{Text=Home,Height=36,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(9,0,9,0),BorderBrush=B(Line)};
 var line=new DockPanel();Put(line,Space(Btn("Обзор",()=>{using(var d=new Forms.FolderBrowserDialog{Description="Выберите родительскую папку для Download Video Manager"})if(d.ShowDialog()==Forms.DialogResult.OK)folder.Text=Path.GetFileName(d.SelectedPath)==product?d.SelectedPath:Path.Combine(d.SelectedPath,product);}),8),Dock.Right);Put(line,folder);p.Children.Add(Space(line,0,9,0,17));
 p.Children.Add(Box(Stack(false,T("Компоненты в комплекте",14,null,true),Space(T("yt-dlp   •   FFmpeg   •   FFprobe   •   Deno",14,Blue),0,6)),"White",9,14));
 shortcut=new CheckBox{Content="Создать ярлык на рабочем столе",IsChecked=true};p.Children.Add(Space(shortcut,0,18,0,14));
 desc=T("Для всех пользователей   •   450 МБ   •   Потребуются права администратора",12,Muted);p.Children.Add(desc);
 start=Btn("Установить",Begin,"\uE72E",true);bar.Children.Add(start);
 }else{
 p.Children.Add(T("Все четыре компонента установлены",18,null,true));
 var msg=T("Вставьте ссылку через Ctrl + V. Для смены ветки откройте «Настройки» и выберите канал для нужного компонента.",14,Muted);msg.TextWrapping=TextWrapping.Wrap;p.Children.Add(Space(msg,0,12));
 p.Children.Add(Space(Box(T(Home,13,Blue),"White",8,12),0,20));Reveal(badge,true,0);Reveal(p,false,65);
 bar.Children.Add(Btn("Запустить",()=>{Process.Start(Path.Combine(Home,files[0]));Close();},"\uE768",true));}
 bar.Children.Add(Btn(done?"Закрыть":"Отмена",Close));
 var root=new DockPanel();Put(root,top);Put(root,Box(Space(bar,0,15,16,15),"White",0),Dock.Bottom);Put(root,Space(p,26,20,26,0));Content=root;}
 async void Begin(){try{
 Home=Validate(folder.Text.Trim());working=true;IsEnabled=false;desc.Text="Распаковка и проверка контрольных сумм…";
 var info=new ProcessStartInfo(self,"/install "+Q(Home)+" "+(shortcut.IsChecked==true?"1":"0")){UseShellExecute=true,Verb="runas"};
 using(var proc=Process.Start(info)){await Task.Run(()=>proc.WaitForExit());if(proc.ExitCode==0)Page(true);else desc.Text="Установка не завершена. Проверьте путь и повторите попытку.";}
 }catch(Exception e){desc.Text=e.Message;MessageBox.Show(e.Message,product);}finally{working=false;IsEnabled=true;}}
 [STAThread]static int Main(string[] a){
 bool test=a.Length>0&&a[0]=="/test";
 try{
 if(a.Length==3&&a[0]=="/install"){if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))throw new Exception("Нет прав администратора.");Install(Validate(a[1]),a[2]=="1");return 0;}
 if(a.Length==1&&a[0]=="/remove"){
 if(!string.Equals(self,Path.Combine(Registered()??"",files[1]),StringComparison.OrdinalIgnoreCase))throw new Exception("Путь не совпадает с зарегистрированным.");
 string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".exe");File.Copy(self,tmp);Process.Start(new ProcessStartInfo(tmp,"/finish "+Process.GetCurrentProcess().Id){UseShellExecute=true,Verb="runas"});return 0;}
 if(a.Length==2&&a[0]=="/finish"){try{Process.GetProcessById(int.Parse(a[1])).WaitForExit(5000);}catch{}Remove();return 0;}
 Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),product);
 var w=new Setup{Width=596,Height=554,ResizeMode=ResizeMode.CanMinimize};w.Closing+=(o,e)=>e.Cancel=w.working;w.Page(false);
 if(test){ApplyTheme(1,false);w.Render("setup.png");ApplyTheme(2,false);w.Render("setup-dark.png");w.Page(true);w.Render("complete.png");var dir=Validate(Path.GetFullPath("test install "+Guid.NewGuid().ToString("N")));Deploy(dir);File.Copy(Path.Combine(dir,files[0]),"payload.test",true);File.WriteAllText("last-test.txt",dir);return 0;}
 w.ShowDialog();return 0;
 }catch(Exception e){if(test)File.WriteAllText("failure.log",e.ToString());else MessageBox.Show(e.Message,product);return 1;}}
}

