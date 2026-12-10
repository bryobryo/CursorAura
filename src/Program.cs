using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

static class Program
{
    public const string WindowTitle="CursorAura";
    public static readonly uint ActivateMessage=Native.RegisterWindowMessage("CursorAura.Native.Activate.v2");
    static bool ActivateExisting(){for(int i=0;i<30;i++){IntPtr h=Native.FindWindow(null,WindowTitle);if(h!=IntPtr.Zero){uint pid;Native.GetWindowThreadProcessId(h,out pid);Native.AllowSetForegroundWindow(pid);return Native.PostMessage(h,ActivateMessage,IntPtr.Zero,IntPtr.Zero);}Thread.Sleep(100);}return false;}
    public static void RestoreDefault(){
        // Disable future application, then reload the user's current Windows theme.
        Exception startupError=null;
        try{LoginApplication.SetEnabled(false);}catch(Exception ex){startupError=ex;}
        Native.Check(Native.SystemParametersInfo(0x57,0,IntPtr.Zero,0));
        if(startupError!=null)throw new InvalidOperationException("光标已恢复，但未能关闭登录自动应用。",startupError);
    }
    [STAThread]static int Main(string[] args){
        string mode=args.Length>0?args[0]:"";
        try{
            if(mode=="--install-update"){UpdateInstaller.Install(args);return 0;}
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(mode=="--self-test-layout"){
                string report=Path.Combine(Path.GetTempPath(),"CursorAura-layout-test.txt");
                try{using(var form=new MainForm(false)){form.Show();Application.DoEvents();form.VerifyLayout();}File.WriteAllText(report,"PASS");return 0;}
                catch(Exception ex){File.WriteAllText(report,ex.ToString());return 1;}
            }
            if(mode=="--self-test-assets"){Verification.RunAssetTests();return 0;}
            if(mode=="--self-test-updates"){Verification.RunUpdateTests();return 0;}
            if(mode=="--self-test"){Verification.Run();return 0;}
            if(mode=="--restore"){RestoreDefault();return 0;}
            if(mode=="--apply-saved"){Themes.Apply(Preferences.Load(true));return 0;}
            if(mode=="--check-saved"){
                var p=Preferences.Load(true);
                for(int i=0;i<(p.AllRoles?Themes.Ids.Length:1);i++)using(var cursor=p.CreateCursor(i)){
                    string expected=cursor.Side+"x"+cursor.Side+"@"+cursor.HotX+","+cursor.HotY;
                    if(Native.CursorDescription(Native.LoadCursor(IntPtr.Zero,new IntPtr(Themes.Ids[i])))!=expected)return 2;
                }
                return 0;
            }
            if(mode=="--render-preview"){
                using(var form=new MainForm(false)){form.Show();Application.DoEvents();using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(System.Drawing.Point.Empty,form.Size));bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview.png"));}}return 0;
            }
            if(mode!="")throw new ArgumentException("未知启动参数："+mode);
            bool first;using(var mutex=new Mutex(true,"Local\\CursorAura.Native.v2."+Native.DesktopName(),out first)){
                if(!first)return ActivateExisting()?0:1;
                try{LoginApplication.RefreshPath();}catch{}
                UpdateInstaller.CleanupCompleted();
                using(var form=new MainForm())Application.Run(form);
            }return 0;
        }catch(Exception ex){
            if(mode=="--apply-saved"){
                try{Directory.CreateDirectory(Preferences.DirectoryPath);File.WriteAllText(Path.Combine(Preferences.DirectoryPath,"last-apply-error.txt"),DateTime.Now.ToString("s")+"\r\n"+ex);}catch{}
            }else if(mode==""||mode=="--restore"||mode=="--install-update")MessageBox.Show(ex.Message,WindowTitle,MessageBoxButtons.OK,MessageBoxIcon.Warning);
            else Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
