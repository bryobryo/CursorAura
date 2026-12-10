using System;
using System.Drawing;
using System.Drawing.Drawing2D;

static class Themes
{
    // Stable family IDs are saved instead of display indices. Even = dark, odd = light.
    public static readonly string[] Sources={"原创设计","Windows","macOS","Linux"};
    public static readonly string[] FamilyIds={"rounded","geometric","minimal","bold","windows-classic","macos","adwaita","breeze","faceted","bibata"};
    public static readonly string[] FamilyNames={"柔和圆角","锐角几何","极简细线","粗描边","经典箭头（原创）","Capitaine","Adwaita","Breeze","切面箭头","Bibata Modern"};
    // Public catalog numbers are stable and independent of display order and saved IDs.
    public static readonly string[] FamilyNumbers={"01","02","03","04","06","07","08","09","05","10"};
    public static readonly int[] GalleryOrder=Array.FindAll(new int[]{0,1,2,3,8,4,5,6,7,9},Available);
    public static bool IsResource(int family){return family==5||family==6||family==7||family==9;}
    public static bool Available(int family){return !IsResource(family)||CursorAssets.Available(FamilyNumbers[family]);}
    public static int AvailableTheme(int theme){int family=Family(theme);return Available(family)?theme:Encode(Available(6)?6:0,Variant(theme));}
    public static string FamilyLabel(int family){return FamilyNumbers[family]+" · "+FamilyNames[family];}
    public static readonly int[] FamilySources={0,0,0,0,0,2,3,3,0,3};
    public static readonly string[] Variants={"深色","浅色"};
    public static int Count {get{return FamilyIds.Length*Variants.Length;}}
    public static int Encode(int family,int variant){return family*2+variant;}
    public static int Family(int theme){return theme/2;}
    public static int Variant(int theme){return theme%2;}
    public static int FindFamily(string id){return Array.IndexOf(FamilyIds,id);}
    public static int Migrate(int old){switch(old){case 1:return Encode(4,1);case 2:return Encode(1,0);case 3:return Encode(8,0);default:return Encode(0,0);}}
    public static readonly string[] Roles={"普通选择","文本选择","忙碌","精确选择","备用选择","斜向调整（左上/右下）","斜向调整（右上/左下）","水平调整","垂直调整","移动","不可用","链接选择","后台工作"};
    public static readonly uint[] Ids={32512,32513,32514,32515,32516,32642,32643,32644,32645,32646,32648,32649,32650};
    public static PointF Hotspot(int role,int theme){
        int family=Family(theme);
        if(IsResource(family))return CursorAssets.Hotspot(FamilyNumbers[family],Variant(theme),role);
        if(role==0||role==12){if(family==0)return P(2.6f,2.7f);if(family==5)return P(4,2);return P(3,2);}
        if(role==11)return P(11,2);
        if(role==4)return P(14,2);
        return P(14,14);
    }
    static void Shape(Graphics g,Brush fill,Pen outline,GraphicsPath p){g.FillPath(fill,p);g.DrawPath(outline,p);}
    static void Polygon(Graphics g,Brush fill,Pen outline,params PointF[] points){using(var p=new GraphicsPath()){p.AddPolygon(points);Shape(g,fill,outline,p);}}
    static PointF P(float x,float y){return new PointF(x,y);}
    static void Line(Graphics g,Pen outer,Pen inner,params PointF[] p){g.DrawLines(outer,p);g.DrawLines(inner,p);}
    static void Arrow(Graphics g,int family,Brush fill,Pen edge){
        switch(family){
        case 0: using(var p=Artwork.ArrowPath())Shape(g,fill,edge,p);break;
        case 1: Polygon(g,fill,edge,P(3,2),P(25,13),P(15,16),P(10,26));break;
        case 2: Polygon(g,fill,edge,P(3,2),P(19,17),P(11,16),P(8,25));break;
        case 3: Polygon(g,fill,edge,P(3,2),P(26,19),P(16,19),P(20,27),P(13,29),P(9,20),P(3,26));break;
        case 4: Polygon(g,fill,edge,P(3,2),P(3,25),P(9,19),P(14,28),P(18,26),P(13,17),P(23,17));break;
        default: Polygon(g,fill,edge,P(3,2),P(24,14),P(15,15),P(10,25),P(8,14));break;
        }
    }
    static void DoubleArrow(Graphics g,Brush fill,Pen edge,float angle){
        var state=g.Save();g.TranslateTransform(14,14);g.RotateTransform(angle);g.TranslateTransform(-14,-14);
        Polygon(g,fill,edge,P(1,14),P(8,7),P(8,12),P(20,12),P(20,7),P(27,14),P(20,21),P(20,16),P(8,16),P(8,21));g.Restore(state);
    }
    public static void Draw(Graphics g,int role,int theme){
        int family=Family(theme);bool light=Variant(theme)==1;
        if(IsResource(family)){CursorAssets.Draw(g,FamilyNumbers[family],Variant(theme),role);return;}
        Color fc=light?Color.FromArgb(250,250,252):Color.FromArgb(11,11,15);
        Color ec=light?Color.FromArgb(32,36,44):Color.FromArgb(228,230,235);
        float stroke=family==2?1.1f:family==3?2.5f:family==5?1.9f:family==6?1.8f:1.6f;
        float line=family==2?1.5f:family==3?3.1f:2.2f;
        using(var fill=new SolidBrush(fc))using(var edge=new Pen(ec,stroke))using(var outer=new Pen(ec,line+2.1f))using(var inner=new Pen(fc,line)){
            bool sharp=family==1||family==2||family==7||family==8;
            edge.LineJoin=outer.LineJoin=inner.LineJoin=sharp?LineJoin.Bevel:LineJoin.Round;
            outer.StartCap=outer.EndCap=inner.StartCap=inner.EndCap=sharp?LineCap.Flat:LineCap.Round;
            switch(role){
            case 0: Arrow(g,family,fill,edge);break;
            case 1: float bar=family==2?4:family==3?8:6;Line(g,outer,inner,P(14-bar,2),P(14+bar,2));Line(g,outer,inner,P(14,2),P(14,26));Line(g,outer,inner,P(14-bar,26),P(14+bar,26));break;
            case 2: g.DrawEllipse(outer,3,3,22,22);g.DrawEllipse(inner,3,3,22,22);using(var accent=new Pen(Color.FromArgb(70,182,249),3.4f)){accent.StartCap=accent.EndCap=LineCap.Round;g.DrawArc(accent,3,3,22,22,-90,100);}break;
            case 3: Line(g,outer,inner,P(14,2),P(14,10));Line(g,outer,inner,P(14,18),P(14,26));Line(g,outer,inner,P(2,14),P(10,14));Line(g,outer,inner,P(18,14),P(26,14));g.FillEllipse(fill,12,12,4,4);g.DrawEllipse(edge,12,12,4,4);break;
            case 4: Polygon(g,fill,edge,P(14,2),P(25,14),P(18,14),P(18,26),P(10,26),P(10,14),P(3,14));break;
            case 5: DoubleArrow(g,fill,edge,45);break;
            case 6: DoubleArrow(g,fill,edge,-45);break;
            case 7: DoubleArrow(g,fill,edge,0);break;
            case 8: DoubleArrow(g,fill,edge,90);break;
            case 9: Polygon(g,fill,edge,P(14,1),P(20,7),P(16,7),P(16,12),P(21,12),P(21,8),P(27,14),P(21,20),P(21,16),P(16,16),P(16,21),P(20,21),P(14,27),P(8,21),P(12,21),P(12,16),P(7,16),P(7,20),P(1,14),P(7,8),P(7,12),P(12,12),P(12,7),P(8,7));break;
            case 10: using(var red=new Pen(Color.FromArgb(225,65,74),2.8f)){g.DrawEllipse(outer,3,3,22,22);g.DrawEllipse(red,3,3,22,22);g.DrawLine(outer,6,6,22,22);g.DrawLine(red,6,6,22,22);}break;
            case 11: using(var path=new GraphicsPath()){
                path.AddBezier(9,15,9,10,9,2,11,2);path.AddBezier(11,2,14,1,15,3,15,6);path.AddLine(15,6,15,12);path.AddBezier(15,12,17,9,19,10,19,13);path.AddBezier(19,13,21,10,23,12,23,15);path.AddBezier(23,15,26,13,27,16,26,20);path.AddLine(26,20,23,27);path.AddLine(23,27,12,27);path.AddBezier(12,27,9,23,4,18,5,16);path.AddBezier(5,16,6,13,8,13,9,15);path.CloseFigure();Shape(g,fill,edge,path);}break;
            case 12: var saved=g.Save();g.ScaleTransform(.72f,.72f);Arrow(g,family,fill,edge);g.Restore(saved);g.DrawEllipse(outer,17,17,10,10);g.DrawEllipse(inner,17,17,10,10);using(var accent=new Pen(Color.FromArgb(70,182,249),2.3f))g.DrawArc(accent,17,17,10,10,-90,110);break;
            }
        }
    }
    public static void Apply(Preferences p){
        int count=p.AllRoles?Ids.Length:1;
        var cursors=new CombinedCursor[count];
        bool changed=false;
        try{
            // Prepare all resources before touching the current system theme.
            for(int i=0;i<count;i++)cursors[i]=p.CreateCursor(i);
            if(!p.AllRoles){Native.Check(Native.SystemParametersInfo(0x57,0,IntPtr.Zero,0));changed=true;}
            for(int i=0;i<count;i++){changed=true;cursors[i].Apply(Ids[i]);}
        }catch(Exception ex){
            if(changed&&!Native.SystemParametersInfo(0x57,0,IntPtr.Zero,0))throw new InvalidOperationException("应用失败，且无法自动恢复 Windows 指针主题。请手动恢复。",ex);
            throw;
        }finally{foreach(var cursor in cursors)if(cursor!=null)cursor.Dispose();}
    }
}
