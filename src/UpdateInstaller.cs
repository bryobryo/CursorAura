using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using System.Text.RegularExpressions;

// One-shot helper copied from the already running local executable. No remote script or elevation.
static class UpdateInstaller
{
    const string Prefix=".cursoraura-update-",Helper="CursorAura.Update.exe",Payload="payload.exe";
    static string AppDirectory {get{return Path.GetDirectoryName(Application.ExecutablePath);}}
    public static string Prepare(UpdateManifest manifest,Action<long> progress){
        if(!Path.GetFileName(Application.ExecutablePath).Equals(UpdateService.AssetName,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("请先将程序命名为 CursorAura.exe 再更新。");
        string directory=Path.Combine(AppDirectory,Prefix+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try{
            UpdateService.Download(manifest,Path.Combine(directory,manifest.IsZip?"payload.zip":Payload),progress);
            if(manifest.IsZip)UpdatePackage.Extract(Path.Combine(directory,"payload.zip"),Path.Combine(directory,"checked"),manifest);
            File.Copy(Application.ExecutablePath,Path.Combine(directory,Helper));
            string config=Application.ExecutablePath+".config";
            if(File.Exists(config))File.Copy(config,Path.Combine(directory,Helper+".config"));
            return directory;
        }catch{DeleteStage(directory);throw;}
    }
    public static void Start(string directory,UpdateManifest manifest){
        using(var current=Process.GetCurrentProcess()){
            string arguments="--install-update "+current.Id.ToString(CultureInfo.InvariantCulture)+" "+current.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture)+" "+manifest.Version+" "+manifest.Sha256+" "+manifest.Size.ToString(CultureInfo.InvariantCulture)+(manifest.IsZip?" zip":"");
            using(var helper=Process.Start(new ProcessStartInfo(Path.Combine(directory,Helper),arguments){UseShellExecute=false,WorkingDirectory=directory})){
                if(helper==null)throw new IOException("无法启动更新助手。");
            }
        }
    }
    public static void Install(string[] args){
        string directory=AppDirectory;
        if((args.Length!=6&&args.Length!=7)||!Path.GetFileName(Application.ExecutablePath).Equals(Helper,StringComparison.OrdinalIgnoreCase)||!IsStage(directory))throw new InvalidOperationException("更新助手参数无效。");
        int pid;long ticks,size;
        if(!int.TryParse(args[1],out pid)||pid<=0||!long.TryParse(args[2],out ticks)||!long.TryParse(args[5],out size)||size<=0||size>UpdateService.MaxAsset||!UpdateService.ValidHash(args[4]))throw new InvalidDataException("更新参数无效。");
        if(args.Length==7&&args[6]!="zip")throw new InvalidDataException("更新格式无效。");
        var manifest=new UpdateManifest{Version=args[3],Sha256=args[4],Size=size,PackageName=args.Length==7?UpdateService.PortableName(args[3]):null};
        if(UpdateService.ParseVersion(manifest.Version).CompareTo(UpdateService.ParseVersion(UpdateService.CurrentVersion))<=0)throw new InvalidDataException("不能安装旧版本。");
        string parent=Path.GetDirectoryName(directory),target=Path.Combine(parent,UpdateService.AssetName),payload=Path.Combine(directory,manifest.IsZip?"payload.zip":Payload);
        // The helper may only update the fixed application in its staging directory's parent.
        if(!File.Exists(target)||(File.GetAttributes(target)&FileAttributes.ReparsePoint)!=0)throw new IOException("未找到可更新的 CursorAura.exe。");
        try{
            using(var process=Process.GetProcessById(pid)){
                if(process.StartTime.ToUniversalTime().Ticks==ticks){
                    if(!process.MainModule.FileName.Equals(target,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("旧版进程与安装位置不匹配。");
                    if(!process.WaitForExit(30000))throw new IOException("旧版仍在运行，请关闭后重试。");
                }
            }
        }catch(ArgumentException){} // Parent already exited.
        UpdateService.VerifyAsset(payload,manifest);
        var oldVersion=System.Reflection.AssemblyName.GetAssemblyName(target).Version;
        if(oldVersion.CompareTo(UpdateService.ParseVersion(manifest.Version))>=0)throw new InvalidOperationException("当前安装版本不低于更新版本。");
        if(manifest.IsZip){
            string unpacked=Path.Combine(directory,"install");UpdatePackage.Extract(payload,unpacked,manifest);
            try{UpdatePackage.Install(unpacked,parent,delegate{using(var next=Process.Start(new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=parent})){if(next==null)throw new IOException("新版启动失败。");}});}
            catch{using(var old=Process.Start(new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=parent})){}throw;}
            try{File.WriteAllText(Path.Combine(directory,"completed"),"1");}catch{}return;
        }
        string backup=Path.Combine(parent,"CursorAura."+Guid.NewGuid().ToString("N")+".bak");
        File.Replace(payload,target,backup);
        try{
            using(var next=Process.Start(new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=parent})){
                if(next==null)throw new IOException("无法启动新版。");
            }
        }catch{
            File.Replace(backup,target,null);
            using(var old=Process.Start(new ProcessStartInfo(target){UseShellExecute=false,WorkingDirectory=parent})){}
            throw;
        }
        // Backup remains for manual rollback. The next normal launch removes completed staging files.
        try{File.WriteAllText(Path.Combine(directory,"completed"),"1");}catch{}
    }
    static bool IsStage(string path){
        return Regex.IsMatch(Path.GetFileName(path)??"",@"\A\.cursoraura-update-[a-f0-9]{32}\z")&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
    }
    public static void DeleteStage(string directory){
        try{
            if(!IsStage(directory))return;
            foreach(string name in new[]{Payload,"payload.zip",Helper,Helper+".config","completed"}){
                string path=Path.Combine(directory,name);if(File.Exists(path))File.Delete(path);
            }
            foreach(string name in new[]{"checked","install"}){string path=Path.Combine(directory,name);if(Directory.Exists(path))DeleteTree(path);}
            Directory.Delete(directory,false);
        }catch{}
    }
    static void DeleteTree(string directory){
        if((File.GetAttributes(directory)&FileAttributes.ReparsePoint)!=0)throw new IOException("暂存目录包含链接。");
        foreach(string path in Directory.GetFiles(directory)){if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("暂存文件包含链接。");File.Delete(path);}
        foreach(string path in Directory.GetDirectories(directory))DeleteTree(path);
        Directory.Delete(directory,false);
    }
    public static void CleanupCompleted(){
        try{
            foreach(string path in Directory.GetDirectories(AppDirectory,Prefix+"*"))if(IsStage(path)&&File.Exists(Path.Combine(path,"completed")))DeleteStage(path);
        }catch{}
    }
}
