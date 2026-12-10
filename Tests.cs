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
   Check(Engine.EntryPath(root+Path.DirectorySeparatorChar,"Client/main.exe")==Path.Combine(root,"main.exe"));
   using(var web=new WebClient()){
    byte[] data=web.DownloadData(Engine.Origin+"/downloads/launcher/manifest.json"),sig=web.DownloadData(Engine.Origin+"/downloads/launcher/manifest.sig");
    var manifest=Engine.Verify(data,sig);Check(manifest.sequence>0);byte[] wrong=(byte[])data.Clone();wrong[0]^=1;Deny(()=>Engine.Verify(wrong,sig));sig[0]^=1;Deny(()=>Engine.Verify(data,sig));
    string url=Engine.Origin+"/downloads/launcher/releases/"+manifest.sequence+"/files";
    byte[] list=web.DownloadData(url+".json"),listSig=web.DownloadData(url+".sig");var index=Engine.VerifyIndex(list,listSig,manifest);Check(index.files.Length>1);
    byte[] bad=(byte[])list.Clone();bad[0]^=1;Deny(()=>Engine.VerifyIndex(bad,listSig,manifest));listSig[0]^=1;Deny(()=>Engine.VerifyIndex(list,listSig,manifest));
    int seq=index.sequence;index.sequence++;Deny(()=>Engine.ValidateIndex(index,manifest));index.sequence=seq;
    string hash=index.archiveSha256;index.archiveSha256=new string('0',64);Deny(()=>Engine.ValidateIndex(index,manifest));index.archiveSha256=hash;
    string original=index.files[0].path;
    foreach(string path in new[]{"../escape","manifest.json","MANIFEST.SIG",index.files[1].path.ToUpperInvariant()}){index.files[0].path=path;Deny(()=>Engine.ValidateIndex(index,manifest));}
    index.files[0].path=original;long size=index.files[0].bytes;index.files[0].bytes=-1;Deny(()=>Engine.ValidateIndex(index,manifest));index.files[0].bytes=size;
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
     using(var web=new WebClient()){
      var m=Engine.Installed(first.current);string url=Engine.Origin+"/downloads/launcher/releases/"+m.sequence+"/files";
      var index=Engine.VerifyIndex(web.DownloadData(url+".json"),web.DownloadData(url+".sig"),m);
      ClientFile asset=null;foreach(var f in index.files)if(f.bytes>0&&f.path!="main.exe"&&!f.path.Equals("Config.ini",StringComparison.OrdinalIgnoreCase)){asset=f;break;}
      if(asset==null)throw new Exception("No test asset");
      File.AppendAllText(Engine.EntryPath(dir,"Client/"+asset.path),"corrupt");Engine.Update(false);
      if(Engine.Load().current==first.current||Engine.DownloadedFiles!=1||Engine.ReusedFiles<1)throw new Exception("Single asset repair did not use differential download");
      dir=Path.Combine(Engine.Root,".runownia",Engine.Load().current);
      if(Engine.Digest(Engine.EntryPath(dir,"Client/"+asset.path))!=asset.sha256)throw new Exception("Asset repair hash mismatch");
      Console.WriteLine("SINGLE ASSET REPAIR PASS: downloaded 1, reused "+Engine.ReusedFiles);
     }
     File.AppendAllText(Path.Combine(dir,"main.exe"),"corrupt");Engine.Update(true);var repaired=Engine.Load();if(repaired.current==first.current)throw new Exception("Repair not applied");
     // Rollback is tested only between two intact installations.
     Engine.Update(true);var third=Engine.Load();Engine.Rollback();if(Engine.Load().current!=third.previous)throw new Exception("Rollback failed");
     if(Engine.DownloadedFiles!=0||Engine.ReusedFiles<1)throw new Exception("Intact repair redownloaded files");
     Console.WriteLine("INTACT REPAIR PASS: zero file downloads");
     File.WriteAllText(Path.Combine(Engine.Root,"test-result.txt"),"PASS: signature, paths, download, install, settings, no-op update, corrupt executable repair, rollback; version="+version);
     Console.WriteLine("INSTALL / SETTINGS / REPAIR / ROLLBACK PASS");
    }
   }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
  }
 }
}
