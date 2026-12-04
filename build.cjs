const fs=require('node:fs'),path=require('node:path'),cp=require('node:child_process');
process.chdir(__dirname);
const key=fs.readFileSync('public-key.xml','utf8').trim();
if(!/^<RSAKeyValue>/.test(key)||key.includes('"'))throw Error('Invalid public key');
fs.writeFileSync('ReleaseKey.cs','namespace Runownia { public static class ReleaseKey { public const string Xml = "'+key+'"; } }');
const compiler='C:\\Windows\\Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe';
for(const [target,output,main] of [['winexe','RunowniaLauncher.exe','Runownia.Program'],['exe','LauncherTests.exe','Runownia.TestProgram']]){
 const r=cp.spawnSync(compiler,['/nologo','/target:'+target,'/platform:x64','/optimize+','/out:'+output,'/main:'+main,...['System.Windows.Forms','System.Drawing','System.Web.Extensions','System.IO.Compression','System.IO.Compression.FileSystem'].map(x=>'/r:'+x+'.dll'),'Launcher.cs','Tests.cs','ReleaseKey.cs','AssemblyInfo.cs'],{stdio:'inherit'});
 if(r.status!==0)process.exit(r.status||1);
}
