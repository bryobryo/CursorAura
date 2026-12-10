using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Reflection;
using System.Text;

// Compiled into the executable: data only, never loads external executable code.
static class CursorAssets
{
    sealed class Frame {
        public int W,H,X,Y; public byte[] Png;
    }
    sealed class Pack {
        public string Notice; public Frame[] Frames;
    }
    static readonly Dictionary<string,Pack> Packs=new Dictionary<string,Pack>();
    static readonly Assembly Assembly=typeof(CursorAssets).Assembly;
    public static bool Available(string number){return Array.IndexOf(Assembly.GetManifestResourceNames(),"CursorAura.Assets."+number)>=0;}
    static Pack Get(string number){
        Pack p;if(Packs.TryGetValue(number,out p))return p;
        using(var s=Assembly.GetManifestResourceStream("CursorAura.Assets."+number)){
            if(s==null)throw new InvalidDataException("Missing cursor asset pack: "+number);
            using(var r=new BinaryReader(s)){
                if(r.ReadUInt32()!=0x31304143)throw new InvalidDataException("Bad cursor asset magic");
                int n=r.ReadInt32();if(n<1||n>1000000)throw new InvalidDataException("Bad license length");
                var notice=r.ReadBytes(n);if(notice.Length!=n)throw new EndOfStreamException();
                p=new Pack{Notice=Encoding.UTF8.GetString(notice),Frames=new Frame[26]};
                for(int i=0;i<p.Frames.Length;i++){
                    var f=new Frame{W=r.ReadInt32(),H=r.ReadInt32(),X=r.ReadInt32(),Y=r.ReadInt32()};
                    int len=r.ReadInt32();if(f.W<1||f.W>256||f.H<1||f.H>256||f.X<0||f.X>=f.W||f.Y<0||f.Y>=f.H||len<1||len>1048576)throw new InvalidDataException("Invalid cursor frame");
                    f.Png=r.ReadBytes(len);if(f.Png.Length!=len)throw new EndOfStreamException();p.Frames[i]=f;
                }
                if(s.Position!=s.Length)throw new InvalidDataException("Unexpected cursor data");
            }
        }
        Packs.Add(number,p);return p;
    }
    static Frame GetFrame(string number,int variant,int role){return Get(number).Frames[variant*13+role];}
    static RectangleF Bounds(Frame f){float scale=28f/Math.Max(f.W,f.H);return new RectangleF((28-f.W*scale)/2,(28-f.H*scale)/2,f.W*scale,f.H*scale);}
    public static PointF Hotspot(string number,int variant,int role){var f=GetFrame(number,variant,role);var b=Bounds(f);return new PointF(b.X+f.X*b.Width/f.W,b.Y+f.Y*b.Height/f.H);}
    public static void Draw(Graphics g,string number,int variant,int role){
        var f=GetFrame(number,variant,role);var state=g.Save();
        try{g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
            using(var s=new MemoryStream(f.Png,false))using(var im=new Bitmap(s)){
                if(im.Width!=f.W||im.Height!=f.H)throw new InvalidDataException("Cursor image dimensions mismatch");
                g.DrawImage(im,Bounds(f),new RectangleF(0,0,f.W,f.H),GraphicsUnit.Pixel);
            }
        }finally{g.Restore(state);}
    }
    public static string Notices(){var text=new StringBuilder();foreach(string number in new string[]{"07","08","09","10"})if(Available(number))text.AppendLine(Get(number).Notice).AppendLine();return text.ToString();}
}
