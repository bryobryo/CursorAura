using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

static class UpdatePackageTests
{
    static void Assert(bool value,string text){if(!value)throw new Exception(text);}
    static void Reject(Action action,string text){bool failed=false;try{action();}catch(InvalidDataException){failed=true;}Assert(failed,text);}
    static UpdateManifest Manifest(string zip,string version){
        string hash;using(var sha=SHA256.Create())using(var f=File.OpenRead(zip))hash=BitConverter.ToString(sha.ComputeHash(f)).Replace("-","").ToLowerInvariant();
        return UpdateService.ParseManifest("{\"version\":\""+version+"\",\"package\":{\"asset\":\""+UpdateService.PortableName(version)+"\",\"sha256\":\""+hash+"\",\"size\":"+new FileInfo(zip).Length+"}}");
    }
    static void Zip(string path,string extra,string omit){
        using(var archive=ZipFile.Open(path,ZipArchiveMode.Create)){
            foreach(string name in UpdatePackage.Files){
                if(name==omit)continue;var entry=archive.CreateEntry(name,CompressionLevel.Optimal);
                using(var stream=entry.Open()){
                    byte[] bytes=name=="CursorAura.exe"?File.ReadAllBytes(System.Windows.Forms.Application.ExecutablePath):Encoding.UTF8.GetBytes(name=="CursorAura.exe.config"?"<configuration><startup><supportedRuntime version=\"v4.0\"/></startup></configuration>":"new-"+name);
                    stream.Write(bytes,0,bytes.Length);
                }
            }
            if(extra!=null)using(var writer=new StreamWriter(archive.CreateEntry(extra).Open()))writer.Write("unexpected");
        }
    }
    public static void Run(){
        string root=Path.Combine(Path.GetTempPath(),"CursorAura-package-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
        try{
            string zip=Path.Combine(root,"good.zip");Zip(zip,null,null);var manifest=Manifest(zip,UpdateService.CurrentVersion);
            Assert(manifest.IsZip&&manifest.CanInstall,"ZIP metadata parsing");
            Assert(UpdateService.AssetUrl(manifest).EndsWith("/v"+UpdateService.CurrentVersion+"/"+UpdateService.PortableName(UpdateService.CurrentVersion)),"Version-pinned ZIP URL");
            Reject(delegate{UpdateService.ParseManifest("{\"version\":\"0.10.3\",\"package\":{\"asset\":\"../payload.zip\"}}");},"Reject invalid ZIP name");
            string unpacked=Path.Combine(root,"unpacked");UpdatePackage.Extract(zip,unpacked,manifest);
            Assert(File.Exists(Path.Combine(unpacked,"CursorAura.exe.config")),"Extract runtime config");
            var bad=new UpdateManifest{Version=manifest.Version,PackageName=manifest.PackageName,Size=manifest.Size,Sha256=new string('0',64)};
            Reject(delegate{UpdatePackage.Extract(zip,Path.Combine(root,"bad-hash"),bad);},"Reject corrupted ZIP hash");
            bad.Sha256=manifest.Sha256;bad.Size++;Reject(delegate{UpdateService.VerifyAsset(zip,bad);},"Reject size mismatch");
            foreach(string extra in new[]{"../outside.txt","CursorAura.exe","unrecognized.dll"}){
                string path=Path.Combine(root,Guid.NewGuid().ToString("N")+".zip");Zip(path,extra,null);var m=Manifest(path,manifest.Version);
                Reject(delegate{UpdatePackage.Extract(path,Path.Combine(root,Guid.NewGuid().ToString("N")),m);},"Reject ZIP entry: "+extra);
            }
            string missing=Path.Combine(root,"missing.zip");Zip(missing,null,"CursorAura.exe.config");var missingManifest=Manifest(missing,manifest.Version);
            Reject(delegate{UpdatePackage.Extract(missing,Path.Combine(root,"missing"),missingManifest);},"Reject missing config");
            var wrongVersion=Manifest(zip,"99.0.0");Reject(delegate{UpdatePackage.Extract(zip,Path.Combine(root,"wrong-version"),wrongVersion);},"Reject assembly version mismatch");
            string target=Path.Combine(root,"target");Directory.CreateDirectory(target);
            var old=new Dictionary<string,string>();
            foreach(string name in UpdatePackage.Files){if(name=="LICENSE")continue;string dest=UpdatePackage.Inside(target,name);Directory.CreateDirectory(Path.GetDirectoryName(dest));old[name]="old-"+name;File.WriteAllText(dest,old[name]);}
            File.WriteAllText(Path.Combine(target,"user-data.txt"),"keep");
            bool failed=false;try{UpdatePackage.Install(unpacked,target,delegate{throw new IOException("Simulated restart failure");});}catch(IOException){failed=true;}
            Assert(failed,"Restart failure must propagate");
            foreach(var pair in old)Assert(File.ReadAllText(UpdatePackage.Inside(target,pair.Key))==pair.Value,"Rollback: "+pair.Key);
            Assert(!File.Exists(Path.Combine(target,"LICENSE")),"Rollback newly created files");
            using(var locked=File.Open(Path.Combine(target,"CursorAura.exe.config"),FileMode.Open,FileAccess.Read,FileShare.None)){
                failed=false;try{UpdatePackage.Install(unpacked,target,delegate{});}catch(IOException){failed=true;}Assert(failed,"Locked config must fail transaction");
            }
            foreach(var pair in old)Assert(File.ReadAllText(UpdatePackage.Inside(target,pair.Key))==pair.Value,"Partial-write rollback: "+pair.Key);
            bool restarted=false;string backup=UpdatePackage.Install(unpacked,target,delegate{restarted=true;});Assert(restarted,"Successful install restart callback");
            foreach(string name in UpdatePackage.Files)Assert(File.ReadAllBytes(UpdatePackage.Inside(target,name)).Length==File.ReadAllBytes(UpdatePackage.Inside(unpacked,name)).Length,"Installed file: "+name);
            Assert(File.ReadAllText(Path.Combine(backup,"CursorAura.exe"))==old["CursorAura.exe"],"Old EXE backup");
            Assert(File.ReadAllText(Path.Combine(target,"user-data.txt"))=="keep","Preserve non-package files");
            Console.WriteLine("PASS ZIP manifest, digest, extraction, path/duplicate/missing/version rejection, install, partial-write/restart rollback and user-file preservation.");
        }finally{
            string prefix=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(!Path.GetFullPath(root).StartsWith(prefix,StringComparison.OrdinalIgnoreCase)||!Path.GetFileName(root).StartsWith("CursorAura-package-test-",StringComparison.Ordinal))throw new IOException("Invalid test cleanup path");
            Directory.Delete(root,true);
        }
    }
}
