using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

sealed class SamplePanel : Panel
{
    public Bitmap Image;
    public bool Dark;
    public SamplePanel(bool dark){Dark=dark;DoubleBuffered=true;BackColor=dark?Color.FromArgb(25,27,34):Color.FromArgb(247,249,252);}
    protected override void OnPaint(PaintEventArgs e) {
        base.OnPaint(e);
        if(Image!=null){
            int pad=UiLayout.Px(e.Graphics.DpiX/96f,12), header=UiLayout.Px(e.Graphics.DpiY/96f,30);
            int space=Math.Max(1,Math.Min(Width-2*pad,Height-header-pad));
            int size=Math.Min(space,Image.Width);
            e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(Image,new Rectangle((Width-size)/2,header+(Height-header-size)/2,size,size));
        }
        using(var b=new SolidBrush(Dark?Color.FromArgb(195,201,213):Color.FromArgb(92,103,119)))
            e.Graphics.DrawString(Dark?"深色背景":"浅色背景",Font,b,UiLayout.Px(e.Graphics.DpiX/96f,12),UiLayout.Px(e.Graphics.DpiY/96f,8));
    }
}

sealed class MainForm : Form
{
    static readonly Color Ink=Color.FromArgb(30,39,54),Muted=Color.FromArgb(97,109,127),Blue=Color.FromArgb(39,100,214),Line=Color.FromArgb(221,227,235);
    readonly ComboBox canvas=new ComboBox(),arrow=new ComboBox(),color=new ComboBox(),family=new ComboBox(),variant=new ComboBox(),role=new ComboBox();
    readonly TrackBar radius=new TrackBar(),intensity=new TrackBar();
    readonly Label radiusValue=new Label(),intensityValue=new Label(),status=new Label();
    readonly CheckBox allRoles=new CheckBox();
    readonly SamplePanel light=new SamplePanel(false),dark=new SamplePanel(true);
    readonly Button apply=new Button(),restore=new Button(),settingsTab=new Button(),galleryTab=new Button(),appTab=new Button();
    Panel settings,preview;
    readonly Panel header=new Panel(),body=new Panel(),footer=new Panel();
    readonly VerticalPage appearancePage=new VerticalPage(),settingsViewport=new VerticalPage();
    Label brand;
    CardLayout settingsLayout,previewLayout;
    bool arranging,presented;
    GalleryPage galleryPage;
    AppSettingsPage appPage;
    int activePage;
    readonly Timer refresh=new Timer();
    CombinedCursor sample;
    Cursor panelCursor;
    bool ready,closing;
    readonly bool enableUpdateCheck;

    static Label TextLabel(string text,int x,int y,int w,int h,Color ink,float size=10,bool bold=false){
        return new Label {Text=text,Location=new Point(x,y),Size=new Size(w,h),ForeColor=ink,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
    }
    static Panel Card(int x,int y,int w,int h){return new Panel{Location=new Point(x,y),Size=new Size(w,h),BackColor=Color.White};}
    static void Combo(ComboBox c,Control parent,int x,int y,int w){c.DropDownStyle=ComboBoxStyle.DropDownList;c.SetBounds(x,y,w,30);c.ForeColor=Ink;parent.Controls.Add(c);}
    static void Slider(TrackBar t,Control parent,int x,int y,int w,int min,int max){t.Minimum=min;t.Maximum=max;t.TickStyle=TickStyle.None;t.AutoSize=false;t.SetBounds(x,y,w,34);t.BackColor=Color.White;parent.Controls.Add(t);}
    static void StyleButton(Button b,string text,int x,int y,int w,bool primary){
        b.Text=text;b.SetBounds(x,y,w,38);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=primary?0:1;b.FlatAppearance.BorderColor=Line;b.BackColor=primary?Blue:Color.White;b.ForeColor=primary?Color.White:Ink;b.Font=new Font("Microsoft YaHei UI",10,FontStyle.Bold);b.UseVisualStyleBackColor=false;
    }
    public MainForm(bool enableUpdateCheck=true){
        this.enableUpdateCheck=enableUpdateCheck;
        SuspendLayout();Text=Program.WindowTitle;ClientSize=new Size(840,590);Font=new Font("Microsoft YaHei UI",10);ForeColor=Ink;BackColor=Color.FromArgb(240,243,248);
        FormBorderStyle=FormBorderStyle.Sizable;MaximizeBox=true;AutoScroll=false;StartPosition=FormStartPosition.CenterScreen;
        AutoScaleMode=AutoScaleMode.None;
        Controls.Add(header);Controls.Add(body);Controls.Add(footer);
        brand=TextLabel("CursorAura",0,0,300,40,Ink,20,true);header.Controls.Add(brand);
        StyleButton(settingsTab,"外观设置",456,27,118,true);header.Controls.Add(settingsTab);
        StyleButton(galleryTab,"主题预览",578,27,118,false);header.Controls.Add(galleryTab);
        StyleButton(appTab,"设置",700,27,116,false);header.Controls.Add(appTab);
        settings=Card(24,92,326,490);preview=Card(366,92,450,490);
        body.Controls.Add(appearancePage);body.Controls.Add(settingsViewport);
        appearancePage.Content.Controls.Add(settings);appearancePage.Content.Controls.Add(preview);
        settings.Controls.Add(TextLabel("主题编号",18,48,135,22,Ink));
        settings.Controls.Add(TextLabel("明暗配色",168,48,140,22,Ink));
        foreach(int index in Themes.GalleryOrder)family.Items.Add(Themes.FamilyNumbers[index]);
        Combo(family,settings,18,73,140);
        variant.Items.AddRange(Themes.Variants);Combo(variant,settings,168,73,140);
        settings.Controls.Add(TextLabel("光晕颜色",18,111,280,22,Ink));
        color.Items.AddRange(Preferences.TintNames);Combo(color,settings,18,135,290);
        settings.Controls.Add(TextLabel("指针大小",18,171,280,22,Ink));
        foreach(int value in Preferences.Arrows)arrow.Items.Add(value+" px");Combo(arrow,settings,18,195,290);
        settings.Controls.Add(TextLabel("光晕半径",18,235,150,24,Ink));
        radiusValue.SetBounds(190,235,118,24);radiusValue.TextAlign=ContentAlignment.MiddleRight;radiusValue.ForeColor=Muted;settings.Controls.Add(radiusValue);
        Slider(radius,settings,12,260,300,30,508);
        settings.Controls.Add(TextLabel("光晕强度",18,304,150,24,Ink));
        intensityValue.SetBounds(190,304,118,24);intensityValue.TextAlign=ContentAlignment.MiddleRight;intensityValue.ForeColor=Muted;settings.Controls.Add(intensityValue);
        Slider(intensity,settings,12,329,300,0,60);
        settings.Controls.Add(TextLabel("光标画布",18,373,280,22,Ink));
        foreach(int value in Preferences.Sides)canvas.Items.Add(value+" × "+value+" px");Combo(canvas,settings,18,397,290);
        allRoles.Text="应用整套指针主题";allRoles.SetBounds(18,444,290,26);settings.Controls.Add(allRoles);
        preview.Controls.Add(TextLabel("效果预览",18,10,410,32,Ink,13,true));
        preview.Controls.Add(TextLabel("指针类型",18,49,100,26,Ink,9));
        role.Items.AddRange(Themes.Roles);Combo(role,preview,120,48,312);
        light.SetBounds(18,92,200,310);dark.SetBounds(232,92,200,310);preview.Controls.Add(light);preview.Controls.Add(dark);
        // Compact the appearance controls; the tab already identifies the page.
        foreach(Control c in settings.Controls)c.Top-=30;
        settingsLayout=new CardLayout(settings,326);previewLayout=new CardLayout(preview,450);
        StyleButton(restore,"恢复系统光标",510,596,142,false);StyleButton(apply,"应用",664,596,152,true);footer.Controls.Add(restore);footer.Controls.Add(apply);
        status.SetBounds(25,630,790,22);status.ForeColor=Muted;status.AutoEllipsis=true;status.TextAlign=ContentAlignment.MiddleLeft;footer.Controls.Add(status);
        Preferences p;
        try{p=Preferences.Load();status.Text="";}catch(Exception ex){p=new Preferences();status.Text="设置读取失败："+ex.Message;}
        canvas.SelectedIndex=Array.IndexOf(Preferences.Sides,p.Side);arrow.SelectedIndex=Array.IndexOf(Preferences.Arrows,p.Arrow);color.SelectedIndex=p.Tint;family.SelectedIndex=Array.IndexOf(Themes.GalleryOrder,Themes.Family(p.Theme));variant.SelectedIndex=Themes.Variant(p.Theme);role.SelectedIndex=0;allRoles.Checked=p.AllRoles;role.Enabled=p.AllRoles;
        radius.Maximum=p.Side/2-4;radius.Value=p.Radius;intensity.Value=p.Intensity;
        refresh.Interval=85;refresh.Tick+=delegate{refresh.Stop();UpdateSample(true);};
        canvas.SelectedIndexChanged+=delegate{int max=Preferences.Sides[canvas.SelectedIndex]/2-4;if(radius.Value>max)radius.Value=max;radius.Maximum=max;Changed();};
        family.SelectedIndexChanged+=delegate{Changed();};variant.SelectedIndexChanged+=delegate{Changed();};
        role.SelectedIndexChanged+=delegate{if(ready&&activePage==0){refresh.Stop();refresh.Start();}};
        allRoles.CheckedChanged+=delegate{role.Enabled=allRoles.Checked;if(!allRoles.Checked)role.SelectedIndex=0;Changed();};
        arrow.SelectedIndexChanged+=delegate{Changed();};color.SelectedIndexChanged+=delegate{Changed();};radius.ValueChanged+=delegate{Changed();};intensity.ValueChanged+=delegate{Changed();};
        galleryPage=new GalleryPage(Current().Theme,role.SelectedIndex);
        galleryPage.Visible=false;body.Controls.Add(galleryPage);
        galleryPage.ThemeSelected+=delegate(object sender,EventArgs e){SelectGalleryTheme();};
        appPage=new AppSettingsPage();settingsViewport.Content.Controls.Add(appPage);settingsViewport.Visible=false;
        apply.Click+=delegate{ApplySettings();};restore.Click+=delegate{RestoreSettings();};
        settingsTab.Click+=delegate{ShowPage(0);};galleryTab.Click+=delegate{ShowPage(1);};appTab.Click+=delegate{ShowPage(2);};
        ready=true;UpdateLabels();UpdateSample(false);ResumeLayout(false);LayoutPages();
    }
    Preferences Current(){return new Preferences{Side=Preferences.Sides[canvas.SelectedIndex],Arrow=Preferences.Arrows[arrow.SelectedIndex],Radius=radius.Value,Intensity=intensity.Value,Tint=color.SelectedIndex,Theme=Themes.Encode(Themes.GalleryOrder[family.SelectedIndex],variant.SelectedIndex),AllRoles=allRoles.Checked};}
    void SelectGalleryTheme(){
        int theme=galleryPage.SelectedTheme;
        if(theme==Current().Theme)return;
        ready=false;
        try{family.SelectedIndex=Array.IndexOf(Themes.GalleryOrder,Themes.Family(theme));variant.SelectedIndex=Themes.Variant(theme);}
        finally{ready=true;}
        Changed();
    }
    void ShowPage(int page){
        if(activePage==page)return;
        refresh.Stop();
        if(page==1)galleryPage.SyncTheme(Current().Theme);
        activePage=page;
        appearancePage.Visible=page==0;galleryPage.Visible=page==1;settingsViewport.Visible=page==2;
        footer.Visible=page!=2;
        LayoutPages();
        SetTabActive(settingsTab,page==0);SetTabActive(galleryTab,page==1);SetTabActive(appTab,page==2);
        if(page==0)UpdateSample(true);
    }
    static void SetTabActive(Button b,bool active){
        b.BackColor=active?Blue:Color.White;b.ForeColor=active?Color.White:Ink;
        b.FlatAppearance.BorderSize=active?0:1;
    }
    void UpdateLabels(){radiusValue.Text=radius.Value+" px";intensityValue.Text=intensity.Value+"%";}
    void Changed(){if(!ready||closing)return;UpdateLabels();status.ForeColor=Muted;status.Text="有未应用的更改";refresh.Stop();if(activePage==0)refresh.Start();}
    bool UpdateSample(bool report){
        if(closing)return false;
        CombinedCursor next=null;Cursor nextCursor=null;
        try{
            next=Current().CreateCursor(role.SelectedIndex);nextCursor=new Cursor(next.Handle);
            light.Cursor=dark.Cursor=nextCursor;light.Image=dark.Image=next.Image;
            var old=sample;var oldCursor=panelCursor;sample=next;next=null;panelCursor=nextCursor;nextCursor=null;
            if(oldCursor!=null)oldCursor.Dispose();if(old!=null)old.Dispose();light.Invalidate();dark.Invalidate();return true;
        }catch(Exception ex){status.Text="无法生成当前光标："+ex.Message;if(report)status.ForeColor=Color.Firebrick;return false;}
        finally{if(nextCursor!=null)nextCursor.Dispose();if(next!=null)next.Dispose();}
    }
    void ApplySettings(){
        refresh.Stop();if(!UpdateSample(true))return;
        bool applied=false;
        try{
            Themes.Apply(Current());applied=true;
            Current().Save();
            if(LoginApplication.Enabled)LoginApplication.SetEnabled(true);
            status.ForeColor=Muted;status.Text="已应用";
        }catch(Exception ex){status.ForeColor=Color.Firebrick;status.Text=applied?"光标已应用，但设置保存失败。":"应用失败。";MessageBox.Show(this,status.Text+"\n"+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    void RestoreSettings(){
        try{Program.RestoreDefault();appPage.SyncStartup();status.ForeColor=Muted;status.Text="已恢复系统光标";}
        catch(Exception ex){appPage.SyncStartup();status.ForeColor=Color.Firebrick;status.Text="恢复未全部完成。";MessageBox.Show(this,ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    void LayoutPages(){
        if(!ready||closing||arranging)return;
        arranging=true;SuspendLayout();
        try{
            float s=UiLayout.Scale(this);int margin=UiLayout.Px(s,16),gap=UiLayout.Px(s,12);
            int w=Math.Max(1,ClientSize.Width-2*margin),h=ClientSize.Height;
            bool compact=w<UiLayout.Px(s,650);int headerH=UiLayout.Px(s,compact?92:62);
            int footerH=activePage==2?0:UiLayout.Px(s,56);
            UiLayout.Set(header,margin,0,w,headerH);
            int tabY=UiLayout.Px(s,compact?48:12),tabH=UiLayout.Px(s,36),tabGap=UiLayout.Px(s,4);
            int tabsW=compact?w:Math.Min(UiLayout.Px(s,350),w/2),tw=(tabsW-2*tabGap)/3,tx=w-tabsW;
            UiLayout.Set(brand,0,UiLayout.Px(s,5),compact?w:Math.Max(1,tx-gap),UiLayout.Px(s,46));
            UiLayout.Set(settingsTab,tx,tabY,tw,tabH);UiLayout.Set(galleryTab,tx+tw+tabGap,tabY,tw,tabH);UiLayout.Set(appTab,tx+2*(tw+tabGap),tabY,tabsW-2*(tw+tabGap),tabH);
            int bodyH=Math.Max(1,h-headerH-footerH-margin);
            UiLayout.Set(body,margin,headerH,w,bodyH);
            UiLayout.Set(footer,margin,headerH+bodyH,w,Math.Max(1,footerH));
            int bw=UiLayout.Px(s,122),aw=UiLayout.Px(s,100),bh=UiLayout.Px(s,36),by=UiLayout.Px(s,10);
            UiLayout.Set(apply,w-aw,by,aw,bh);UiLayout.Set(restore,w-aw-gap-bw,by,bw,bh);
            UiLayout.Set(status,0,by,Math.Max(1,w-aw-bw-2*gap),bh);
            UiLayout.Set(appearancePage,0,0,w,bodyH);UiLayout.Set(settingsViewport,0,0,w,bodyH);UiLayout.Set(galleryPage,0,0,w,bodyH);
            if(activePage==0)ArrangeAppearance(s,gap);
            else if(activePage==1)galleryPage.Arrange(s);
            else{
                int ah=appPage.RequiredHeight(s,w);
                int contentW=settingsViewport.AvailableWidth(s,ah>bodyH);
                ah=appPage.RequiredHeight(s,contentW);
                if(ah>bodyH)contentW=settingsViewport.AvailableWidth(s,true);
                ah=appPage.RequiredHeight(s,contentW);
                settingsViewport.Arrange(contentW,ah,delegate{appPage.Arrange(s,contentW);});
            }
        }finally{ResumeLayout(false);arranging=false;}
    }
    void ArrangeAppearance(float s,int gap){
        int cardH=UiLayout.Px(s,456),w=appearancePage.Width;
        bool stack=w<UiLayout.Px(s,680);int contentH=stack?2*cardH+gap:cardH;
        w=appearancePage.AvailableWidth(s,contentH>appearancePage.Height);
        stack=w<UiLayout.Px(s,680);contentH=stack?2*cardH+gap:cardH;
        if(contentH>appearancePage.Height)w=appearancePage.AvailableWidth(s,true);
        stack=w<UiLayout.Px(s,680);contentH=stack?2*cardH+gap:cardH;
        int left=stack?w:Math.Max(UiLayout.Px(s,300),(w-gap)*41/100),right=stack?w:w-left-gap;
        appearancePage.Arrange(w,contentH,delegate{
            UiLayout.Set(settings,0,0,left,cardH);UiLayout.Set(preview,stack?0:left+gap,stack?cardH+gap:0,right,cardH);
            settingsLayout.Apply(s,left);previewLayout.Apply(s,right);
            // Expand the two samples into the available card height.
            int inset=UiLayout.Px(s,18),top=UiLayout.Px(s,88),sampleGap=UiLayout.Px(s,12),sampleW=(right-2*inset-sampleGap)/2;
            UiLayout.Set(light,inset,top,sampleW,cardH-top-inset);
            UiLayout.Set(dark,inset+sampleW+sampleGap,top,right-2*inset-sampleGap-sampleW,cardH-top-inset);
        });
    }
    // UI-only smoke test: no system cursor replacement, preference writes or network.
    public void VerifyLayout(){
        float s=UiLayout.Scale(this);
        Size[] sizes={new Size(840,590),new Size(720,450),new Size(520,400),new Size(440,330)};
        foreach(var size in sizes){
            ClientSize=new Size(UiLayout.Px(s,size.Width),UiLayout.Px(s,size.Height));
            for(int page=0;page<3;page++){
                ShowPage(page);LayoutPages();Application.DoEvents();
                if(!ClientRectangle.Contains(body.Bounds)||header.Bounds.IntersectsWith(body.Bounds))throw new InvalidOperationException("Content outside window or overlapping header.");
                if(page!=2&&(!ClientRectangle.Contains(footer.Bounds)||footer.Bounds.IntersectsWith(body.Bounds)||!footer.ClientRectangle.Contains(apply.Bounds)||!footer.ClientRectangle.Contains(restore.Bounds)||apply.Bounds.IntersectsWith(restore.Bounds)))throw new InvalidOperationException("Footer overlap or clipping.");
                bool overflow=page==0?appearancePage.HorizontalScroll.Visible:page==1?galleryPage.HasHorizontalOverflow:settingsViewport.HorizontalScroll.Visible;
                if(HorizontalScroll.Visible||overflow)throw new InvalidOperationException("Unexpected horizontal scrolling at "+size+", page "+page);
            }
        }
    }
    protected override void OnResize(EventArgs e){base.OnResize(e);LayoutPages();}
    protected override void OnShown(EventArgs e){base.OnShown(e);Present();if(enableUpdateCheck)appPage.CheckOnLaunch();}
    protected override void WndProc(ref Message m){
        if(Program.ActivateMessage!=0 && m.Msg==(int)Program.ActivateMessage){Present();return;}
        bool dpi=m.Msg==0x02E0;base.WndProc(ref m);
        if(dpi&&IsHandleCreated&&!closing)BeginInvoke((MethodInvoker)delegate{LayoutPages();});
    }
    public void Present(){
        Show();if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
        if(!presented){
            presented=true;var area=Screen.FromControl(this).WorkingArea;float s=UiLayout.Scale(this);
            var desired=SizeFromClientSize(new Size(UiLayout.Px(s,840),UiLayout.Px(s,590)));
            Size=new Size(Math.Min(desired.Width,area.Width),Math.Min(desired.Height,area.Height));
            var minimum=SizeFromClientSize(new Size(UiLayout.Px(s,440),UiLayout.Px(s,330)));
            MinimumSize=new Size(Math.Min(minimum.Width,area.Width),Math.Min(minimum.Height,area.Height));
            Location=new Point(area.Left+Math.Max(0,(area.Width-Width)/2),area.Top+Math.Max(0,(area.Height-Height)/2));
        }
        LayoutPages();Activate();Native.SetForegroundWindow(Handle);
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!closing){closing=true;refresh.Stop();refresh.Dispose();light.Cursor=dark.Cursor=Cursors.Default;light.Image=dark.Image=null;if(panelCursor!=null){panelCursor.Dispose();panelCursor=null;}if(sample!=null){sample.Dispose();sample=null;}}
        base.Dispose(disposing);
    }
}
