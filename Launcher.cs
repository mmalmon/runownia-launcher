using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;

namespace Runownia {
 public sealed class Manifest { public int sequence; public string version,protocol,url,sha256,mainSha256; public long bytes; }
 public sealed class ClientFile { public string path,sha256; public long bytes; }
 public sealed class FileIndex { public int sequence; public string archiveSha256; public ClientFile[] files; }
 public sealed class State { public string current,previous; public int highest; }
 public static class Engine {
  public const string Origin="https://runownia.master-homelab.pl";
  public static string Root=AppDomain.CurrentDomain.BaseDirectory;
  static string Home {get{return Path.Combine(Root,".runownia");}}
  static JavaScriptSerializer Json=new JavaScriptSerializer {MaxJsonLength=8388608};
  public static int ReusedFiles,DownloadedFiles;
  public static Action<string> Progress=delegate{};
  public static volatile bool Cancel;
  static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
  public static string Digest(string file){using(var s=File.OpenRead(file))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
  public static void SafeTree(string path){
   var d=new DirectoryInfo(Path.GetFullPath(path));
   while(d!=null){if(d.Exists)Require((d.Attributes&FileAttributes.ReparsePoint)==0,"Folder instalacji nie może być dowiązaniem. Wybierz zwykły folder.");d=d.Parent;}
  }
  public static void SafeFile(string path){SafeTree(Path.GetDirectoryName(path));if(File.Exists(path))Require((File.GetAttributes(path)&FileAttributes.ReparsePoint)==0,"Plik jest dowiązaniem: "+Path.GetFileName(path));}
  public static string EntryPath(string folder,string name){
   Require(name.StartsWith("Client/",StringComparison.Ordinal),"Paczka ma nieprawidłowy katalog główny.");
   string relative=name.Substring(7);Require(relative.Length>0&&!relative.Contains("\\"),"Nieprawidłowa ścieżka w paczce.");
   foreach(string part in relative.Split('/'))Require(part.Length>0&&part!="."&&part!=".."&&!part.EndsWith(".")&&!part.EndsWith(" ")&&!Regex.IsMatch(part,"[<>:\"|?*\\x00-\\x1f]")&&part.IndexOfAny(Path.GetInvalidFileNameChars())<0&&!Regex.IsMatch(part,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])($|\.)",RegexOptions.IgnoreCase),"Niebezpieczna nazwa pliku w paczce.");
   string full=Path.GetFullPath(Path.Combine(folder,relative.Replace('/',Path.DirectorySeparatorChar)));
   string prefix=Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
   Require(full.StartsWith(prefix,StringComparison.OrdinalIgnoreCase),"Ścieżka poza katalogiem instalacji.");return full;
  }
  static HttpWebRequest Request(string path){
   Require(path.StartsWith("/downloads/launcher/",StringComparison.Ordinal)&&!path.Contains("..")&&!path.Contains("\\")&&!path.Contains("?")&&!path.Contains("#"),"Nieprawidłowy adres aktualizacji.");
   var r=(HttpWebRequest)WebRequest.Create(Origin+path);r.AllowAutoRedirect=false;r.Timeout=15000;r.ReadWriteTimeout=30000;r.UserAgent="RunowniaLauncher/1.0";return r;
  }
  public static byte[] Small(string path,int limit){using(var r=(HttpWebResponse)Request(path).GetResponse()){Require(r.StatusCode==HttpStatusCode.OK,"Serwer nie udostępnił manifestu.");using(var s=r.GetResponseStream())using(var m=new MemoryStream()){byte[] b=new byte[4096];int n;while((n=s.Read(b,0,b.Length))>0){Require(m.Length+n<=limit,"Zbyt duży manifest.");m.Write(b,0,n);}return m.ToArray();}}}
  public static Manifest Verify(byte[] payload,byte[] signature){
   Require(payload.Length<=65536&&signature.Length<=1024,"Zbyt duży manifest.");
   using(var rsa=new RSACryptoServiceProvider()){rsa.PersistKeyInCsp=false;rsa.FromXmlString(ReleaseKey.Xml);Require(rsa.VerifyData(payload,CryptoConfig.MapNameToOID("SHA256"),signature),"Podpis wydania jest nieprawidłowy. Aktualizacja została zablokowana.");}
   var m=Json.Deserialize<Manifest>(Encoding.UTF8.GetString(payload));
   Require(m!=null&&m.sequence>0&&m.protocol=="runownia-097k"&&m.bytes>0&&m.bytes<1073741824&&Regex.IsMatch(m.sha256??"","^[a-f0-9]{64}$")&&Regex.IsMatch(m.mainSha256??"","^[a-f0-9]{64}$")&&m.url=="/downloads/launcher/releases/"+m.sequence+"/client.zip","Wydanie nie jest zgodne z tym launcherem.");return m;
  }
  public static FileIndex VerifyIndex(byte[] payload,byte[] signature,Manifest manifest){
   Require(payload.Length<=8388608&&signature.Length<=1024,"Zbyt duża lista plików.");
   using(var rsa=new RSACryptoServiceProvider()){rsa.PersistKeyInCsp=false;rsa.FromXmlString(ReleaseKey.Xml);Require(rsa.VerifyData(payload,CryptoConfig.MapNameToOID("SHA256"),signature),"Nieprawidłowy podpis listy plików. Naprawa została zablokowana.");}
   var index=Json.Deserialize<FileIndex>(Encoding.UTF8.GetString(payload));ValidateIndex(index,manifest);return index;
  }
  public static void ValidateIndex(FileIndex index,Manifest manifest){
   Require(index!=null&&index.sequence==manifest.sequence&&index.archiveSha256==manifest.sha256&&index.files!=null&&index.files.Length>0&&index.files.Length<100000,"Lista plików nie odpowiada wydaniu.");
   var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long total=0;bool main=false;
   foreach(var f in index.files){
    Require(f!=null&&f.path!=null,"Nieprawidłowy wpis na liście plików.");EntryPath(Root,"Client/"+f.path);
    Require(!f.path.Equals("manifest.json",StringComparison.OrdinalIgnoreCase)&&!f.path.Equals("manifest.sig",StringComparison.OrdinalIgnoreCase)&&seen.Add(f.path),"Powtórzona lub zastrzeżona nazwa pliku.");
    Require(f.bytes>=0&&f.bytes<1073741824&&Regex.IsMatch(f.sha256??"","^[a-f0-9]{64}$"),"Nieprawidłowa suma lub rozmiar pliku.");total+=f.bytes;Require(total<=2147483648L,"Wydanie przekracza 2 GB.");
    if(f.path=="main.exe"){Require(f.sha256==manifest.mainSha256,"Niezgodna suma pliku gry.");main=true;}
   }
   Require(main,"Lista nie zawiera main.exe.");
  }
  static bool Matches(string dir,ClientFile f){string p=EntryPath(dir,"Client/"+f.path);SafeFile(p);return File.Exists(p)&&new FileInfo(p).Length==f.bytes&&Digest(p)==f.sha256;}
  static bool AllMatch(string dir,FileIndex index){foreach(var f in index.files){if(Cancel)throw new OperationCanceledException();if(!f.path.Equals("Config.ini",StringComparison.OrdinalIgnoreCase)&&!Matches(dir,f))return false;}return true;}
  static void InstallFiles(string source,string dest,FileIndex index){
   string cache=Path.Combine(Home,"blobs");SafeTree(cache);Directory.CreateDirectory(cache);
   foreach(var f in index.files){
    if(Cancel)throw new OperationCanceledException();string target=EntryPath(dest,"Client/"+f.path);Directory.CreateDirectory(Path.GetDirectoryName(target));SafeFile(target);
    string local=EntryPath(source,"Client/"+f.path);SafeFile(local);
    if((f.path.Equals("Config.ini",StringComparison.OrdinalIgnoreCase)&&File.Exists(local))||Matches(source,f)){File.Copy(local,target);ReusedFiles++;}
    else {
     string part=Path.Combine(cache,f.sha256+".part");
     if(f.bytes==0){File.WriteAllBytes(target,new byte[0]);Require(Digest(target)==f.sha256,"Nieprawidłowa suma pustego pliku.");}
     else {Progress("Pobieranie pliku: "+f.path);Download(new Manifest{url="/downloads/launcher/blobs/"+f.sha256,bytes=f.bytes,sha256=f.sha256},part);File.Copy(part,target);DownloadedFiles++;}
    }
   }
  }
  public static State Load(){SafeTree(Home);string p=Path.Combine(Home,"state.json");SafeFile(p);if(!File.Exists(p))return new State();return Json.Deserialize<State>(File.ReadAllText(p));}
  static string Release(string name){Require(Regex.IsMatch(name??"",@"^release-[0-9]+-[a-f0-9]{32}$"),"Nieprawidłowy zapis instalacji.");string p=Path.Combine(Home,name);SafeTree(p);return p;}
  static void Save(State state){string p=Path.Combine(Home,"state.json"),tmp=p+".tmp";SafeFile(p);SafeFile(tmp);File.WriteAllText(tmp,Json.Serialize(state));if(File.Exists(p))File.Replace(tmp,p,null);else File.Move(tmp,p);}
  public static bool GameRunning(){return Process.GetProcessesByName("main").Length>0;}
  public static Manifest Installed(string name){string dir=Release(name);SafeFile(Path.Combine(dir,"manifest.json"));SafeFile(Path.Combine(dir,"manifest.sig"));return Verify(File.ReadAllBytes(Path.Combine(dir,"manifest.json")),File.ReadAllBytes(Path.Combine(dir,"manifest.sig")));}
  public static void Download(Manifest m,string target){
   SafeFile(target);long have=File.Exists(target)?new FileInfo(target).Length:0;
   if(have>m.bytes){File.Delete(target);have=0;}
   if(have==m.bytes){if(Digest(target)==m.sha256)return;File.Delete(target);have=0;}
   var req=Request(m.url);if(have>0)req.AddRange(have);
   using(var r=(HttpWebResponse)req.GetResponse()){
    if(r.StatusCode==HttpStatusCode.OK)have=0;
    else {Require(r.StatusCode==HttpStatusCode.PartialContent&&have>0,"Serwer nie obsłużył pobierania.");Require(r.Headers["Content-Range"]=="bytes "+have+"-"+(m.bytes-1)+"/"+m.bytes,"Nieprawidłowy zakres pobierania.");}
    using(var output=new FileStream(target,have>0?FileMode.Append:FileMode.Create,FileAccess.Write,FileShare.None))using(var input=r.GetResponseStream()){
     byte[] buffer=new byte[131072];long last=-1;int n;
     while((n=input.Read(buffer,0,buffer.Length))>0){if(Cancel)throw new OperationCanceledException();have+=n;Require(have<=m.bytes,"Paczka jest większa niż zadeklarowano.");output.Write(buffer,0,n);long pc=have*100/m.bytes;if(pc!=last){Progress("Pobieranie: "+pc+"% ("+(have/1048576)+" / "+(m.bytes/1048576)+" MB)");last=pc;}}
    }
   }
   Require(have==m.bytes&&Digest(target)==m.sha256,"Pobrana paczka jest niepełna lub uszkodzona. Kliknij ponownie, aby naprawić.");
  }
  public static string Update(bool repair){
   Cancel=false;ReusedFiles=0;DownloadedFiles=0;SafeTree(Root);Directory.CreateDirectory(Home);Require(!GameRunning(),"Najpierw zamknij grę.");
   Progress("Sprawdzanie podpisanego wydania…");byte[] payload=Small("/downloads/launcher/manifest.json",65536),sig=Small("/downloads/launcher/manifest.sig",1024);Manifest m=Verify(payload,sig);State state=Load();
   Require(m.sequence>=state.highest,"Serwer zwrócił starsze wydanie. Aktualizacja została zablokowana.");
   string indexUrl="/downloads/launcher/releases/"+m.sequence+"/files";
   FileIndex index=VerifyIndex(Small(indexUrl+".json",8388608),Small(indexUrl+".sig",1024),m);
   Progress("Sprawdzanie wszystkich plików klienta…");
   if(!repair&&state.current!=null){Manifest old=Installed(state.current);if(old.sha256==m.sha256&&AllMatch(Release(state.current),index)){Progress("Klient jest aktualny: "+m.version);return m.version;}}
   string name="release-"+m.sequence+"-"+Guid.NewGuid().ToString("N"),dest=Release(name);Directory.CreateDirectory(dest);Progress("Sprawdzanie i instalowanie plików…");
   if(state.current!=null)InstallFiles(Release(state.current),dest,index);
   else {
   string archive=Path.Combine(Home,m.sha256+".zip.part");Download(m,archive);
   using(var zip=ZipFile.OpenRead(archive)){
    Require(zip.Entries.Count<100000,"Zbyt wiele plików w paczce.");long total=0;var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach(var entry in zip.Entries){if(Cancel)throw new OperationCanceledException();if(entry.FullName.EndsWith("/"))continue;
     Require(((entry.ExternalAttributes>>16)&0xf000)!=0xa000,"Dowiązanie w paczce.");string path=EntryPath(dest,entry.FullName);Require(seen.Add(path),"Powtórzona ścieżka w paczce.");total+=entry.Length;Require(total<=2147483648L,"Paczka przekracza limit rozpakowania 2 GB.");Directory.CreateDirectory(Path.GetDirectoryName(path));SafeFile(path);entry.ExtractToFile(path,false);
    }
   }
   }
   Require(AllMatch(dest,index),"Nie udało się potwierdzić plików instalacji. Poprzednia wersja pozostaje aktywna.");
   Require(File.Exists(Path.Combine(dest,"main.exe"))&&Digest(Path.Combine(dest,"main.exe"))==m.mainSha256,"Nieprawidłowy plik gry.");
   string config=state.current!=null?Path.Combine(Release(state.current),"Config.ini"):Path.Combine(Root,"Config.ini");SafeFile(config);
   if(File.Exists(config))File.Copy(config,Path.Combine(dest,"Config.ini"),true);
   File.WriteAllBytes(Path.Combine(dest,"manifest.json"),payload);File.WriteAllBytes(Path.Combine(dest,"manifest.sig"),sig);
   if(Cancel)throw new OperationCanceledException();state.previous=state.current;state.current=name;state.highest=Math.Max(state.highest,m.sequence);Save(state);
   Progress("Gotowe: "+m.version+". Możesz uruchomić grę.");return m.version;
  }
  public static void Launch(){State s=Load();Require(s.current!=null,"Najpierw pobierz klienta.");var m=Installed(s.current);string dir=Release(s.current),exe=Path.Combine(dir,"main.exe");SafeFile(exe);Require(Digest(exe)==m.mainSha256,"Plik gry został zmieniony. Użyj Napraw.");Require(!GameRunning(),"Gra jest już uruchomiona.");Process.Start(new ProcessStartInfo(exe){WorkingDirectory=dir,UseShellExecute=false});}
  public static void Rollback(){Require(!GameRunning(),"Najpierw zamknij grę.");State s=Load();Require(s.previous!=null,"Nie ma poprzedniej instalacji.");var m=Installed(s.previous);string exe=Path.Combine(Release(s.previous),"main.exe");SafeFile(exe);Require(File.Exists(exe)&&Digest(exe)==m.mainSha256,"Poprzednia instalacja jest uszkodzona. Użyj Napraw.");string prior=s.current;s.current=s.previous;s.previous=prior;Save(s);Progress("Przywrócono poprzednią instalację. Graj bez sprawdzania uruchomi tę wersję.");}
  public static string Status(){try{using(var tcp=new TcpClient()){var t=tcp.ConnectAsync("runownia.master-homelab.pl",44405);if(!t.Wait(3000))return "Serwer: brak odpowiedzi";return tcp.Connected?"Serwer logowania: dostępny":"Serwer: brak odpowiedzi";}}catch{return "Serwer: brak połączenia";}}
 }
 public class Window:Form {
  Label message=new Label(),server=new Label();bool busy;FlowLayoutPanel buttons=new FlowLayoutPanel();
  public Window(){Text="Runownia — launcher";ClientSize=new Size(680,370);MinimumSize=new Size(650,400);BackColor=Color.FromArgb(21,27,34);ForeColor=Color.Gainsboro;Font=new Font("Segoe UI",10);StartPosition=FormStartPosition.CenterScreen;
   var title=new Label{Text="RUNOWNIA",Font=new Font("Segoe UI",26,FontStyle.Bold),ForeColor=Color.Goldenrod,Location=new Point(28,20),AutoSize=true};Controls.Add(title);
   server.SetBounds(30,84,610,25);server.Text="Sprawdzanie serwera…";Controls.Add(server);
   message.SetBounds(30,122,610,65);message.Text="Graj sprawdzi wydanie i w razie potrzeby pobierze klienta.\nInstalacja obok launchera, bez uprawnień administratora.";Controls.Add(message);
   buttons.SetBounds(25,198,630,115);Controls.Add(buttons);
   Add("Graj / aktualizuj",()=>Work(()=>{Engine.Update(false);Engine.Launch();}));Add("Napraw",()=>Work(()=>Engine.Update(true)));Add("Poprzednia wersja",()=>Work(Engine.Rollback));
   Add("Graj bez sprawdzania",()=>Work(Engine.Launch));Add("Aktualności",()=>Link("/news"));Add("Konto",()=>Link("/register"));Add("Pomoc",()=>Link("/contact"));
   Add("Aktualizuj launcher",async()=>{await UpdateLauncher(true);});
   var stop=new Button{Text="Przerwij pobieranie",Location=new Point(30,320),Size=new Size(180,30)};stop.Click+=(s,e)=>{Engine.Cancel=true;};Controls.Add(stop);
   var note=new Label{Text="Podpisane wydania • zachowanie ustawień • naprawa instalacji",Location=new Point(225,326),AutoSize=true,Font=new Font("Segoe UI",8)};Controls.Add(note);
   Engine.Progress=text=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>message.Text=text));};
   Shown+=async(s,e)=>{SelfUpdate.SignalReady();if(!SelfUpdate.SkipOnce&&SelfUpdate.ReadyToken==null&&await UpdateLauncher(false))return;server.Text=await Task.Run(()=>Engine.Status());};FormClosing+=(s,e)=>{if(busy){e.Cancel=true;Engine.Cancel=true;message.Text="Przerywanie operacji. Po zakończeniu zamknij okno ponownie.";}};
  }
  async Task<bool> UpdateLauncher(bool retry){if(busy)return false;busy=true;buttons.Enabled=false;bool ready=false;
   try{ready=await Task.Run(()=>SelfUpdate.Prepare(retry));if(!ready)message.Text="Launcher jest aktualny. Możesz uruchomić grę.";}
   catch(OperationCanceledException){message.Text="Przerwano aktualizację launchera. Możesz używać obecnej wersji.";}
   catch(Exception ex){message.Text="Zachowano obecny launcher: "+ex.Message;}
   finally{busy=false;buttons.Enabled=true;}if(ready)Close();return ready;
  }
  void Add(string text,Action action){var b=new Button{Text=text,AutoSize=true,Height=35,BackColor=Color.FromArgb(48,58,68),FlatStyle=FlatStyle.Flat,Margin=new Padding(5)};b.Click+=(s,e)=>action();buttons.Controls.Add(b);}
  void Link(string path){Process.Start(new ProcessStartInfo(Engine.Origin+path){UseShellExecute=true});}
  async void Work(Action action){if(busy)return;busy=true;buttons.Enabled=false;try{await Task.Run(action);}catch(OperationCanceledException){message.Text="Przerwano. Pobieranie wznowi się przy następnej próbie.";}catch(Exception ex){message.Text="Operacja nie została ukończona: "+ex.Message;}finally{busy=false;buttons.Enabled=true;}}
 }
 public static class Program {
  [STAThread] public static void Main(string[] args){ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   if(args.Length==5&&args[0]=="--apply-self-update"){
    try{SelfUpdate.Apply(args[1],args[2],int.Parse(args[3]),long.Parse(args[4]),ReleaseKey.Xml);}catch(Exception ex){MessageBox.Show(ex.Message,"Aktualizacja Runowni");Environment.ExitCode=1;}return;
   }
   if(args.Length==2&&args[0]=="--updated"&&Regex.IsMatch(args[1],"^[a-f0-9]{32}$"))SelfUpdate.ReadyToken=args[1];
   SelfUpdate.SkipOnce=args.Length==1&&args[0]=="--skip-self-update-once";
   if(args.Length>0&&args[0]=="--test"){Tests.Run();return;}
   using(var mutex=new Mutex(false,"Local\\RunowniaLauncher")){bool acquired;try{acquired=mutex.WaitOne(0);}catch(AbandonedMutexException){acquired=true;}if(!acquired){MessageBox.Show("Launcher jest już otwarty.");return;}try{Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new Window());}finally{mutex.ReleaseMutex();}}
  }
 }
}
