using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

sealed class AppSettingsPage : Panel
{
    static readonly Color Ink=Color.FromArgb(30,39,54),Muted=Color.FromArgb(97,109,127),Blue=Color.FromArgb(39,100,214),Background=Color.FromArgb(240,243,248);
    readonly CheckBox startup=new CheckBox(),autoCheck=new CheckBox();
    readonly Button check=new Button(),install=new Button(),open=new Button();
    readonly Label loginStatus=new Label(),updateStatus=new Label();
    readonly ProgressBar progress=new ProgressBar();
    UpdatePreferences saved=new UpdatePreferences();
    UpdateManifest available;
    bool syncing,checking,downloading,launchChecked;
    Panel general,updates;
    CardLayout generalLayout,updatesLayout;
    Button licenses;
    Label versionLabel,repoLabel;
    static Label LabelAt(string text,int x,int y,int w,int h,Color color,float size=10,bool bold=false){
        return new Label{Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=color,Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular),TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
    }
    static void ButtonAt(Button b,string text,int x,int y,int w,bool primary){
        b.Text=text;b.SetBounds(x,y,w,36);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=primary?0:1;b.FlatAppearance.BorderColor=Color.FromArgb(221,227,235);b.BackColor=primary?Blue:Color.White;b.ForeColor=primary?Color.White:Ink;b.UseVisualStyleBackColor=false;
    }
    public AppSettingsPage(){
        Size=new Size(792,490);BackColor=Background;ForeColor=Ink;
        general=new Panel{BackColor=Color.White,Bounds=new Rectangle(0,0,792,132)};
        general.Controls.Add(LabelAt("常规",18,8,500,32,Ink,13,true));
        startup.Text="登录 Windows 时自动应用";startup.SetBounds(18,45,730,28);general.Controls.Add(startup);
        general.Controls.Add(LabelAt("登录后应用已保存的光标并退出。",36,75,730,23,Muted,9));
        loginStatus.SetBounds(36,100,730,23);loginStatus.ForeColor=Muted;loginStatus.AutoEllipsis=true;general.Controls.Add(loginStatus);
        updates=new Panel{BackColor=Color.White,Bounds=new Rectangle(0,144,792,346)};
        updates.Controls.Add(LabelAt("应用更新",18,8,480,32,Ink,13,true));
        versionLabel=LabelAt("v"+UpdateService.CurrentVersion,495,8,278,32,Muted,10);versionLabel.TextAlign=ContentAlignment.MiddleRight;updates.Controls.Add(versionLabel);
        repoLabel=LabelAt("GitHub · "+UpdateService.Repository,18,49,752,28,Ink);updates.Controls.Add(repoLabel);
        autoCheck.Text="打开软件时自动检查更新";autoCheck.SetBounds(18,87,740,28);updates.Controls.Add(autoCheck);
        ButtonAt(check,"检查更新",18,163,146,false);ButtonAt(install,"下载并安装",174,163,146,true);ButtonAt(open,"打开发布页",330,163,146,false);
        updates.Controls.Add(check);updates.Controls.Add(install);updates.Controls.Add(open);install.Enabled=false;
        licenses=new Button();ButtonAt(licenses,"第三方资源许可",486,163,180,false);updates.Controls.Add(licenses);
        licenses.Click+=delegate{using(var f=new Form{Text="第三方资源许可",Size=new Size(720,520),StartPosition=FormStartPosition.CenterParent}){var t=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false,Dock=DockStyle.Fill,Text=CursorAssets.Notices().Replace("\r\n","\n").Replace("\n","\r\n")};f.Controls.Add(t);f.ShowDialog(FindForm());}};
        progress.SetBounds(18,215,752,15);progress.Visible=false;updates.Controls.Add(progress);
        updateStatus.SetBounds(18,241,752,77);updateStatus.ForeColor=Muted;updates.Controls.Add(updateStatus);
        Controls.Add(general);Controls.Add(updates);
        generalLayout=new CardLayout(general,792);updatesLayout=new CardLayout(updates,792);
        SyncStartup();
        try{saved=UpdatePreferences.Load();autoCheck.Checked=saved.CheckAtLaunch;updateStatus.Text="";}
        catch(Exception ex){updateStatus.ForeColor=Color.Firebrick;updateStatus.Text="更新设置读取失败："+ex.Message;}
        startup.CheckedChanged+=delegate{ChangeStartup();};
        autoCheck.CheckedChanged+=delegate{SaveUpdates();};check.Click+=delegate{StartCheck(false);};
        install.Click+=delegate{ConfirmInstall();};open.Click+=delegate{OpenRelease();};
    }
    public int RequiredHeight(float s,int width){return UiLayout.Px(s,width<UiLayout.Px(s,660)?428:380);}
    public void Arrange(float s,int width){
        bool compact=width<UiLayout.Px(s,660);int total=RequiredHeight(s,width),gh=UiLayout.Px(s,124),gap=UiLayout.Px(s,12),uh=total-gh-gap;
        UiLayout.Set(this,0,0,width,total);UiLayout.Set(general,0,0,width,gh);UiLayout.Set(updates,0,gh+gap,width,uh);
        generalLayout.Apply(s,width);updatesLayout.Apply(s,width);
        int inset=UiLayout.Px(s,18),buttonGap=UiLayout.Px(s,8),buttonH=UiLayout.Px(s,36),y=UiLayout.Px(s,120);
        int count=compact?2:4,bw=(width-2*inset-(count-1)*buttonGap)/count;
        Button[] buttons={check,install,open,licenses};
        for(int i=0;i<buttons.Length;i++)UiLayout.Set(buttons[i],inset+(i%count)*(bw+buttonGap),y+(i/count)*(buttonH+buttonGap),bw,buttonH);
        int progressY=y+((buttons.Length+count-1)/count)*(buttonH+buttonGap)+UiLayout.Px(s,4);
        UiLayout.Set(progress,inset,progressY,width-2*inset,UiLayout.Px(s,15));
        UiLayout.Set(updateStatus,inset,progressY+UiLayout.Px(s,22),width-2*inset,Math.Max(1,uh-progressY-UiLayout.Px(s,30)));
    }
    public void SyncStartup(){
        syncing=true;
        try{startup.Checked=LoginApplication.Enabled;loginStatus.ForeColor=Muted;loginStatus.Text="";}
        catch(Exception ex){loginStatus.ForeColor=Color.Firebrick;loginStatus.Text="无法读取自启动设置："+ex.Message;}
        finally{syncing=false;}
    }
    void ChangeStartup(){
        if(syncing)return;
        try{if(startup.Checked)Preferences.Load(true);LoginApplication.SetEnabled(startup.Checked);SyncStartup();}
        catch(Exception ex){SyncStartup();loginStatus.ForeColor=Color.Firebrick;loginStatus.Text="设置失败："+ex.Message;}
    }
    void SaveUpdates(){
        if(syncing)return;
        try{var p=new UpdatePreferences{CheckAtLaunch=autoCheck.Checked};p.Save();saved=p;}
        catch(Exception ex){syncing=true;autoCheck.Checked=saved.CheckAtLaunch;syncing=false;updateStatus.ForeColor=Color.Firebrick;updateStatus.Text="保存失败："+ex.Message;}
    }
    public void CheckOnLaunch(){if(launchChecked)return;launchChecked=true;if(saved.CheckAtLaunch)StartCheck(true);}
    void OpenRelease(){
        try{Process.Start(new ProcessStartInfo(UpdateService.ReleasePage){UseShellExecute=true});}
        catch(Exception ex){updateStatus.ForeColor=Color.Firebrick;updateStatus.Text="无法打开发布页："+ex.Message;}
    }
    void StartCheck(bool automatic){
        if(checking||downloading)return;
        var owner=FindForm();if(owner==null||!owner.IsHandleCreated)return;
        checking=true;available=null;check.Enabled=install.Enabled=false;progress.Visible=false;
        updateStatus.ForeColor=Muted;updateStatus.Text="正在检查 GitHub 更新…";
        ThreadPool.QueueUserWorkItem(delegate(object state){
            UpdateManifest latest=null;string error=null;
            try{latest=UpdateService.Check();}catch(Exception ex){error=ex.Message;}
            Post(owner,delegate{
                checking=false;check.Enabled=true;
                if(error!=null){updateStatus.ForeColor=Color.Firebrick;updateStatus.Text="检查失败："+error+"\n请确认网络可用，且 Release 已上传 latest.json。";return;}
                bool newer=UpdateService.ParseVersion(latest.Version).CompareTo(UpdateService.ParseVersion(UpdateService.CurrentVersion))>0;
                if(!newer){updateStatus.Text="当前版本已是最新（远端："+latest.Version+"）。";return;}
                available=latest;install.Enabled=latest.CanInstall;
                updateStatus.Text=latest.CanInstall?"发现新版本 v"+latest.Version+"，可直接下载并安装。":"发现新版本 v"+latest.Version+"，缺少校验信息，请前往发布页。";
                if(automatic&&latest.CanInstall)ConfirmInstall();
            });
        });
    }
    void Post(Form owner,MethodInvoker action){
        try{if(!owner.IsDisposed&&owner.IsHandleCreated)owner.BeginInvoke((MethodInvoker)delegate{if(!IsDisposed)action();});}catch(InvalidOperationException){}
    }
    void ConfirmInstall(){
        if(checking||downloading||available==null||!available.CanInstall)return;
        var owner=FindForm();if(owner==null)return;
        var manifest=available;
        if(MessageBox.Show(owner,"下载并安装 v"+manifest.Version+"？\n程序将在安装时关闭并重新启动。尚未应用的外观修改不会保存。",Program.WindowTitle,MessageBoxButtons.YesNo,MessageBoxIcon.Information)!=DialogResult.Yes)return;
        downloading=true;check.Enabled=install.Enabled=false;progress.Value=0;progress.Visible=true;
        updateStatus.ForeColor=Muted;updateStatus.Text="正在下载更新…";
        FormClosingEventHandler guard=delegate(object sender,FormClosingEventArgs e){if(downloading){e.Cancel=true;}};
        owner.FormClosing+=guard;
        ThreadPool.QueueUserWorkItem(delegate(object state){
            string directory=null,error=null;int last=-1;
            try{directory=UpdateInstaller.Prepare(manifest,delegate(long count){int percent=(int)(count*100/manifest.Size);if(percent!=last){last=percent;Post(owner,delegate{progress.Value=Math.Min(100,percent);});}});}
            catch(Exception ex){error=ex.Message;}
            Post(owner,delegate{
                downloading=false;owner.FormClosing-=guard;
                if(error==null){
                    try{updateStatus.Text="校验通过，正在安装…";UpdateInstaller.Start(directory,manifest);owner.Close();return;}
                    catch(Exception ex){error=ex.Message;UpdateInstaller.DeleteStage(directory);}
                }
                check.Enabled=install.Enabled=true;progress.Visible=false;updateStatus.ForeColor=Color.Firebrick;updateStatus.Text="更新失败："+error+"\n原程序未被替换。";
            });
        });
    }
}
