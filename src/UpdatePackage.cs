using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Xml;

static class UpdatePackage
{
    public static readonly string[] Files={"CursorAura.exe","CursorAura.exe.config","Restore-Cursor.cmd","README.txt","LICENSE","NOTICE","licenses/07-notice.txt","licenses/08-notice.txt","licenses/09-notice.txt","licenses/10-notice.txt","licenses/GPL-3.txt","licenses/LGPL-3.txt"};
    public static void Extract(string archive,string destination,UpdateManifest manifest){
        UpdateService.VerifyAsset(archive,manifest);
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var allowed=new HashSet<string>(Files,StringComparer.Ordinal);
        using(var zip=ZipFile.OpenRead(archive)){
            if(zip.Entries.Count>64)throw new InvalidDataException("更新 ZIP 文件数量超限。");
            long total=0;
            foreach(var entry in zip.Entries){
                if(entry.FullName=="licenses/")continue;
                if(!allowed.Contains(entry.FullName)||!seen.Add(entry.FullName)||entry.Length<=0||entry.Length>UpdateService.MaxAsset||((entry.ExternalAttributes>>16)&0xf000)==0xa000||(entry.ExternalAttributes&0x400)!=0)throw new InvalidDataException("更新 ZIP 包含无效、重复或越界文件："+entry.FullName);
                total+=entry.Length;if(total>128L*1024*1024)throw new InvalidDataException("ZIP 解压大小超限。");
            }
            foreach(string name in Files)if(!seen.Contains(name))throw new InvalidDataException("更新 ZIP 缺少文件："+name);
            if(Directory.Exists(destination))throw new IOException("更新解压目录已存在。");
            Directory.CreateDirectory(destination);
            foreach(var entry in zip.Entries){
                if(entry.FullName=="licenses/")continue;
                string path=Inside(destination,entry.FullName);Directory.CreateDirectory(Path.GetDirectoryName(path));
                using(var input=entry.Open())using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write)){
                    byte[] buffer=new byte[16384];int count;long written=0;
                    while((count=input.Read(buffer,0,buffer.Length))>0){written+=count;if(written>entry.Length)throw new InvalidDataException("ZIP 文件长度无效。");output.Write(buffer,0,count);}
                    if(written!=entry.Length)throw new InvalidDataException("ZIP 文件不完整。");
                }
            }
        }
        UpdateService.VerifyExecutable(Inside(destination,"CursorAura.exe"),manifest.Version);
        var settings=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null};
        using(var reader=XmlReader.Create(Inside(destination,"CursorAura.exe.config"),settings)){
            reader.MoveToContent();if(reader.Name!="configuration")throw new InvalidDataException("运行时配置无效。");while(reader.Read()){}
        }
    }
    public static string Inside(string root,string relative){
        string prefix=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
        string result=Path.GetFullPath(Path.Combine(root,relative.Replace('/',Path.DirectorySeparatorChar)));
        if(!result.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("更新路径越界。");
        return result;
    }
    static void RejectLinks(string path){
        for(string p=path;!string.IsNullOrEmpty(p);p=Path.GetDirectoryName(p))
            if((File.Exists(p)||Directory.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)throw new IOException("更新路径包含链接："+p);
    }
    // All package files participate in one rollback transaction, including the runtime config and notices.
    public static string Install(string source,string target,Action restart){
        RejectLinks(target);
        foreach(string name in Files){RejectLinks(Inside(target,name));if(!File.Exists(Inside(source,name)))throw new IOException("已解压的更新不完整。");}
        string backup=Inside(target,"CursorAura-backup-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(backup);
        var changed=new List<string>();string pending=null;
        try{
            foreach(string name in Files){
                string dest=Inside(target,name),old=Inside(backup,name);Directory.CreateDirectory(Path.GetDirectoryName(dest));Directory.CreateDirectory(Path.GetDirectoryName(old));
                pending=dest+"."+Guid.NewGuid().ToString("N")+".tmp";File.Copy(Inside(source,name),pending);
                if(File.Exists(dest))File.Replace(pending,dest,old);else File.Move(pending,dest);
                pending=null;changed.Add(name);
            }
            restart();
        }catch{
            if(pending!=null&&File.Exists(pending))File.Delete(pending);
            for(int i=changed.Count-1;i>=0;i--){string dest=Inside(target,changed[i]),old=Inside(backup,changed[i]);if(File.Exists(old))File.Copy(old,dest,true);else if(File.Exists(dest))File.Delete(dest);}
            throw;
        }
        return backup;
    }
}
