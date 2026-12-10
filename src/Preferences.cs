using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;
using System.Xml;
using Microsoft.Win32;

sealed class Preferences
{
    public static readonly int[] Sides={128,256,384,512,768,1024};
    public static readonly int[] Arrows={32,40,48,56,64,80};
    public int Side=512, Arrow=48, Radius=220, Intensity=22, Tint=0, Theme=0;
    public bool AllRoles=true;
    public static readonly string[] TintNames={"天空蓝","玫瑰粉","薄荷绿","薰衣草紫","暖琥珀","柔光白"};
    static readonly Color[] Tints={Color.FromArgb(70,182,249),Color.FromArgb(222,103,172),Color.FromArgb(94,226,175),Color.FromArgb(165,139,250),Color.FromArgb(255,184,79),Color.FromArgb(235,240,250)};
    public Color ColorValue { get { return Tints[Tint]; } }
    public static string DirectoryPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"BeautiMouseNative"); } }
    public static string FilePath { get { return Path.Combine(DirectoryPath,"settings.xml"); } }
    public CombinedCursor CreateCursor(int role=0) { return new CombinedCursor(Side,Arrow,Radius,Intensity,ColorValue,false,Theme,role); }
    static int Read(XmlElement root,string name,int fallback) { int n; return int.TryParse(root.GetAttribute(name),NumberStyles.Integer,CultureInfo.InvariantCulture,out n)?n:fallback; }
    public static Preferences Load(bool required=false) {
        var p=new Preferences();
        if(!File.Exists(FilePath)){if(required)throw new FileNotFoundException("尚未保存光标设置，请先打开 CursorAura 并应用。",FilePath);return p;}
        var doc=new XmlDocument();doc.XmlResolver=null;
        var options=new XmlReaderSettings { DtdProcessing=DtdProcessing.Prohibit, XmlResolver=null };
        using(var reader=XmlReader.Create(FilePath,options))doc.Load(reader);
        var root=doc.DocumentElement;
        if(root==null || root.Name!="cursor")throw new InvalidDataException("无法读取光标设置。");
        int side=Read(root,"side",p.Side),arrow=Read(root,"arrow",p.Arrow);
        if(Array.IndexOf(Sides,side)>=0)p.Side=side;
        if(Array.IndexOf(Arrows,arrow)>=0)p.Arrow=arrow;
        p.Radius=Math.Max(30,Math.Min(p.Side/2-4,Read(root,"radius",p.Radius)));
        p.Intensity=Math.Max(0,Math.Min(60,Read(root,"intensity",p.Intensity)));
        p.Tint=Math.Max(0,Math.Min(TintNames.Length-1,Read(root,"tint",0)));
        int family=Themes.FindFamily(root.GetAttribute("family"));
        string variant=root.GetAttribute("variant");
        p.Theme=family>=0?Themes.Encode(family,variant=="light"?1:0):Themes.Migrate(Read(root,"theme",0));
        p.Theme=Themes.AvailableTheme(p.Theme);
        p.AllRoles=Read(root,"allRoles",1)!=0;
        return p;
    }
    public void Save() {
        Directory.CreateDirectory(DirectoryPath);
        string temp=FilePath+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            using(var writer=XmlWriter.Create(temp,new XmlWriterSettings {Indent=true})){
                writer.WriteStartElement("cursor");
                writer.WriteAttributeString("side",Side.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("arrow",Arrow.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("radius",Radius.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("intensity",Intensity.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("tint",Tint.ToString(CultureInfo.InvariantCulture));
                writer.WriteAttributeString("family",Themes.FamilyIds[Themes.Family(Theme)]);
                writer.WriteAttributeString("variant",Themes.Variant(Theme)==1?"light":"dark");
                writer.WriteAttributeString("allRoles",AllRoles?"1":"0");
                writer.WriteEndElement();
            }
            if(File.Exists(FilePath))File.Replace(temp,FilePath,null);else File.Move(temp,FilePath);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
}

static class LoginApplication
{
    const string KeyPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName="BeautiMouseNative";
    static string Command {get{return "\""+Application.ExecutablePath+"\" --apply-saved";}}
    public static bool Enabled {
        get {using(var key=Registry.CurrentUser.OpenSubKey(KeyPath))return key!=null && key.GetValue(ValueName)!=null;}
    }
    public static void RefreshPath() { if(Enabled) SetEnabled(true); }
    public static void SetEnabled(bool enabled) {
        if(enabled){using(var key=Registry.CurrentUser.CreateSubKey(KeyPath)){if(key==null)throw new IOException("无法保存登录启动设置。");key.SetValue(ValueName,Command,RegistryValueKind.String);}}
        else {using(var key=Registry.CurrentUser.OpenSubKey(KeyPath,true)){if(key!=null)key.DeleteValue(ValueName,false);}}
    }
}
