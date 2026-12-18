using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

// 以当前用户启动文件夹中的快捷方式为准，打开设置时只查询。
internal static class LoginShortcut
{
    internal static bool Update(string folder,string exe,bool? enable)
    {
        if(string.IsNullOrEmpty(folder))throw new IOException("无法定位启动文件夹");
        string file=Path.Combine(folder,"喵爪键显.lnk");
        bool exists=File.Exists(file);
        if(!exists && enable!=true)return false;
        if(!exists)Directory.CreateDirectory(folder);
        Type type=Type.GetTypeFromProgID("WScript.Shell");
        if(type==null)throw new IOException("快捷方式组件不可用");
        dynamic shell=Activator.CreateInstance(type);
        try {
            dynamic link=shell.CreateShortcut(file);
            try {
                if(exists){
                    string target=link.TargetPath;
                    if(!string.Equals(target,exe,StringComparison.OrdinalIgnoreCase) ||
                       !string.IsNullOrEmpty((string)link.Arguments))
                        throw new IOException("启动文件夹已有其他同名快捷方式");
                    if(enable==false)File.Delete(file);
                    return enable!=false;
                }
                link.TargetPath=exe;
                link.WorkingDirectory=Path.GetDirectoryName(exe);
                link.Description="登录 Windows 后启动喵爪键显";
                link.Save();
                if(!File.Exists(file))throw new IOException("启动快捷方式未保存");
                return true;
            }
            finally { Marshal.ReleaseComObject(link); }
        }
        finally { Marshal.ReleaseComObject(shell); }
    }
}

internal sealed partial class KeyView
{
    Forms.NotifyIcon tray;
    Forms.ContextMenuStrip menu;
    System.Drawing.Icon trayIcon;
    Forms.ToolStripMenuItem startupItem;
    void SyncStartup(bool? enable=null)
    {
        string warning=null;
        bool enabled=false;
        try {
            string folder=Environment.GetFolderPath(Environment.SpecialFolder.Startup,Environment.SpecialFolderOption.DoNotVerify);
            enabled=LoginShortcut.Update(folder,typeof(KeyView).Assembly.Location,enable);
        }
        catch(IOException ex){ warning=ex.Message; }
        catch(UnauthorizedAccessException){ warning="无权更改启动文件夹"; }
        catch(COMException){ warning="Windows 无法访问启动快捷方式"; }
        catch(System.Security.SecurityException){ warning="系统限制访问启动文件夹"; }
        if(warning!=null && enable.HasValue){
            SyncStartup();
            MessageBox.Show("开机自启未更改。"+warning,"喵爪键显",MessageBoxButton.OK,MessageBoxImage.Warning);
            return;
        }
        string hint=warning??"当前用户登录 Windows 后自动运行，取消勾选即可关闭";
        if(startupItem!=null){
            startupItem.Checked=enabled;
            startupItem.Enabled=warning==null;
            startupItem.ToolTipText=hint;
        }
        if(options!=null){
            var box=Field<CheckBox>("startup");
            box.IsChecked=enabled;
            box.IsEnabled=warning==null;
            box.ToolTip=hint;
        }
    }
    int MonitorIndex(Forms.Screen[] screens)
    {
        var dpi=VisualTreeHelper.GetDpi(this);
        int x=(int)((Left+Width*.5)*dpi.DpiScaleX),y=(int)((Top+Height*.5)*dpi.DpiScaleY);
        for(int i=0;i<screens.Length;i++)if(screens[i].Bounds.Contains(x,y))return i;
        return 0;
    }
    void StorePosition()
    {
        var screens=Forms.Screen.AllScreens;
        if(screens.Length<2)return;
        var screen=screens[MonitorIndex(screens)];
        var dpi=VisualTreeHelper.GetDpi(this);
        prefs.Positions["Screen."+screen.DeviceName]=new Point(Left-screen.WorkingArea.Left/dpi.DpiScaleX,Top-screen.WorkingArea.Top/dpi.DpiScaleY);
    }
    void NextMonitor()
    {
        var screens=Forms.Screen.AllScreens;
        if(screens.Length<2)return;
        StorePosition();
        var next=screens[(MonitorIndex(screens)+1)%screens.Length];
        var area=next.WorkingArea;
        var dpi=VisualTreeHelper.GetDpi(this);
        Point saved;
        if(!prefs.Positions.TryGetValue("Screen."+next.DeviceName,out saved))
            saved=new Point(area.Width/dpi.DpiScaleX-Width-24,area.Height/dpi.DpiScaleY-Height-24);
        Left=Fit(area.Left/dpi.DpiScaleX+saved.X,area.Left/dpi.DpiScaleX,area.Right/dpi.DpiScaleX-Width);
        Top=Fit(area.Top/dpi.DpiScaleY+saved.Y,area.Top/dpi.DpiScaleY,area.Bottom/dpi.DpiScaleY-Height);
        placed=false;Remember();
    }
    void BringBack()
    {
        if(hiddenForFullScreen)SetFullScreenHidden(false);
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        if(!IsVisible) Show();
        var area=SystemParameters.WorkArea;
        Left=area.Right-Width-24;Top=area.Bottom-Height-24;
        placed=false;
        Remember();
    }
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point position);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flags);
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,System.Text.StringBuilder name,int length);
    static bool PointerOnDesktop()
    {
        System.Drawing.Point point;
        if(!GetCursorPos(out point))return false;
        return IsDesktopWindow(WindowFromPoint(point));
    }
    static bool IsDesktopWindow(IntPtr target)
    {
        IntPtr root=GetAncestor(target,2); // GA_ROOT
        IntPtr shell=GetShellWindow();
        if(root==IntPtr.Zero || shell==IntPtr.Zero)return false;
        if(root==shell)return true;
        // 部分 Windows 版本把桌面图标放在 Explorer 的 WorkerW 窗口下。
        int pid,shellPid;
        if(GetWindowThreadProcessId(root,out pid)==0 || GetWindowThreadProcessId(shell,out shellPid)==0 || pid!=shellPid)return false;
        var name=new System.Text.StringBuilder(32);
        GetClassName(root,name,name.Capacity);
        return name.ToString()=="WorkerW";
    }
    void CreateTray()
    {
        menu=new Forms.ContextMenuStrip();
        menu.Items.Add("喵爪键显  ·  打开设置",null,delegate {OpenOptions();});
        var toys=menu.Items.Add("边牧玩具箱",null,delegate {OpenToyBox();});
        var focus=menu.Items.Add("专注计时",null,delegate {
            OpenOptions();
            ShowRules(false);
            SelectPage(6);
            RefreshClock();
        });
        var pause=menu.Items.Add("暂停显示",null,delegate {TogglePause();});
        var pin=menu.Items.Add("锁定并穿透",null,delegate {SetLocked(!locked);});
        var fullScreen=new Forms.ToolStripMenuItem("全屏时自动隐藏桌宠");
        fullScreen.Click+=delegate { SetHideFullScreen(!prefs.HideFullScreen); };
        menu.Items.Add(fullScreen);
        var monitor=menu.Items.Add("移至下一屏",null,delegate {NextMonitor();});
        menu.Items.Add("移回主屏幕",null,delegate {StorePosition();BringBack();});
        menu.Items.Add(new Forms.ToolStripSeparator());
        startupItem=new Forms.ToolStripMenuItem("开机自启");
        startupItem.Click+=delegate { SyncStartup(!startupItem.Checked); };
        menu.Items.Add(startupItem);
        menu.Items.Add("退出",null,delegate {Close();});
        menu.Opening+=delegate{
            SyncStartup();
            focus.Text="陪伴  ·  "+TimerLabel();
            toys.Visible=panel.Board && panel.Skin==PanelView.BorderCollie && !hiddenForFullScreen;
            monitor.Visible=Forms.Screen.AllScreens.Length>1;
            pause.Text=panel.Paused?"继续显示":"暂停并清屏";
            fullScreen.Checked=prefs.HideFullScreen;
            pin.Enabled=lockAvailable;
            pin.Text=locked?"解除锁定":"锁定并穿透";
        };
        trayIcon=System.Drawing.Icon.ExtractAssociatedIcon(typeof(KeyView).Assembly.Location);
        tray=new Forms.NotifyIcon{Icon=trayIcon,Text="喵爪键显 4.0 · 双击打开设置",ContextMenuStrip=menu,Visible=true};
        tray.DoubleClick+=delegate {OpenOptions();};
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=OnScreensChanged;
    }
    void OnScreensChanged(object sender,EventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(delegate {
            if(handle==IntPtr.Zero || WindowState!=WindowState.Normal)return;
            // 独占全屏可能临时降低分辨率，等回到桌面再校正位置。
            CheckFullScreen();
            if(hiddenForFullScreen)screenChanged=true;
            else LayoutPet(false);
        }));
    }
    void RemoveTray()
    {
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged-=OnScreensChanged;
        if(tray!=null){tray.Visible=false;tray.Dispose();}
        if(menu!=null)menu.Dispose();
        if(trayIcon!=null)trayIcon.Dispose();
    }
    void BindShortcuts()
    {
        if(panel.Hotkey)Native.UnregisterHotKey(handle,Toggle);
        if(lockAvailable)Native.UnregisterHotKey(handle,LockKey);
        panel.Hotkey=Native.RegisterHotKey(handle,Toggle,0x4003,(uint)(111+prefs.PauseKey));
        lockAvailable=Native.RegisterHotKey(handle,LockKey,0x4003,(uint)(111+prefs.LockFunction));
        if(!lockAvailable && locked)SetLocked(false);
    }
    static readonly string[] FontList={"微软雅黑","Consolas","Segoe UI"};
    static readonly string[] Swatches={"FFDBDE","FFDBDE","BEEFE3","DACBFF","FFE697"};
    void InitExtras()
    {
        Field<ComboBox>("color").ItemsSource=new[]{"自动配色","蜜桃粉","薄荷绿","香芋紫","布丁黄"};
        Field<ComboBox>("font").ItemsSource=FontList;
        for(int n=14;n<=22;n++)Field<ComboBox>("point").Items.Add(n+" px");
        for(int f=1;f<=11;f++){
            Field<ComboBox>("pauseKey").Items.Add("F"+f);
            Field<ComboBox>("lockKey").Items.Add("F"+f);
        }
        foreach(string id in new[]{"color","font","point","pauseKey","lockKey"})
        {
            Field<ComboBox>(id).SelectionChanged+=delegate{
                if(updating)return;
                int i=Field<ComboBox>(id).SelectedIndex;
                if(i<0)return;
                if(id=="color")prefs.Theme=i;
                if(id=="font")prefs.TypefaceId=i;
                if(id=="point")prefs.PointSize=i+14;
                if(id=="pauseKey" || id=="lockKey"){
                    int oldPause=prefs.PauseKey,oldLock=prefs.LockFunction;
                    if(id=="pauseKey")prefs.PauseKey=i+1;
                    else prefs.LockFunction=i+1;
                    if(prefs.PauseKey==prefs.LockFunction){
                        if(id=="pauseKey")prefs.LockFunction=oldPause;else prefs.PauseKey=oldLock;
                    }
                    BindShortcuts();
                }
                Change();
            };
        }
    }
    void RefreshExtras()
    {
        Field<ComboBox>("color").SelectedIndex=prefs.Theme;
        Field<ComboBox>("font").SelectedIndex=prefs.TypefaceId;
        Field<ComboBox>("point").SelectedIndex=prefs.PointSize-14;
        Field<ComboBox>("pauseKey").SelectedIndex=prefs.PauseKey-1;
        Field<ComboBox>("lockKey").SelectedIndex=prefs.LockFunction-1;
        Field<Border>("swatch").Background=PanelView.Ink(Swatches[prefs.Theme]);
        var demo=Field<TextBlock>("demo");
        demo.FontFamily=new FontFamily(prefs.TypefaceId==0?"Microsoft YaHei UI":FontList[prefs.TypefaceId]);
        demo.FontSize=prefs.PointSize;demo.FontWeight=FontWeights.Bold;
    }
}
