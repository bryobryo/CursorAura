using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Xml;
using System.Security.Cryptography;
using System.Reflection;

[assembly: AssemblyVersion("0.10.2.0")]
[assembly: AssemblyFileVersion("0.10.2.0")]
[assembly: AssemblyInformationalVersion("0.10.2")]
[assembly: AssemblyTitle("CursorAura")]
[assembly: AssemblyProduct("CursorAura")]

sealed class UpdatePreferences
{
    public bool CheckAtLaunch=false;
    static string PathName {get{return Path.Combine(Preferences.DirectoryPath,"update.xml");}}
    public static UpdatePreferences Load(){
        var result=new UpdatePreferences();
        if(!File.Exists(PathName))return result;
        var document=new XmlDocument();document.XmlResolver=null;
        using(var reader=XmlReader.Create(PathName,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null}))document.Load(reader);
        var root=document.DocumentElement;
        if(root==null||root.Name!="updates")throw new InvalidDataException("更新设置格式无效。");
        result.CheckAtLaunch=root.GetAttribute("checkAtLaunch")=="1";
        return result;
    }
    public void Save(){
        Directory.CreateDirectory(Preferences.DirectoryPath);
        string temp=PathName+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var writer=XmlWriter.Create(temp,new XmlWriterSettings{Indent=true})){
                writer.WriteStartElement("updates");writer.WriteAttributeString("checkAtLaunch",CheckAtLaunch?"1":"0");writer.WriteEndElement();
            }
            if(File.Exists(PathName))File.Replace(temp,PathName,null);else File.Move(temp,PathName);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
sealed class UpdateManifest
{
    public string Version, Sha256, PackageName;
    public bool IsZip {get{return PackageName!=null;}}
    public long Size;
    public bool CanInstall {get{return !string.IsNullOrEmpty(Sha256)&&Size>0;}}
}
static class UpdateService
{
    public const string CurrentVersion="0.10.2";
    public const string Repository="bryobryo/CursorAura";
    public const string ReleasePage="https://github.com/"+Repository+"/releases/latest";
    public const string ManifestUrl=ReleasePage+"/download/latest.json";
    public const string AssetName="CursorAura.exe";
    const int MaxManifest=65536;
    public const long MaxAsset=64L*1024*1024;
    public static Version ParseVersion(string input){
        string value=(input??"").Trim();
        if(value.StartsWith("v",StringComparison.OrdinalIgnoreCase))value=value.Substring(1);
        if(!Regex.IsMatch(value,@"\A[0-9]+\.[0-9]+\.[0-9]+(?:\.[0-9]+)?\z"))throw new InvalidDataException("版本号须为 X.Y.Z（可带 v 前缀）。");
        Version version;
        if(!Version.TryParse(value,out version))throw new InvalidDataException("版本号无效。");
        return new Version(version.Major,version.Minor,version.Build,Math.Max(0,version.Revision));
    }
    public static bool ValidHash(string hash){return hash!=null&&Regex.IsMatch(hash,@"\A[0-9a-fA-F]{64}\z");}
    public static UpdateManifest ParseManifest(string json){
        var parser=new JavaScriptSerializer{MaxJsonLength=MaxManifest,RecursionLimit=16};
        var document=parser.Deserialize<Dictionary<string,object>>(json);
        object version,hash,size,package;
        if(document==null||!document.TryGetValue("version",out version)||!(version is string))throw new InvalidDataException("latest.json 缺少字符串 version 字段。");
        var v=ParseVersion((string)version);
        if(v.Revision!=0)throw new InvalidDataException("发布版本须为三段数字。");
        var manifest=new UpdateManifest{Version=v.ToString(3)};
        // Nested package metadata lets pre-ZIP clients offer a manual upgrade instead of fetching an EXE with a ZIP hash.
        if(document.TryGetValue("package",out package)){
            var metadata=package as Dictionary<string,object>;object name;
            if(metadata==null||!metadata.TryGetValue("asset",out name)||!(name is string)||(string)name!=PortableName(manifest.Version))throw new InvalidDataException("ZIP 更新文件名无效。");
            manifest.PackageName=(string)name;document=metadata;
        }
        // Older version-only manifests may still be checked but cannot be installed.
        bool hasHash=document.TryGetValue("sha256",out hash),hasSize=document.TryGetValue("size",out size);
        if(!hasHash&&!hasSize&&!manifest.IsZip)return manifest;
        if(!hasHash||!hasSize||!(hash is string)||!ValidHash((string)hash)||!(size is int||size is long))throw new InvalidDataException("更新文件校验信息无效。");
        long length=Convert.ToInt64(size);
        if(length<=0||length>MaxAsset)throw new InvalidDataException("更新文件大小无效。");
        manifest.Sha256=((string)hash).ToLowerInvariant();manifest.Size=length;return manifest;
    }
    public static string PortableName(string version){return "CursorAura-v"+ParseVersion(version).ToString(3)+"-portable.zip";}
    public static string AssetUrl(UpdateManifest manifest){
        return "https://github.com/"+Repository+"/releases/download/v"+ParseVersion(manifest.Version).ToString(3)+"/"+(manifest.IsZip?PortableName(manifest.Version):AssetName);
    }
    public static bool AllowedUri(Uri uri){
        return uri!=null&&uri.Scheme==Uri.UriSchemeHttps&&uri.Port==443&&uri.UserInfo.Length==0&&
            (uri.Host.Equals("github.com",StringComparison.OrdinalIgnoreCase)||uri.Host.Equals("release-assets.githubusercontent.com",StringComparison.OrdinalIgnoreCase)||uri.Host.Equals("objects.githubusercontent.com",StringComparison.OrdinalIgnoreCase));
    }
    static void Fetch(string url,Stream destination,long limit,Action<long> progress){
        Uri uri=new Uri(url);
        ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
        for(int i=0;i<6;i++){
            if(!AllowedUri(uri))throw new InvalidDataException("不支持的 GitHub HTTPS 更新地址。");
            var request=(HttpWebRequest)WebRequest.Create(uri);
            request.AllowAutoRedirect=false;request.Timeout=15000;request.ReadWriteTimeout=15000;
            request.UserAgent="CursorAura/"+CurrentVersion;request.Accept="application/octet-stream, application/json";
            request.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            using(var response=(HttpWebResponse)request.GetResponse()){
                int code=(int)response.StatusCode;
                if(code==301||code==302||code==303||code==307||code==308){
                    Uri next;if(!Uri.TryCreate(uri,response.Headers["Location"],out next))throw new InvalidDataException("GitHub 重定向地址无效。");
                    uri=next;continue;
                }
                if(code!=200)throw new IOException("GitHub 返回 HTTP "+code);
                if(response.ContentLength>limit)throw new InvalidDataException("更新文件超过大小限制。");
                using(var stream=response.GetResponseStream()){
                    var buffer=new byte[16384];int count;long total=0;
                    while((count=stream.Read(buffer,0,buffer.Length))>0){total+=count;if(total>limit)throw new InvalidDataException("更新文件超过大小限制。");destination.Write(buffer,0,count);if(progress!=null)progress(total);}
                }return;
            }
        }throw new IOException("GitHub 重定向次数过多。");
    }
    public static UpdateManifest Check(){
        using(var data=new MemoryStream()){
            Fetch(ManifestUrl,data,MaxManifest,null);
            return ParseManifest(new UTF8Encoding(false,true).GetString(data.ToArray()).TrimStart('\uFEFF'));
        }
    }
    public static void VerifyAsset(string path,UpdateManifest manifest){
        if(!manifest.CanInstall||!ValidHash(manifest.Sha256)||manifest.Size>MaxAsset)throw new InvalidDataException("缺少有效校验信息。");
        if(new FileInfo(path).Length!=manifest.Size)throw new InvalidDataException("更新文件大小不一致。");
        string actual;using(var sha=SHA256.Create())using(var input=File.OpenRead(path))actual=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","");
        if(!actual.Equals(manifest.Sha256,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("SHA-256 校验失败，未安装更新。");
        if(manifest.IsZip)return;
        VerifyExecutable(path,manifest.Version);
    }
    public static void VerifyExecutable(string path,string version){
        // Read assembly metadata, not execute the downloaded program.
        var assembly=AssemblyName.GetAssemblyName(path);
        if(!assembly.Name.Equals("CursorAura",StringComparison.Ordinal)||!assembly.Version.Equals(ParseVersion(version)))throw new InvalidDataException("更新文件的程序集名称或版本不一致。");
    }
    public static void Download(UpdateManifest manifest,string path,Action<long> progress){
        if(!manifest.CanInstall||ParseVersion(manifest.Version).CompareTo(ParseVersion(CurrentVersion))<=0)throw new InvalidDataException("更新不可安装。");
        using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))Fetch(AssetUrl(manifest),output,manifest.Size,progress);
        VerifyAsset(path,manifest);
    }
}
