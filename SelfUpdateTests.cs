using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Threading;
using System.Reflection;
using System.CodeDom.Compiler;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using Microsoft.CSharp;

namespace Runownia {
 public static class SelfUpdateTests {
  static int count;static string suite,key;static RSACryptoServiceProvider rsa;
  static JavaScriptSerializer json=new JavaScriptSerializer();
  static void Check(bool value,string label){if(!value)throw new Exception(label);Console.WriteLine("PASS "+label);count++;}
  static void Deny(Action action,string label){bool denied=false;try{action();}catch{denied=true;}Check(denied,label);}
  static string NewRoot(){string p=Path.Combine(suite,"Gra żółw "+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(p);return p;}
  static byte[] Envelope(LauncherRelease m){byte[] data=Encoding.UTF8.GetBytes(json.Serialize(m));return Encoding.UTF8.GetBytes(json.Serialize(new SignedRelease{payload=Convert.ToBase64String(data),signature=Convert.ToBase64String(rsa.SignData(data,CryptoConfig.MapNameToOID("SHA256")))}));}
  static void Compile(string file,string version,bool ready){
   string code="using System;using System.IO;using System.Threading;[assembly:System.Reflection.AssemblyVersion(\""+version+"\")]class Fixture{static void Main(string[] args){File.WriteAllText(\"started-"+version+".txt\",string.Join(\" \",args));"+(ready?"if(args.Length==2&&args[0]==\"--updated\")using(var e=EventWaitHandle.OpenExisting(\"Local\\\\RunowniaUpdate-\"+args[1]))e.Set();":"")+"}}";
   using(var compiler=new CSharpCodeProvider()){
    var options=new CompilerParameters(new[]{"System.dll"},file){GenerateExecutable=true,CompilerOptions="/platform:x64"};
    var result=compiler.CompileAssemblyFromSource(options,code);if(result.Errors.HasErrors)throw new Exception(result.Errors[0].ToString());
   }
  }
  static LauncherRelease Fixture(string root,bool ready,out string token){
   File.Copy(Path.Combine(suite,"old.exe"),Path.Combine(root,"RunowniaLauncher.exe"));
   string cache=Path.Combine(root,".runownia","launcher-updates");Directory.CreateDirectory(cache);string source=Path.Combine(suite,ready?"new.exe":"bad.exe");
   var m=new LauncherRelease{sequence=2,version="2.0.0.0",protocol="runownia-launcher-win-x64",url="/downloads/launcher/self/2.0.0.0/RunowniaLauncher.exe",sha256=Engine.Digest(source),bytes=new FileInfo(source).Length};
   File.Copy(source,Path.Combine(cache,m.sha256+".part"));token=Guid.NewGuid().ToString("N");File.WriteAllBytes(Path.Combine(cache,token+".json"),Envelope(m));
   Directory.CreateDirectory(Path.Combine(root,".runownia","client"));File.WriteAllText(Path.Combine(root,".runownia","client","Config.ini"),"keep-user-settings");return m;
  }
  static void WaitFile(string file){for(int i=0;i<100&&!File.Exists(file);i++)Thread.Sleep(50);Check(File.Exists(file),"restarted process wrote "+Path.GetFileName(file));}
  public static void Main(string[] args){
   if(args.Length==2&&args[0]=="--hold"){
    using(var mutex=new Mutex(true,"Local\\RunowniaLauncher")){File.WriteAllText(args[1],"ready");Thread.Sleep(5000);mutex.ReleaseMutex();}return;
   }
   try{
    suite=Path.Combine(Path.GetTempPath(),"Runownia self-update "+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(suite);
    rsa=new RSACryptoServiceProvider(2048);rsa.PersistKeyInCsp=false;key=rsa.ToXmlString(false);
    Compile(Path.Combine(suite,"old.exe"),"1.0.0.0",false);Compile(Path.Combine(suite,"new.exe"),"2.0.0.0",true);Compile(Path.Combine(suite,"bad.exe"),"2.0.0.0",false);
    string root=NewRoot(),token;var m=Fixture(root,true,out token);byte[] signed=Envelope(m);
    Check(SelfUpdate.Verify(signed,key).sha256==m.sha256,"valid signed release");
    var broken=json.Deserialize<SignedRelease>(Encoding.UTF8.GetString(signed));byte[] signature=Convert.FromBase64String(broken.signature);signature[0]^=1;broken.signature=Convert.ToBase64String(signature);
    Deny(()=>SelfUpdate.Verify(Encoding.UTF8.GetBytes(json.Serialize(broken)),key),"tampered signature rejected");
    using(var other=new RSACryptoServiceProvider(2048)){other.PersistKeyInCsp=false;Deny(()=>SelfUpdate.Verify(signed,other.ToXmlString(false)),"wrong signer rejected");}
    string url=m.url;m.url="https://evil.invalid/x.exe";Deny(()=>SelfUpdate.Validate(m),"external URL rejected");m.url=url;
    string version=m.version;m.version="../x";Deny(()=>SelfUpdate.Validate(m),"unsafe version rejected");m.version=version;
    long bytes=m.bytes;m.bytes=33554433;Deny(()=>SelfUpdate.Validate(m),"oversized binary rejected");m.bytes=bytes;
    SelfUpdate.Checkpoint(root,m,new Version(1,0,0,0));m.sequence=1;Deny(()=>SelfUpdate.Checkpoint(root,m,new Version(1,0,0,0)),"sequence downgrade rejected");m.sequence=2;
    string hash=m.sha256;m.sha256=new string('0',64);Deny(()=>SelfUpdate.Checkpoint(root,m,new Version(1,0,0,0)),"same-sequence equivocation rejected");m.sha256=hash;
    Deny(()=>SelfUpdate.Checkpoint(root,m,new Version(3,0,0,0)),"installed version downgrade rejected");
    SelfUpdate.Apply(root,token,0,0,key);
    Check(Engine.Digest(Path.Combine(root,"RunowniaLauncher.exe"))==m.sha256,"different signed version installed");
    Check(Engine.Digest(Path.Combine(root,"RunowniaLauncher.previous.exe"))==Engine.Digest(Path.Combine(suite,"old.exe")),"old EXE retained");
    Check(File.ReadAllText(Path.Combine(root,".runownia","client","Config.ini"))=="keep-user-settings","client settings preserved");
    WaitFile(Path.Combine(root,"started-2.0.0.0.txt"));
    root=NewRoot();m=Fixture(root,false,out token);string restoreRoot=root,restoreToken=token;
    Deny(()=>SelfUpdate.Apply(restoreRoot,restoreToken,0,0,key),"failed launch reported");
    Check(Engine.Digest(Path.Combine(root,"RunowniaLauncher.exe"))==Engine.Digest(Path.Combine(suite,"old.exe")),"failed launch restored old EXE");
    WaitFile(Path.Combine(root,"started-1.0.0.0.txt"));
    Check(File.Exists(Path.Combine(root,".runownia","launcher-updates","failed-"+m.sha256+".txt")),"failed release blocked from automatic retry");
    root=NewRoot();m=Fixture(root,true,out token);File.AppendAllText(Path.Combine(root,".runownia","launcher-updates",m.sha256+".part"),"corrupt");
    string corruptRoot=root,corruptToken=token;Deny(()=>SelfUpdate.Apply(corruptRoot,corruptToken,0,0,key),"corrupt downloaded EXE rejected");
    Check(Engine.Digest(Path.Combine(root,"RunowniaLauncher.exe"))==Engine.Digest(Path.Combine(suite,"old.exe")),"corrupt download left current EXE intact");
    root=NewRoot();m=Fixture(root,true,out token);string lockedRoot=root,lockedToken=token;
    using(var locked=File.Open(Path.Combine(root,"RunowniaLauncher.exe"),FileMode.Open,FileAccess.Read,FileShare.Read))Deny(()=>SelfUpdate.Apply(lockedRoot,lockedToken,0,0,key),"locked executable not overwritten");
    Check(Engine.Digest(Path.Combine(root,"RunowniaLauncher.exe"))==Engine.Digest(Path.Combine(suite,"old.exe")),"locked install preserved");
    string signal=Path.Combine(suite,"mutex-ready.txt");
    using(var holder=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--hold "+SelfUpdate.Quote(signal)){UseShellExecute=false})){
     WaitFile(signal);Deny(()=>SelfUpdate.Apply(lockedRoot,lockedToken,0,0,key),"second launcher prevents replacement");holder.WaitForExit();
    }
    root=NewRoot();m=Fixture(root,true,out token);string waitingRoot=root,waitingToken=token,signal2=Path.Combine(suite,"parent-ready.txt");
    using(var parent=Process.Start(new ProcessStartInfo(Assembly.GetExecutingAssembly().Location,"--hold "+SelfUpdate.Quote(signal2)){UseShellExecute=false})){
     WaitFile(signal2);long ticks=parent.StartTime.ToUniversalTime().Ticks;
     Deny(()=>SelfUpdate.Apply(waitingRoot,waitingToken,parent.Id,ticks-1,key),"reused or mismatched parent PID rejected");
     SelfUpdate.Apply(root,token,parent.Id,ticks,key);Check(parent.HasExited,"replacement waits for parent exit and mutex release");
    }
    // Install the actual newly built GUI, not just a fixture, and require its Shown acknowledgement.
    root=NewRoot();m=Fixture(root,true,out token);
    string actual=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"RunowniaLauncher.exe"),cache=Path.Combine(root,".runownia","launcher-updates");
    m.version=AssemblyName.GetAssemblyName(actual).Version.ToString();m.url="/downloads/launcher/self/"+m.version+"/RunowniaLauncher.exe";m.sha256=Engine.Digest(actual);m.bytes=new FileInfo(actual).Length;
    File.Copy(actual,Path.Combine(cache,m.sha256+".part"));File.WriteAllBytes(Path.Combine(cache,token+".json"),Envelope(m));
    SelfUpdate.Apply(root,token,0,0,key);Check(Engine.Digest(Path.Combine(root,"RunowniaLauncher.exe"))==m.sha256,"actual GUI launcher installed and acknowledged readiness");
    bool closed=false;foreach(var process in Process.GetProcessesByName("RunowniaLauncher"))using(process){
     if(string.Equals(process.MainModule.FileName,Path.Combine(root,"RunowniaLauncher.exe"),StringComparison.OrdinalIgnoreCase)){process.CloseMainWindow();Check(process.WaitForExit(10000),"actual GUI launcher closed cleanly");closed=true;}
    }
    Check(closed,"located only the isolated GUI test process");
    Console.WriteLine("SELF UPDATE / RESTART / ROLLBACK / SECURITY PASS: "+count);
   }catch(Exception e){Console.Error.WriteLine(e);Environment.ExitCode=1;}
   finally{if(rsa!=null)rsa.Dispose();}
  }
 }
}
