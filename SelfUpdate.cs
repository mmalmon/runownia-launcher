using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;

namespace Runownia {
 public sealed class LauncherRelease { public int sequence; public string version,protocol,url,sha256; public long bytes; }
 public sealed class SignedRelease { public string payload,signature; }
 public sealed class LauncherCheckpoint { public int sequence; public string sha256,version; }
 public static class SelfUpdate {
  static readonly JavaScriptSerializer Json=new JavaScriptSerializer {MaxJsonLength=65536};
  public static string ReadyToken;
  public static bool SkipOnce;
  static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
  static string Cache(string root){string p=Path.Combine(root,".runownia","launcher-updates");Engine.SafeTree(p);Directory.CreateDirectory(p);return p;}
  static string Checked(string dir,string name){string p=Path.Combine(dir,name);Engine.SafeFile(p);return p;}
  public static string Quote(string value){Require(!value.Contains("\"")&&!value.EndsWith("\\"),"Nieprawidłowy katalog aktualizacji.");return "\""+value+"\"";}
  public static LauncherRelease Verify(byte[] envelope,string key){
   Require(envelope.Length>0&&envelope.Length<=65536,"Zbyt duży manifest launchera.");
   var signed=Json.Deserialize<SignedRelease>(Encoding.UTF8.GetString(envelope));Require(signed!=null&&signed.payload!=null&&signed.signature!=null,"Niepełny manifest launchera.");
   byte[] data=Convert.FromBase64String(signed.payload),sig=Convert.FromBase64String(signed.signature);Require(data.Length<=16384&&sig.Length<=1024,"Zbyt duży podpis launchera.");
   using(var rsa=new RSACryptoServiceProvider()){rsa.PersistKeyInCsp=false;rsa.FromXmlString(key);Require(rsa.VerifyData(data,CryptoConfig.MapNameToOID("SHA256"),sig),"Nieprawidłowy podpis aktualizacji launchera.");}
   var m=Json.Deserialize<LauncherRelease>(Encoding.UTF8.GetString(data));Validate(m);return m;
  }
  public static void Validate(LauncherRelease m){
   Version version;
   Require(m!=null&&m.sequence>0&&m.protocol=="runownia-launcher-win-x64"&&Regex.IsMatch(m.version??"",@"^[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+$")&&Version.TryParse(m.version,out version)&&m.bytes>0&&m.bytes<=33554432&&Regex.IsMatch(m.sha256??"","^[a-f0-9]{64}$")&&m.url=="/downloads/launcher/self/"+m.version+"/RunowniaLauncher.exe","Nieobsługiwane wydanie launchera.");
  }
  static void AtomicText(string path,string text){Engine.SafeFile(path);string tmp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+".tmp");File.WriteAllText(tmp,text);if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);}
  public static void Checkpoint(string root,LauncherRelease m,Version installed){
   Require(new Version(m.version)>=installed,"Serwer podał starszą wersję launchera. Zachowano obecną.");
   string p=Checked(Cache(root),"checkpoint.json");
   if(File.Exists(p)){
    var c=Json.Deserialize<LauncherCheckpoint>(File.ReadAllText(p));Require(c!=null&&m.sequence>=c.sequence&&new Version(m.version)>=new Version(c.version),"Odrzucono cofnięty manifest launchera.");
    Require(m.sequence!=c.sequence||m.sha256==c.sha256,"Ten sam numer wydania ma inną sumę. Aktualizacja zablokowana.");
   }
   AtomicText(p,Json.Serialize(new LauncherCheckpoint{sequence=m.sequence,sha256=m.sha256,version=m.version}));
  }
  public static bool Prepare(bool retry){
   Require(!Engine.GameRunning(),"Zamknij grę przed aktualizacją launchera.");Engine.Cancel=false;
   Engine.Progress("Sprawdzanie aktualizacji launchera…");
   byte[] envelope=Engine.Small("/downloads/launcher/self/current.json",65536);var m=Verify(envelope,ReleaseKey.Xml);
   var current=Assembly.GetExecutingAssembly().GetName().Version;Checkpoint(Engine.Root,m,current);
   if(new Version(m.version)==current)return false;
   string cache=Cache(Engine.Root),failed=Checked(cache,"failed-"+m.sha256+".txt");
   Require(retry||!File.Exists(failed),"Poprzednia aktualizacja launchera nie powiodła się. Użyj przycisku Aktualizuj launcher, aby ponowić.");
   string part=Checked(cache,m.sha256+".part");Engine.Download(new Manifest{url=m.url,sha256=m.sha256,bytes=m.bytes},part);
   Require(!Engine.Cancel,"Aktualizacja launchera została przerwana.");Require(!Engine.GameRunning(),"Zamknij grę przed aktualizacją launchera.");
   string token=Guid.NewGuid().ToString("N"),ticket=Checked(cache,token+".json"),helper=Checked(cache,token+".helper.exe");
   File.WriteAllBytes(ticket,envelope);string source=Assembly.GetExecutingAssembly().Location;Engine.SafeFile(source);File.Copy(source,helper);Require(Engine.Digest(source)==Engine.Digest(helper),"Nie udało się przygotować procesu aktualizacji.");
   AtomicText(failed,"Aktualizacja rozpoczęta; w razie przerwania użyj przycisku ponowienia.");
   var parent=Process.GetCurrentProcess();string root=Path.GetFullPath(Engine.Root).TrimEnd(Path.DirectorySeparatorChar);
   Process.Start(new ProcessStartInfo(helper,"--apply-self-update "+Quote(root)+" "+token+" "+parent.Id+" "+parent.StartTime.ToUniversalTime().Ticks){UseShellExecute=false,WorkingDirectory=cache});
   return true;
  }
  public static void SignalReady(){if(ReadyToken==null)return;try{using(var e=EventWaitHandle.OpenExisting("Local\\RunowniaUpdate-"+ReadyToken))e.Set();}catch(WaitHandleCannotBeOpenedException){} }
  static bool Lock(Mutex mutex){try{return mutex.WaitOne(0);}catch(AbandonedMutexException){return true;}}
  static Process Start(string exe,string args){return Process.Start(new ProcessStartInfo(exe,args){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)});}
  public static void Apply(string root,string token,int parentId,long parentTicks,string key){
   Require(Regex.IsMatch(token??"","^[a-f0-9]{32}$"),"Nieprawidłowy identyfikator aktualizacji.");Engine.SafeTree(root);
   string cache=Cache(root),ticket=Checked(cache,token+".json");
   Require(new FileInfo(ticket).Length<=65536,"Zbyt duży zapis aktualizacji.");var m=Verify(File.ReadAllBytes(ticket),key);
   if(parentId>0){
    Process parent=null;try{parent=Process.GetProcessById(parentId);}catch(ArgumentException){}
    if(parent!=null)using(parent){Require(parent.StartTime.ToUniversalTime().Ticks==parentTicks,"Proces launchera zmienił się. Ponów aktualizację.");Require(parent.WaitForExit(30000),"Launcher nie zamknął się w ciągu 30 sekund.");}
   }
   using(var mutex=new Mutex(false,"Local\\RunowniaLauncher")){
    bool held=Lock(mutex);Require(held,"Inny launcher jest uruchomiony. Zamknij go i ponów aktualizację.");
    try{
     Require(!Engine.GameRunning(),"Gra jest uruchomiona. Aktualizację odłożono.");
     string exe=Checked(root,"RunowniaLauncher.exe"),backup=Checked(root,"RunowniaLauncher.previous.exe"),part=Checked(cache,m.sha256+".part");
     var oldVersion=AssemblyName.GetAssemblyName(exe).Version;Require(new Version(m.version)>oldVersion,"Launcher jest już w tej lub nowszej wersji.");Checkpoint(root,m,oldVersion);
     Require(new FileInfo(part).Length==m.bytes&&Engine.Digest(part)==m.sha256,"Plik aktualizacji jest uszkodzony. Zachowano dotychczasowy launcher.");
     Require(AssemblyName.GetAssemblyName(part).Version==new Version(m.version),"Wersja pobranego EXE nie odpowiada manifestowi.");
     string oldHash=Engine.Digest(exe),failed=Checked(cache,"failed-"+m.sha256+".txt");AtomicText(failed,"Nie potwierdzono uruchomienia nowej wersji. Kopia poprzedniego EXE: RunowniaLauncher.previous.exe.");
     // File.Replace is atomic and keeps the previous executable beside the installed one.
     using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,"Local\\RunowniaUpdate-"+token)){
      File.Replace(part,exe,backup);Require(Engine.Digest(exe)==m.sha256,"Nieprawidłowy plik po podmianie.");
      mutex.ReleaseMutex();held=false;Process child=null;bool acknowledged=false;
      try{child=Start(exe,"--updated "+token);for(int i=0;i<150;i++){if(ready.WaitOne(100)){acknowledged=true;break;}if(child.HasExited)break;}}
      catch(System.ComponentModel.Win32Exception){}
      if(acknowledged){File.Delete(failed);if(child!=null)child.Dispose();return;}
      if(child!=null&&!child.HasExited){child.Dispose();throw new InvalidOperationException("Nowy launcher nie potwierdził gotowości. Nie zamknięto go automatycznie. Kopia poprzedniej wersji: RunowniaLauncher.previous.exe.");}
      if(child!=null)child.Dispose();held=Lock(mutex);Require(held,"Nie można przywrócić EXE, gdy działa inny launcher. Kopia poprzedniej wersji jest zachowana.");
      Require(Engine.Digest(backup)==oldHash,"Kopia poprzedniej wersji została zmieniona.");
      File.Replace(backup,exe,null);AtomicText(failed,"Nowy launcher nie uruchomił się. Przywrócono poprzednią wersję; użyj przycisku ponowienia.");
      mutex.ReleaseMutex();held=false;Start(exe,"--skip-self-update-once");
      throw new InvalidOperationException("Aktualizacja nie uruchomiła się. Przywrócono i uruchomiono poprzedni launcher.");
     }
    }finally{if(held)mutex.ReleaseMutex();}
   }
  }
 }
}
