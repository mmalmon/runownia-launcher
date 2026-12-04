using System;
using System.IO;
using System.Net;
using System.Text;
using System.Security.Cryptography;
namespace Runownia {
 public static class Tests {
  static int count;
  static void Check(bool value){if(!value)throw new Exception("Test failed #"+count);count++;}
  static void Deny(Action action){bool rejected=false;try{action();}catch{rejected=true;}Check(rejected);}
  public static void Run(){
   string root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"path-test");
   foreach(string path in new[]{"../main.exe","Client/../bad","Client/C:/bad","Client/a\\b","Client/CON.txt","Client/a.","Client/a ","Client//bad","Client/a/../../bad","Client/main.exe:stream","Client/./main.exe"})Deny(()=>Engine.EntryPath(root,path));
   Check(Engine.EntryPath(root,"Client/Content/test.txt")==Path.Combine(root,"Content","test.txt"));
   using(var web=new WebClient()){
    byte[] data=web.DownloadData(Engine.Origin+"/downloads/launcher/manifest.json"),sig=web.DownloadData(Engine.Origin+"/downloads/launcher/manifest.sig");
    Check(Engine.Verify(data,sig).sequence==1);byte[] wrong=(byte[])data.Clone();wrong[0]^=1;Deny(()=>Engine.Verify(wrong,sig));sig[0]^=1;Deny(()=>Engine.Verify(data,sig));
   }
   Console.WriteLine("Security tests passed: "+count);
  }
 }
 public static class TestProgram {
  public static void Main(string[] args){
   ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   try{
    Tests.Run();
    if(args.Length==2&&args[0]=="--install"){
     Engine.Root=Path.GetFullPath(args[1]);Directory.CreateDirectory(Engine.Root);Engine.Progress=Console.WriteLine;
     File.WriteAllText(Path.Combine(Engine.Root,"Config.ini"),"[Window]\nResolution=2\n[User]\nUsername=LauncherTest\n");
     using(var web=new WebClient()){
      var m=Engine.Verify(web.DownloadData(Engine.Origin+"/downloads/launcher/manifest.json"),web.DownloadData(Engine.Origin+"/downloads/launcher/manifest.sig"));
      string cache=Path.Combine(Engine.Root,".runownia");Directory.CreateDirectory(cache);string part=Path.Combine(cache,m.sha256+".zip.part");
      if(!File.Exists(part)){
       Engine.Progress=text=>{Console.WriteLine(text);if(text.StartsWith("Pobieranie: 3%"))Engine.Cancel=true;};
       bool stopped=false;try{Engine.Download(m,part);}catch(OperationCanceledException){stopped=true;}
       if(!stopped||new FileInfo(part).Length<=0||new FileInfo(part).Length>=m.bytes)throw new Exception("Interrupted download did not leave resumable data");
       Engine.Cancel=false;Engine.Progress=Console.WriteLine;Console.WriteLine("INTERRUPTION PASS; next update must resume");
      }
     }
     string version=Engine.Update(false);var first=Engine.Load();string dir=Path.Combine(Engine.Root,".runownia",first.current);
     if(!File.ReadAllText(Path.Combine(dir,"Config.ini")).Contains("LauncherTest"))throw new Exception("Config not preserved");
     Engine.Update(false);if(Engine.Load().current!=first.current)throw new Exception("Up-to-date installation changed");
     File.AppendAllText(Path.Combine(dir,"main.exe"),"corrupt");Engine.Update(true);var repaired=Engine.Load();if(repaired.current==first.current)throw new Exception("Repair not applied");
     // Rollback is tested only between two intact installations.
     Engine.Update(true);var third=Engine.Load();Engine.Rollback();if(Engine.Load().current!=third.previous)throw new Exception("Rollback failed");
     File.WriteAllText(Path.Combine(Engine.Root,"test-result.txt"),"PASS: signature, paths, download, install, settings, no-op update, corrupt executable repair, rollback; version="+version);
     Console.WriteLine("INSTALL / SETTINGS / REPAIR / ROLLBACK PASS");
    }
   }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
  }
 }
}
