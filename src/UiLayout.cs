using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

static class UiLayout
{
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    public static float Scale(Control c){
        if(!c.IsHandleCreated)return 1f;
        try{uint dpi=GetDpiForWindow(c.Handle);if(dpi>0)return dpi/96f;}catch(EntryPointNotFoundException){}
        using(var g=c.CreateGraphics())return g.DpiX/96f;
    }
    public static int Px(float s,int value){return (int)Math.Round(s*value);}
    public static void Place(Control c,float s,int x,int y,int w,int h){c.SetBounds(Px(s,x),Px(s,y),Math.Max(1,Px(s,w)),Math.Max(1,Px(s,h)));}
    public static void Set(Control c,int x,int y,int w,int h){c.SetBounds(x,y,Math.Max(1,w),Math.Max(1,h));}
}

// Keep design coordinates separate from device pixels. Resize only horizontally
// inside a card; vertical spacing follows the current monitor DPI.
sealed class CardLayout
{
    readonly Dictionary<Control,Rectangle> original=new Dictionary<Control,Rectangle>();
    readonly int designWidth;
    public CardLayout(Control parent,int width){designWidth=width;foreach(Control c in parent.Controls)original.Add(c,c.Bounds);}
    public void Apply(float scale,int width){
        float sx=width/(float)designWidth;
        foreach(var item in original){var r=item.Value;UiLayout.Set(item.Key,(int)Math.Round(r.X*sx),UiLayout.Px(scale,r.Y),(int)Math.Round(r.Width*sx),UiLayout.Px(scale,r.Height));}
    }
}

// Only the content viewport may scroll. Reserve the scrollbar gutter before
// measuring cards, so the appearance of a vertical bar never forces horizontal overflow.
sealed class VerticalPage : Panel
{
    public readonly Panel Content=new Panel();
    public VerticalPage(){AutoScroll=true;Margin=Padding.Empty;Padding=Padding.Empty;Content.Margin=Padding.Empty;Controls.Add(Content);}
    public int AvailableWidth(float scale,bool scroll){
        int gutter=scroll?Math.Max(SystemInformation.VerticalScrollBarWidth,UiLayout.Px(scale,20)):0;
        return Math.Max(1,Width-gutter);
    }
    public void Arrange(int width,int height,Action layout){
        int oldY=-AutoScrollPosition.Y;
        SuspendLayout();Content.SuspendLayout();
        AutoScrollPosition=Point.Empty;
        AutoScrollMinSize=Size.Empty;
        Content.SetBounds(0,0,Math.Max(1,width),Math.Max(1,height));
        layout();
        AutoScrollMinSize=new Size(0,Math.Max(0,height));
        Content.ResumeLayout(false);ResumeLayout(true);
        AutoScrollPosition=new Point(0,Math.Min(oldY,Math.Max(0,height-ClientSize.Height)));
    }
}
