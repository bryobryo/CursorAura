using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

static class Verification
{
    static void Assert(bool condition,string text){if(!condition)throw new Exception(text);}
    static void Paint(CombinedCursor cursor,Color background,bool save) {
        int side=cursor.Side;
        using(var expected=new Bitmap(side,side,PixelFormat.Format32bppPArgb)) {
            using(var g=Graphics.FromImage(expected))g.Clear(background);
            using(var native=new DibSurface(expected)) {
                // Zero dimensions use the cursor's own dimensions rather than forcing a larger drawing.
                Native.Check(Native.DrawIconEx(native.DC,0,0,cursor.Handle,0,0,0,IntPtr.Zero,3));
                using(var g=Graphics.FromImage(expected))g.DrawImageUnscaled(cursor.Image,0,0);
                var actual=new byte[side*side*4];Marshal.Copy(native.Pixels,actual,0,actual.Length);
                var data=expected.LockBits(new Rectangle(0,0,side,side),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
                try {
                    var row=new byte[side*4];
                    for(int y=0;y<side;y++) {
                        Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                        for(int x=0;x<side;x++)for(int c=0;c<3;c++)Assert(Math.Abs(row[x*4+c]-actual[(y*side+x)*4+c])<=2,"Native rendering differs at size "+side+" x="+x+" y="+y);
                    }
                }finally{expected.UnlockBits(data);}
                if(save) {
                    using(var output=new Bitmap(side,side,PixelFormat.Format32bppArgb)) {
                        var dst=output.LockBits(new Rectangle(0,0,side,side),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
                        try {
                            for(int i=3;i<actual.Length;i+=4)actual[i]=255;
                            for(int y=0;y<side;y++)Marshal.Copy(actual,y*side*4,IntPtr.Add(dst.Scan0,y*dst.Stride),side*4);
                        }finally{output.UnlockBits(dst);}
                        output.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"native-render-"+side+"-"+(background.R>128?"light":"dark")+".png"));
                    }
                }
            }
        }
    }
    public static void RunUpdateTests(){
        UpdatePackageTests.Run();
        Assert(UpdateService.ManifestUrl=="https://github.com/bryobryo/CursorAura/releases/latest/download/latest.json","Fixed GitHub URL");
        Assert(UpdateService.ParseManifest("{\"version\":\"v0.10.0\"}").Version=="0.10.0","Parse manifest");
        Assert(UpdateService.ParseVersion("0.10.0").CompareTo(UpdateService.ParseVersion("0.9.0"))>0,"Numeric version comparison");
        Assert(UpdateService.ParseVersion("v0.8.0").Equals(UpdateService.ParseVersion("0.8.0.0")),"Normalize versions");
        var hash=new string('a',64);
        var manifest=UpdateService.ParseManifest("{\"version\":\"0.9.0\",\"sha256\":\""+hash+"\",\"size\":123}");
        Assert(manifest.CanInstall&&manifest.Size==123,"Installable manifest");
        Assert(UpdateService.AssetUrl(manifest)=="https://github.com/bryobryo/CursorAura/releases/download/v0.9.0/CursorAura.exe","Version-pinned asset");
        Assert(!UpdateService.ParseManifest("{\"version\":\"0.9.0\"}").CanInstall,"Legacy manifest check only");
        Assert(!UpdateService.AllowedUri(new Uri("https://github.com.example.org/file")),"Reject non-GitHub address");
        Assert(!UpdateService.AllowedUri(new Uri("http://github.com/file")),"Reject HTTP");
        bool rejected=false;try{UpdateService.ParseManifest("{\"version\":7}");}catch(InvalidDataException){rejected=true;}Assert(rejected,"Reject invalid version field");
        rejected=false;try{UpdateService.ParseManifest("{\"version\":\"0.9.0\",\"sha256\":\"bad\",\"size\":1}");}catch(InvalidDataException){rejected=true;}Assert(rejected,"Reject invalid hash");
        rejected=false;try{UpdateService.ParseVersion("0.8.0-beta");}catch(InvalidDataException){rejected=true;}Assert(rejected,"Reject prerelease version");
    }
    public static void RunAssetTests(){
        foreach(string slot in new string[]{"07","08","09","10"}) Assert(CursorAssets.Available(slot),"Missing cursor assets: "+slot);
        Assert(Themes.GalleryOrder.Length==10 && Themes.Count==20,"Complete theme catalog");
        foreach(int family in Themes.GalleryOrder)for(int v=0;v<2;v++)for(int role=0;role<Themes.Ids.Length;role++){
            int theme=Themes.Encode(family,v);var h=Themes.Hotspot(role,theme);
            Assert(h.X>=0&&h.X<=28&&h.Y>=0&&h.Y<=28,"Asset hotspot outside drawing area");
            using(var bitmap=new Bitmap(112,112,PixelFormat.Format32bppArgb)){
                using(var g=Graphics.FromImage(bitmap)){g.TranslateTransform(8,8);g.ScaleTransform(3,3);Themes.Draw(g,role,theme);}
                bool visible=false;for(int y=0;y<112&&!visible;y++)for(int x=0;x<112;x++)if(bitmap.GetPixel(x,y).A>0){visible=true;break;}
                Assert(visible,"Empty cursor image");
            }
        }
        Assert(CursorAssets.Notices().Length>0,"Asset attribution missing");
    }
    public static void Run() {
        RunUpdateTests();RunAssetTests();
        string before=Native.CursorDescription(Native.LoadCursor(IntPtr.Zero,new IntPtr(32512)));
        using(var session=new CursorSession()) {
            foreach(int side in new int[]{128,256,384,512,768,1024}) {
                using(var cursor=new CombinedCursor(side,48,side/2-4,22,Color.FromArgb(70,182,249),true)) {
                    string expected=side+"x"+side+"@"+cursor.HotX+","+cursor.HotY;
                    Assert(Native.CursorDescription(cursor.Handle)==expected,"CreateIconIndirect dimensions/hotspot");
                    Paint(cursor,Color.FromArgb(250,250,250),side==512);Paint(cursor,Color.FromArgb(16,16,20),side==512);
                    session.Apply(cursor);
                    string installed=Native.CursorDescription(Native.LoadCursor(IntPtr.Zero,new IntPtr(32512)));
                    Assert(installed==expected,"SetSystemCursor dimensions/hotspot");
                    Console.WriteLine("PASS create, native alpha rendering, full corner markers and system readback: "+installed);
                }
            }
            session.Restore();Assert(Native.CursorDescription(Native.LoadCursor(IntPtr.Zero,new IntPtr(32512)))==before,"Restore original cursor");
        }
        Console.WriteLine("PASS restored original cursor: "+before);
        using(var process=Process.GetCurrentProcess()) {
            uint gdiBefore=Native.GetGuiResources(process.Handle,0);
            for(int i=0;i<30;i++)using(var cursor=new CombinedCursor(384,48,180,22,Color.Blue,false)){}
            uint gdiAfter=Native.GetGuiResources(process.Handle,0);Assert(gdiAfter<=gdiBefore+2,"Native cursor GDI leak");
            Console.WriteLine("PASS 30 resource cycles: GDI "+gdiBefore+" -> "+gdiAfter);
        }
        Assert(Themes.FamilyIds.Length==Themes.FamilyNames.Length&&Themes.FamilyIds.Length==Themes.FamilySources.Length,"Theme catalog mismatch");
        Assert(Themes.FamilyNumbers.Length==Themes.FamilyIds.Length,"Gallery catalog mismatch");
        var numbers=new System.Collections.Generic.HashSet<string>();
        var galleryFamilies=new System.Collections.Generic.HashSet<int>();
        foreach(int family in Themes.GalleryOrder){
            Assert(family>=0&&family<Themes.FamilyIds.Length&&galleryFamilies.Add(family),"Invalid gallery order");
            Assert(numbers.Add(Themes.FamilyNumbers[family]),"Duplicate public shape number");
        }
        for(int family=0;family<Themes.FamilyIds.Length;family++){
            Assert(Themes.FindFamily(Themes.FamilyIds[family])==family,"Duplicate theme ID");
            for(int variant=0;variant<2;variant++){
                int encoded=Themes.Encode(family,variant);
                Assert(Themes.Family(encoded)==family&&Themes.Variant(encoded)==variant,"Theme encode/decode mismatch");
            }
            if(!Themes.Available(family))continue;
            for(int role=0;role<Themes.Ids.Length;role++){
                if(!Themes.IsResource(family))Assert(Themes.Hotspot(role,Themes.Encode(family,0))==Themes.Hotspot(role,Themes.Encode(family,1)),"Variant hotspot mismatch");
            }
        }
        for(int theme=0;theme<Themes.Count;theme++)if(Themes.Available(Themes.Family(theme)))for(int role=0;role<Themes.Ids.Length;role++){
            var p=new Preferences{Theme=theme,Side=128,Arrow=80,Radius=60};
            using(var cursor=p.CreateCursor(role)){
                Assert(cursor.HotX>=0&&cursor.HotX<cursor.Side&&cursor.HotY>=0&&cursor.HotY<cursor.Side,"Invalid theme hotspot");
                Assert(Native.CursorDescription(cursor.Handle)==cursor.Side+"x"+cursor.Side+"@"+cursor.HotX+","+cursor.HotY,"Theme resource mismatch");
            }
        }
        Console.WriteLine("PASS all "+(Themes.GalleryOrder.Length*2*Themes.Ids.Length)+" theme resources created (not installed by self-test).");
        Console.WriteLine("These checks cover in-memory objects and DrawIconEx, not the actual display driver's cursor presentation or movement latency.");
    }
}
