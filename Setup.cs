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
 static readonly string[] files={"DownloadVideo.exe","Uninstall.exe",@"bin\yt-dlp.exe",@"bin\ffmpeg.exe",@"bin\ffprobe.exe",@"bin\deno.exe",@"bin\FFmpeg-LICENSE.txt","Components.txt","DownloadVideo.ico"};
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
 static void Deploy(string dir,bool portable=false){
 if(Directory.Exists(dir)&&Directory.EnumerateFileSystemEntries(dir).Any())throw new Exception("Выберите пустую папку. Для переустановки сначала удалите предыдущую версию.");
 Directory.CreateDirectory(dir);Directory.CreateDirectory(Path.Combine(dir,"bin"));
 try{
 Directory.CreateDirectory(Path.Combine(dir,"licenses"));
 foreach(string n in notices)Write(Resource(Path.GetFileName(n)),Path.Combine(dir,n));
 Write(Resource("icon"),Path.Combine(dir,files[8]));Write(Resource("payload"),Path.Combine(dir,files[0]));if(!portable)Write(Resource("remove"),Path.Combine(dir,files[1]));Write(Resource("yt"),Path.Combine(dir,files[2]));Write(Resource("notes"),Path.Combine(dir,files[7]));
 using(var zip=new ZipArchive(Resource("ff"),ZipArchiveMode.Read)){
 foreach(int i in new[]{3,4,6}){var n=i==6?"LICENSE.txt":Path.GetFileName(files[i]);Write(zip.Entries.Single(e=>e.Name==n).Open(),Path.Combine(dir,files[i]));}}
 using(var zip=new ZipArchive(Resource("deno"),ZipArchiveMode.Read))Write(zip.GetEntry("deno.exe").Open(),Path.Combine(dir,files[5]));
 for(int i=0;i<4;i++)if(Hash(Path.Combine(dir,files[i+2]))!=hashes[i])throw new Exception("Неверная контрольная сумма "+files[i+2]);
 if(portable){
  Directory.CreateDirectory(Path.Combine(dir,"Data"));
  File.WriteAllText(Path.Combine(dir,"Data","appearance.txt"),mode.ToString());
  File.WriteAllText(Path.Combine(dir,"portable.flag"),"1");
 }
 }catch{Clean(dir);throw;}}
 static void Clean(string dir){
 var sub=Path.Combine(dir,"bin");if(Directory.Exists(sub))Validate(sub);
 var legal=Path.Combine(dir,"licenses");if(Directory.Exists(legal))Validate(legal);
 foreach(string f in files.Concat(notices))if(File.Exists(Path.Combine(dir,f)))File.Delete(Path.Combine(dir,f));
 foreach(string p in new[]{legal,sub,dir})if(Directory.Exists(p)&&!Directory.EnumerateFileSystemEntries(p).Any())Directory.Delete(p);}
 static void Links(string dir,bool desktop,bool remove){
 dynamic sh=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 foreach(var where in new[]{Environment.SpecialFolder.CommonPrograms,Environment.SpecialFolder.CommonDesktopDirectory}){
 if(where==Environment.SpecialFolder.CommonDesktopDirectory&&!desktop)continue;
 string p=Path.Combine(Environment.GetFolderPath(where),product+".lnk"),app=Path.Combine(dir,files[0]);
 dynamic l=sh.CreateShortcut(p);if(remove){if(File.Exists(p)&&l.TargetPath==app)File.Delete(p);}
 else{l.TargetPath=app;l.IconLocation=Path.Combine(dir,files[8])+",0";l.WorkingDirectory=dir;l.Save();}}}
 static readonly string DefaultHome=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),product);
 static void Upgrade(string dir){
  foreach(var name in new[]{"bin","licenses"})Validate(Path.Combine(dir,name));
  var stage=Path.Combine(dir,Guid.NewGuid().ToString("N"));
  var backup=Path.Combine(dir,Guid.NewGuid().ToString("N"));
  Deploy(stage);
  var saved=new System.Collections.Generic.List<string>();
  var added=new System.Collections.Generic.List<string>();
  try{
   foreach(var name in files.Concat(notices)){
    string target=Path.Combine(dir,name),copy=Path.Combine(backup,name);
    Directory.CreateDirectory(Path.GetDirectoryName(target));
    if(File.Exists(target)){
     Directory.CreateDirectory(Path.GetDirectoryName(copy));
     File.Move(target,copy);saved.Add(name);
    }
    File.Move(Path.Combine(stage,name),target);added.Add(name);
   }
  }catch(Exception e){
   foreach(var n in added)File.Delete(Path.Combine(dir,n));
   foreach(var n in saved)File.Move(Path.Combine(backup,n),Path.Combine(dir,n));
   EmptyBackup(backup);
   throw new Exception("Закройте приложение и повторите обновление. "+e.Message);
  }finally{Clean(stage);}
  EmptyBackup(backup);
 }
 static void EmptyBackup(string path){if(Directory.Exists(path))Clean(path);}
 static void Install(string dir,bool desktop){
 string old=Registered();
 if(!string.IsNullOrEmpty(old)&&!string.Equals(Validate(old),dir,StringComparison.OrdinalIgnoreCase)&&Directory.Exists(old))
  throw new Exception("Для обновления выберите текущую папку: "+old+"\nДля смены папки удалите предыдущую версию.");
 bool update=Directory.Exists(dir)&&Directory.EnumerateFileSystemEntries(dir).Any();
 if(update){
  if(File.Exists(Path.Combine(dir,"portable.flag"))||(old==null&&!(string.Equals(dir,DefaultHome,StringComparison.OrdinalIgnoreCase)&&File.Exists(Path.Combine(dir,files[0]))&&File.Exists(Path.Combine(dir,files[1])))))throw new Exception("Выберите пустую папку или папку установленной программы.");
  Upgrade(dir);
 }else Deploy(dir);
 try{using(var k=Registry.LocalMachine.CreateSubKey(key)){
 k.SetValue("DisplayName",product);k.SetValue("DisplayVersion","1.3.1");k.SetValue("InstallLocation",dir);k.SetValue("DisplayIcon",Path.Combine(dir,files[8]));k.SetValue("UninstallString",Q(Path.Combine(dir,files[1]))+" /remove");k.SetValue("EstimatedSize",460500);}
 Links(dir,desktop,false);}catch{if(update)throw;try{Links(dir,true,true);}catch{}Registry.LocalMachine.DeleteSubKeyTree(key,false);Clean(dir);throw;}}
 static void Empty(string dir){
  if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
 }
 static void CleanProfile(string dir){
  if(!Directory.Exists(dir))return;
  Validate(dir);
  var root=Path.Combine(dir,"components");
  if(Directory.Exists(root)){
   Validate(root);
   foreach(var sub in Directory.GetDirectories(root)){
    Guid id;
    if(!Guid.TryParseExact(Path.GetFileName(sub),"N",out id))continue;
    Validate(sub);
    foreach(var f in new[]{"yt-dlp.exe","ffmpeg.exe","ffprobe.exe","deno.exe","version.txt","archive.zip"})File.Delete(Path.Combine(sub,f));
    Empty(sub);
   }
   foreach(var tmp in Directory.GetFiles(root,"*.tmp")){
    Guid id;if(Guid.TryParseExact(Path.GetFileNameWithoutExtension(tmp),"N",out id))File.Delete(tmp);
   }
   foreach(var f in new[]{"0.active","1.active","2.active"})File.Delete(Path.Combine(root,f));
   Empty(root);
  }
  foreach(var f in new[]{"queue.json","queue.json.new","appearance.txt","updates.log"})File.Delete(Path.Combine(dir,f));
  Empty(dir);
 }
 static string RegisteredTarget(){
  string dir=Validate(Registered()??"");
  if(!File.Exists(Path.Combine(dir,files[1]))||Hash(self)!=Hash(Path.Combine(dir,files[1])))throw new Exception("Не удалось подтвердить путь установки.");
  return dir;
 }
 static int MachineRemove(){
  var dir=RegisteredTarget();
  if(MessageBox.Show("Удалить "+product+" из "+dir+"?\nБудут удалены настройки, очередь и обновления текущего пользователя. Видео и другие пользовательские файлы сохранятся.",product,MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return 2;
  Links(dir,true,true);Clean(dir);Registry.LocalMachine.DeleteSubKeyTree(key,false);
  return 0;
 }
 static void Remove(){
  string dir=RegisteredTarget();
  using(var proc=Process.Start(new ProcessStartInfo(self,"/machine"){UseShellExecute=true,Verb="runas",WorkingDirectory=Path.GetTempPath()})){
   proc.WaitForExit();if(proc.ExitCode!=0)return;
  }
  CleanProfile(Paths.Installed);
  var left=new[]{dir,Paths.Installed}.Where(Directory.Exists).ToArray();
  MessageBox.Show("Программа удалена."+(left.Length>0?"\nСохранены папки с дополнительными файлами:\n"+string.Join("\n",left):""),product);
 }
 static string Home;
 bool portable;
 RadioButton portableChoice;
 bool working;TextBox folder;CheckBox shortcut;Button start;TextBlock desc;
 FrameworkElement ComponentHelp(){
  var row=Stack(true);
  Action<string,string> add=(name,info)=>{
   var help=Btn("?",()=>MessageBox.Show(this,info,name,MessageBoxButton.OK,MessageBoxImage.Information));
   help.ToolTip=info;help.Height=25;help.Width=25;help.Padding=new Thickness(0);
   System.Windows.Automation.AutomationProperties.SetName(help,"Справка: "+name);
   row.Children.Add(T(name,14,Blue));row.Children.Add(Space(help,6,0,18));
  };
  add("yt-dlp","Получает сведения о видео по ссылке, выбирает доступные потоки с учётом заданного качества и скачивает их.");
  add("FFmpeg","Объединяет видео и звук, если сайт передаёт их отдельно. Сохраняет результат в итоговый медиафайл.");
  add("FFprobe","Анализирует медиафайл и определяет длительность, разрешение и параметры звуковых и видеодорожек.");
  add("Deno","Среда выполнения JavaScript. Помогает yt-dlp обрабатывать сценарии некоторых сайтов, в том числе YouTube, для получения ссылок на доступные форматы.");
  return row;
 }
 void Page(bool done){
 Title="Установка "+product;
 var badge=(FrameworkElement)(done?Confirm(56):Logo(56));
 var top=Box(Stack(true,badge,Space(Stack(false,T(done?(portable?"Портативная версия готова":"Установка завершена"):product,23,null,true),Space(T("Версия 1.3.1   •   Windows x64   •   Автономная установка",13,Muted),0,4)),16)),"#E3EDFF",0,26);
 var p=Stack(false);p.VerticalAlignment=VerticalAlignment.Top;
 var bar=Stack(true);bar.HorizontalAlignment=HorizontalAlignment.Right;
 if(!done){
 p.Children.Add(Space(ThemePicker(true),0,0,0,16));
 var installed=new RadioButton{Content="Установка",Foreground=B(Ink),IsChecked=true};
 portableChoice=new RadioButton{Content="Портативная версия",Foreground=B(Ink)};
 p.Children.Add(Space(Stack(true,installed,Space(portableChoice,26)),0,0,0,17));
 var label=T("Папка установки",16,null,true);p.Children.Add(label);
 folder=new TextBox{Text=Home,Height=36,VerticalContentAlignment=VerticalAlignment.Center,Padding=new Thickness(9,0,9,0),BorderBrush=B(Line)};
 var line=new DockPanel();Put(line,Space(Btn("Обзор",()=>{using(var d=new Forms.FolderBrowserDialog{Description="Выберите пустую папку",SelectedPath=folder.Text})if(d.ShowDialog()==Forms.DialogResult.OK)folder.Text=d.SelectedPath;}),8),Dock.Right);Put(line,folder);p.Children.Add(Space(line,0,9,0,17));
 p.Children.Add(Box(Stack(false,T("Компоненты в комплекте",14,null,true),Space(ComponentHelp(),0,6)),"White",9,14));
 shortcut=new CheckBox{Content="Создать ярлык на рабочем столе",IsChecked=true};p.Children.Add(Space(shortcut,0,18,0,14));
 desc=T("Для всех пользователей   •   450 МБ   •   Потребуются права администратора",12,Muted);p.Children.Add(desc);
 start=Btn("Установить",Begin,"\uE72E",true);bar.Children.Add(start);
 var unpack=Btn("Распаковать",Begin,"\uE896",true);unpack.Visibility=Visibility.Collapsed;bar.Children.Add(unpack);
 string standard=Home,standalone=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),product+" Portable"),note=desc.Text;
 Action<bool> change=value=>{
  if(portable)standalone=folder.Text;else standard=folder.Text;
  portable=value;folder.Text=value?standalone:standard;
  label.Text=value?"Папка портативной версии":"Папка установки";
  shortcut.Visibility=value?Visibility.Hidden:Visibility.Visible;
  start.Visibility=value?Visibility.Collapsed:Visibility.Visible;
  unpack.Visibility=value?Visibility.Visible:Visibility.Collapsed;
  desc.Text=value?"Настройки в папке Data   •   Без ярлыков и регистрации в Windows":note;
 };
 portableChoice.Checked+=(o,e)=>change(true);installed.Checked+=(o,e)=>change(false);
 }else{
 p.Children.Add(T("Все четыре компонента установлены",18,null,true));
 var msg=T("Вставьте ссылку через Ctrl + V. Для смены ветки откройте «Настройки» и выберите канал для нужного компонента.",14,Muted);msg.TextWrapping=TextWrapping.Wrap;p.Children.Add(Space(msg,0,12));
 p.Children.Add(Space(Box(T(Home,13,Blue),"White",8,12),0,20));Reveal(badge,true,0);Reveal(p,false,65);
 bar.Children.Add(Btn("Запустить",()=>{Process.Start(Path.Combine(Home,files[0]));Close();},"\uE768",true));}
 bar.Children.Add(Btn(done?"Закрыть":"Отмена",Close));
 var root=new DockPanel();Put(root,top);Put(root,Box(Space(bar,0,15,16,15),"White",0),Dock.Bottom);Put(root,Space(p,26,20,26,0));Content=root;}
 async void Begin(){try{
 Home=Validate(folder.Text.Trim());working=true;IsEnabled=false;desc.Text="Распаковка и проверка контрольных сумм…";
 if(portable){await Task.Run(()=>Deploy(Home,true));Page(true);return;}
 var info=new ProcessStartInfo(self,"/install "+Q(Home)+" "+(shortcut.IsChecked==true?"1":"0")){UseShellExecute=true,Verb="runas"};
 using(var proc=Process.Start(info)){await Task.Run(()=>proc.WaitForExit());if(proc.ExitCode==0){Page(true);ApplyTheme(mode,true);}else desc.Text="Установка не завершена. Проверьте путь и повторите попытку.";}
 }catch(Exception e){desc.Text=e.Message;MessageBox.Show(e.Message,product);}finally{working=false;IsEnabled=true;}}
 static void TestRemoval(){
  var dir=Validate(Path.GetFullPath("cleanup-"+Guid.NewGuid().ToString("N")));
  Deploy(dir,true);
  var data=Path.Combine(dir,"Data");
  if(!File.Exists(Path.Combine(dir,"portable.flag"))||File.Exists(Path.Combine(dir,files[1]))||!File.Exists(Path.Combine(data,"appearance.txt")))throw new Exception("Portable layout");
  var update=Directory.CreateDirectory(Path.Combine(data,"components",Guid.NewGuid().ToString("N"))).FullName;
  File.WriteAllText(Path.Combine(update,"version.txt"),"test");
  File.WriteAllText(Path.Combine(data,"queue.json"),"{}");
  var video=Path.Combine(data,"video.mp4");File.WriteAllText(video,"keep");
  CleanProfile(data);
  if(File.ReadAllText(video)!="keep"||Directory.Exists(update))throw new Exception("Profile cleanup");
  File.Delete(video);CleanProfile(data);
  File.Delete(Path.Combine(dir,"portable.flag"));File.WriteAllText(Path.Combine(dir,files[1]),"test");
  var custom=Path.Combine(dir,"custom.txt");File.WriteAllText(custom,"keep");
  Clean(dir);if(File.ReadAllText(custom)!="keep")throw new Exception("User files");
  File.Delete(custom);Clean(dir);if(Directory.Exists(dir))throw new Exception("Directory remains");
 }
 [STAThread]static int Main(string[] a){
 bool test=a.Length>0&&a[0]=="/test";
 try{
 if(a.Length==3&&a[0]=="/install"){if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))throw new Exception("Нет прав администратора.");Install(Validate(a[1]),a[2]=="1");return 0;}
 if(a.Length==1&&a[0]=="/remove"){
 if(!string.Equals(self,Path.Combine(Registered()??"",files[1]),StringComparison.OrdinalIgnoreCase))throw new Exception("Путь не совпадает с зарегистрированным.");
 Directory.SetCurrentDirectory(Path.GetTempPath());
 string tmp=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".exe");File.Copy(self,tmp);Process.Start(new ProcessStartInfo(tmp,"/finish "+Process.GetCurrentProcess().Id){UseShellExecute=false,WorkingDirectory=Path.GetTempPath()});return 0;}
 if(a.Length==1&&a[0]=="/machine")return MachineRemove();
 if(a.Length==2&&a[0]=="/finish"){try{Process.GetProcessById(int.Parse(a[1])).WaitForExit(5000);}catch{}Remove();return 0;}
 Home=test?DefaultHome:(Registered()??DefaultHome);
 var w=new Setup{Width=596,Height=596,ResizeMode=ResizeMode.CanMinimize};w.Closing+=(o,e)=>e.Cancel=w.working;if(test)ApplyTheme(1,false);w.Page(false);
 if(test){w.Render("setup.png");ApplyTheme(2,false);w.Page(false);w.Render("setup-dark.png");w.portableChoice.IsChecked=true;w.folder.Text=@"C:\Users\User\Desktop\Download Video Manager Portable";w.Render("portable.png");TestRemoval();w.Page(true);w.Render("complete.png");var dir=Validate(Path.GetFullPath("test install "+Guid.NewGuid().ToString("N")));Deploy(dir);File.WriteAllText(Path.Combine(dir,"keep.mp4"),"user");File.WriteAllText(Path.Combine(dir,files[0]),"old");Upgrade(dir);if(File.ReadAllText(Path.Combine(dir,"keep.mp4"))!="user")throw new Exception("Upgrade");File.Copy(Path.Combine(dir,files[0]),"payload.test",true);File.WriteAllText("last-test.txt",dir);return 0;}
 w.ShowDialog();return 0;
 }catch(Exception e){if(test)File.WriteAllText("failure.log",e.ToString());else MessageBox.Show(e.Message,product);return 1;}}
}

