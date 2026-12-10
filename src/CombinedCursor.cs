using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

sealed class CombinedCursor : IDisposable
{
    public readonly Bitmap Image;
    public readonly int Side,HotX,HotY;
    public IntPtr Handle {get;private set;}
    public CombinedCursor(int side,int arrowSize,int radius,int intensity,Color tint,bool boundary,int theme=0,int role=0) {
        Side=side;double factor=arrowSize/24.0;
        int ox=(int)Math.Round(side/2.0-12*factor-3),oy=(int)Math.Round(side/2.0-13*factor-3);
        if(role!=0&&role!=12){ox=(int)Math.Round(side/2.0-14*factor-3);oy=ox;}
        var hot=Themes.Hotspot(role,theme);if(role==12&&!Themes.IsResource(Themes.Family(theme))){hot.X*=.72f;hot.Y*=.72f;}
        HotX=ox+(int)Math.Round(3+hot.X*factor);HotY=oy+(int)Math.Round(3+hot.Y*factor);
        Image=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
        try {
            using(var glow=Artwork.Glow(radius,intensity,tint))using(var g=Graphics.FromImage(Image)) {
                g.DrawImageUnscaled(glow,(side-glow.Width)/2,(side-glow.Height)/2);
                // Render both color variants through exactly the same geometry and sampling path.
                var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(ox+3,oy+3);g.ScaleTransform((float)factor,(float)factor);Themes.Draw(g,role,theme);g.Restore(state);
                if(boundary) {
                    using(var pen=new Pen(Color.FromArgb(240,40,220,135),2)) {
                        int inset=4,length=22,end=side-5;
                        g.DrawLines(pen,new Point[]{new Point(inset,inset+length),new Point(inset,inset),new Point(inset+length,inset)});
                        g.DrawLines(pen,new Point[]{new Point(end-length,inset),new Point(end,inset),new Point(end,inset+length)});
                        g.DrawLines(pen,new Point[]{new Point(inset,end-length),new Point(inset,end),new Point(inset+length,end)});
                        g.DrawLines(pen,new Point[]{new Point(end-length,end),new Point(end,end),new Point(end,end-length)});
                    }
                }
            }
            using(var dib=new DibSurface(Image,false)) {
                int stride=((side+15)/16)*2;
                var mask=Native.CreateBitmap(side,side,1,1,new byte[stride*side]);Native.Check(mask!=IntPtr.Zero);
                try {
                    var info=new Native.IconInfo {Icon=false,HotX=(uint)HotX,HotY=(uint)HotY,Mask=mask,Color=dib.Bitmap};
                    dib.Deselect();
                    Handle=Native.CreateIconIndirect(ref info);Native.Check(Handle!=IntPtr.Zero);
                } finally {Native.DeleteObject(mask);}
            }
        } catch {Image.Dispose();throw;}
    }
    public void Apply(uint id=32512) {
        var copy=Native.CopyIcon(Handle);Native.Check(copy!=IntPtr.Zero);
        if(!Native.SetSystemCursor(copy,id)) {Native.DestroyCursor(copy);Native.Check(false);}
    }
    public void Dispose() {if(Handle!=IntPtr.Zero){Native.DestroyCursor(Handle);Handle=IntPtr.Zero;}Image.Dispose();}
}

// Used only by Verification.Run: tests intentionally restore the prior cursor.
sealed class CursorSession : IDisposable
{
    IntPtr original;
    public bool Active {get{return original!=IntPtr.Zero;}}
    public void Apply(CombinedCursor cursor) {
        bool starting=!Active;
        if(starting){original=Native.CopyIcon(Native.LoadCursor(IntPtr.Zero,new IntPtr(32512)));Native.Check(original!=IntPtr.Zero);}
        try {cursor.Apply();}catch {if(starting)Restore();throw;}
    }
    public void Restore() {
        if(!Active)return;
        var saved=original;original=IntPtr.Zero;
        if(!Native.SetSystemCursor(saved,32512)){Native.DestroyIcon(saved);Native.Check(Native.SystemParametersInfo(0x57,0,IntPtr.Zero,0));}
    }
    public void Dispose(){Restore();}
}
