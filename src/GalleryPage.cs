using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// Catalog previews use the same renderer as the real cursors, but do not
// allocate native cursor handles or alter any system state.
sealed class GalleryTile : Button
{
    public readonly int Theme;
    public int Role;
    public bool SelectedTheme;
    public GalleryTile(int theme,int role){
        Theme=theme;Role=role;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
        Text="";AccessibleName=Themes.FamilyNumbers[Themes.Family(theme)]+" / "+Themes.Variants[Themes.Variant(theme)];
        TabStop=true;SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;bool light=Themes.Variant(Theme)==1;
        g.Clear(light?Color.FromArgb(245,247,250):Color.FromArgb(32,36,45));
        var foreground=light?Color.FromArgb(65,75,89):Color.FromArgb(219,224,235);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int pad=Math.Max(4,(int)Math.Ceiling(g.DpiX/96f*4));
        int labelHeight=TextRenderer.MeasureText(g,"深色",Font).Height+pad*2;
        int artHeight=Math.Max(0,Height-labelHeight);
        float scale=Math.Min((Width-pad*4)/36f,(artHeight-pad*2)/36f);
        if(scale>0){
            var state=g.Save();g.TranslateTransform((Width-28*scale)/2,(artHeight-28*scale)/2);g.ScaleTransform(scale,scale);Themes.Draw(g,Role,Theme);g.Restore(state);
        }
        TextRenderer.DrawText(g,Themes.Variants[Themes.Variant(Theme)],Font,new Rectangle(pad,artHeight,Math.Max(1,Width-2*pad),labelHeight-pad/2),foreground,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        if(SelectedTheme||Focused){
            using(var pen=new Pen(SelectedTheme?Color.FromArgb(39,100,214):Color.FromArgb(138,151,173),SelectedTheme?3:1)){
                g.DrawRectangle(pen,2,2,Width-5,Height-5);
            }
        }
    }
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
}

// Embedded catalog. Selecting a tile changes only the pending settings.
sealed class GalleryPage : Panel
{
    static readonly Color Ink=Color.FromArgb(30,39,54),Muted=Color.FromArgb(97,109,127);
    readonly GalleryTile[] tiles=new GalleryTile[Themes.Count];
    readonly ComboBox roles=new ComboBox();
    readonly Panel header=new Panel();
    readonly VerticalPage gallery=new VerticalPage();
    readonly Label roleLabel;
    readonly System.Collections.Generic.List<Panel> cards=new System.Collections.Generic.List<Panel>();
    public event EventHandler ThemeSelected;
    public int SelectedTheme {get;private set;}
    static Label LabelAt(string text,int x,int y,int w,int h,Color ink,bool bold=false){
        return new Label{Text=text,Location=new Point(x,y),Size=new Size(w,h),ForeColor=ink,Font=new Font("Microsoft YaHei UI",10,bold?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,AutoEllipsis=true};
    }
    public GalleryPage(int initialTheme,int initialRole){
        BackColor=Color.FromArgb(240,243,248);ForeColor=Ink;
        header.BackColor=Color.White;roleLabel=LabelAt("指针类型",0,0,100,30,Ink);header.Controls.Add(roleLabel);
        roles.DropDownStyle=ComboBoxStyle.DropDownList;roles.Items.AddRange(Themes.Roles);roles.SelectedIndex=initialRole;header.Controls.Add(roles);
        foreach(int family in Themes.GalleryOrder){
            var card=new Panel{BackColor=Color.White};
            card.Controls.Add(LabelAt(Themes.FamilyNumbers[family],0,0,100,24,Ink,true));
            card.Controls.Add(LabelAt(Themes.FamilyNames[family],0,0,100,20,Muted));
            for(int variant=0;variant<2;variant++){
                int theme=Themes.Encode(family,variant);var tile=new GalleryTile(theme,initialRole);tiles[theme]=tile;
                tile.Click+=delegate(object sender,EventArgs e){
                    SyncTheme(((GalleryTile)sender).Theme);
                    var handler=ThemeSelected;if(handler!=null)handler(this,EventArgs.Empty);
                };
                card.Controls.Add(tile);
            }
            cards.Add(card);gallery.Content.Controls.Add(card);
        }
        Controls.Add(header);Controls.Add(gallery);
        roles.SelectedIndexChanged+=delegate{foreach(var tile in tiles){if(tile==null)continue;tile.Role=roles.SelectedIndex;tile.Invalidate();}};
        SyncTheme(initialTheme);
    }
    static int Columns(float s,int width){return width>=UiLayout.Px(s,690)?3:width>=UiLayout.Px(s,450)?2:1;}
    int ContentHeight(int columns,int cardH,int gap){return ((cards.Count+columns-1)/columns)*(cardH+gap)-gap;}
    public void Arrange(float s){
        int gap=UiLayout.Px(s,10),headerH=UiLayout.Px(s,42),pad=UiLayout.Px(s,12);
        UiLayout.Set(header,0,0,Width,headerH);
        UiLayout.Set(roleLabel,pad,UiLayout.Px(s,5),UiLayout.Px(s,86),UiLayout.Px(s,32));
        UiLayout.Set(roles,pad+UiLayout.Px(s,90),UiLayout.Px(s,8),Math.Min(UiLayout.Px(s,260),Math.Max(1,Width-2*pad-UiLayout.Px(s,90))),UiLayout.Px(s,30));
        UiLayout.Set(gallery,0,headerH+gap,Width,Math.Max(1,Height-headerH-gap));
        int cardH=UiLayout.Px(s,128),w=gallery.Width,columns=Columns(s,w),h=ContentHeight(columns,cardH,gap);
        if(h>gallery.Height){w=gallery.AvailableWidth(s,true);columns=Columns(s,w);h=ContentHeight(columns,cardH,gap);}
        gallery.Arrange(w,h,delegate{
            int cw=(w-(columns-1)*gap)/columns;
            for(int i=0;i<cards.Count;i++){
                var card=cards[i];int col=i%columns;
                int x=col*(cw+gap),width=col==columns-1?w-x:cw;
                UiLayout.Set(card,x,(i/columns)*(cardH+gap),width,cardH);
                int inset=UiLayout.Px(s,10),tileGap=UiLayout.Px(s,6),top=UiLayout.Px(s,48),tileW=(width-2*inset-tileGap)/2;
                UiLayout.Set(card.Controls[0],inset,UiLayout.Px(s,3),width-2*inset,UiLayout.Px(s,24));
                UiLayout.Set(card.Controls[1],inset,UiLayout.Px(s,26),width-2*inset,UiLayout.Px(s,20));
                UiLayout.Set(card.Controls[2],inset,top,tileW,cardH-top-inset);
                UiLayout.Set(card.Controls[3],inset+tileW+tileGap,top,width-2*inset-tileGap-tileW,cardH-top-inset);
            }
        });
    }
    public void SyncTheme(int theme){
        SelectedTheme=theme;
        foreach(var tile in tiles){if(tile==null)continue;tile.SelectedTheme=tile.Theme==theme;tile.Invalidate();}
    }
    public bool HasHorizontalOverflow {get{return gallery.HorizontalScroll.Visible;}}
}
