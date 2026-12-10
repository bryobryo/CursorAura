using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

static class Artwork
{
    public static GraphicsPath ArrowPath() {
        var p=new GraphicsPath();
        p.AddBezier(2,5,1.3f,1.5f,3,.8f,5.8f,2.2f);
        p.AddBezier(5.8f,2.2f,11,4.6f,17.8f,8,21.8f,10.5f);
        p.AddBezier(21.8f,10.5f,24.3f,12,23.4f,14.4f,20.8f,15.3f);
        p.AddBezier(20.8f,15.3f,18.4f,16.1f,16.3f,16.6f,14.8f,18);
        p.AddBezier(14.8f,18,13.3f,19.7f,12.2f,22.1f,10.7f,24.1f);
        p.AddBezier(10.7f,24.1f,9.1f,26.6f,6.5f,26.2f,5.9f,23.3f);
        p.AddBezier(5.9f,23.3f,4.6f,18.2f,3.1f,10.6f,2,5);
        p.CloseFigure(); return p;
    }
    public static Bitmap Glow(int radius,int intensity,Color color) {
        int side=radius*2+4;
        var bitmap=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
        var bytes=new byte[side*side*4];
        for(int y=0;y<side;y++) for(int x=0;x<side;x++) {
            double dx=(x+.5-side/2.0)/radius,dy=(y+.5-side/2.0)/radius,r2=dx*dx+dy*dy;
            int a=r2>=1?0:(int)Math.Round(255*intensity/100.0*Math.Exp(-2.2*r2)*Math.Pow(1-r2,2));
            int i=(y*side+x)*4;
            bytes[i]=(byte)((color.B*a+127)/255); bytes[i+1]=(byte)((color.G*a+127)/255);
            bytes[i+2]=(byte)((color.R*a+127)/255); bytes[i+3]=(byte)a;
        }
        var data=bitmap.LockBits(new Rectangle(0,0,side,side),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
        try { for(int y=0;y<side;y++) Marshal.Copy(bytes,y*side*4,IntPtr.Add(data.Scan0,y*data.Stride),side*4); }
        finally { bitmap.UnlockBits(data); }
        return bitmap;
    }
    public static Bitmap Arrow(double factor) {
        int side=(int)Math.Ceiling(28*factor+6),ss=4;
        using(var large=new Bitmap(side*ss,side*ss,PixelFormat.Format32bppPArgb)) {
            using(var g=Graphics.FromImage(large)) using(var path=ArrowPath())
            using(var fill=new SolidBrush(Color.FromArgb(11,11,15)))
            using(var outline=new Pen(Color.FromArgb(228,230,235),1.8f)) {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.ScaleTransform(ss,ss);g.TranslateTransform(3,3);g.ScaleTransform((float)factor,(float)factor);
                outline.LineJoin=LineJoin.Round;g.FillPath(fill,path);g.DrawPath(outline,path);
            }
            var bitmap=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(bitmap)) {
                g.CompositingMode=CompositingMode.SourceCopy;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
                g.DrawImage(large,new Rectangle(0,0,side,side));
            }
            return bitmap;
        }
    }
}

// Layered windows require premultiplied alpha. CreateIconIndirect takes straight alpha.
sealed class DibSurface : IDisposable
{
    public IntPtr DC,Bitmap; IntPtr previous;
    public IntPtr Pixels {get;private set;}
    public readonly int Width,Height;
    public DibSurface(Bitmap source,bool premultiplied=true) {
        Width=source.Width;Height=source.Height;
        try {
            DC=Native.CreateCompatibleDC(IntPtr.Zero);Native.Check(DC!=IntPtr.Zero);
            var info=new Native.BitmapInfo {Size=40,Width=Width,Height=-Height,Planes=1,Bits=32};
            IntPtr pixels;Bitmap=Native.CreateDIBSection(DC,ref info,0,out pixels,IntPtr.Zero,0);Native.Check(Bitmap!=IntPtr.Zero);
            Pixels=pixels;
            previous=Native.SelectObject(DC,Bitmap);Native.Check(previous!=IntPtr.Zero && previous!=new IntPtr(-1));
            var data=source.LockBits(new Rectangle(0,0,Width,Height),ImageLockMode.ReadOnly,premultiplied?PixelFormat.Format32bppPArgb:PixelFormat.Format32bppArgb);
            try {
                var row=new byte[Width*4];
                for(int y=0;y<Height;y++) {Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);Marshal.Copy(row,0,IntPtr.Add(pixels,y*row.Length),row.Length);}
            } finally {source.UnlockBits(data);}
        } catch {Dispose();throw;}
    }
    public void Deselect() {
        if(previous!=IntPtr.Zero && previous!=new IntPtr(-1) && DC!=IntPtr.Zero) {
            IntPtr result=Native.SelectObject(DC,previous);
            Native.Check(result!=IntPtr.Zero && result!=new IntPtr(-1));
        }
        previous=IntPtr.Zero;
    }
    public void Dispose() {
        if(previous!=IntPtr.Zero && previous!=new IntPtr(-1) && DC!=IntPtr.Zero) Native.SelectObject(DC,previous);
        previous=IntPtr.Zero;
        if(Bitmap!=IntPtr.Zero) {Native.DeleteObject(Bitmap);Bitmap=IntPtr.Zero;}
        Pixels=IntPtr.Zero;
        if(DC!=IntPtr.Zero) {Native.DeleteDC(DC);DC=IntPtr.Zero;}
    }
}

sealed class ArrowCursor : IDisposable
{
    public IntPtr Handle; public readonly double OffsetX,OffsetY;
    public ArrowCursor(double factor) {
        OffsetX=(12-2.6)*factor;OffsetY=(13-2.7)*factor;
        using(var image=Artwork.Arrow(factor)) using(var dib=new DibSurface(image,false)) {
            int stride=((image.Width+15)/16)*2;
            IntPtr mask=Native.CreateBitmap(image.Width,image.Height,1,1,new byte[stride*image.Height]);
            Native.Check(mask!=IntPtr.Zero);
            try {
                var info=new Native.IconInfo {Icon=false,HotX=(uint)Math.Round(3+2.6*factor),HotY=(uint)Math.Round(3+2.7*factor),Mask=mask,Color=dib.Bitmap};
                dib.Deselect();
                Handle=Native.CreateIconIndirect(ref info);Native.Check(Handle!=IntPtr.Zero);
            } finally {Native.DeleteObject(mask);}
        }
    }
    public void Apply() {
        IntPtr copy=Native.CopyIcon(Handle);Native.Check(copy!=IntPtr.Zero);
        if(!Native.SetSystemCursor(copy,32512)) {Native.DestroyCursor(copy);Native.Check(false);}
    }
    public void Dispose() {if(Handle!=IntPtr.Zero) {Native.DestroyCursor(Handle);Handle=IntPtr.Zero;}}
}
