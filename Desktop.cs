using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using Forms=System.Windows.Forms;

internal sealed partial class KeyView
{
    Forms.NotifyIcon tray;
    Forms.ContextMenuStrip menu;
    System.Drawing.Icon trayIcon;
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
        if(WindowState==WindowState.Minimized)WindowState=WindowState.Normal;
        if(!IsVisible) Show();
        var area=SystemParameters.WorkArea;
        Left=area.Right-Width-24;Top=area.Bottom-Height-24;
        placed=false;
        Remember();
    }
    void CreateTray()
    {
        menu=new Forms.ContextMenuStrip();
        menu.Items.Add("喵爪键显  ·  打开设置",null,delegate {OpenOptions();});
        var pause=menu.Items.Add("暂停显示",null,delegate {TogglePause();});
        var pin=menu.Items.Add("锁定并穿透",null,delegate {SetLocked(!locked);});
        var monitor=menu.Items.Add("移至下一屏",null,delegate {NextMonitor();});
        menu.Items.Add("移回主屏幕",null,delegate {StorePosition();BringBack();});
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出",null,delegate {Close();});
        menu.Opening+=delegate{
            monitor.Visible=Forms.Screen.AllScreens.Length>1;
            pause.Text=panel.Paused?"继续显示":"暂停并清屏";
            pin.Enabled=lockAvailable;
            pin.Text=locked?"解除锁定":"锁定并穿透";
        };
        trayIcon=System.Drawing.Icon.ExtractAssociatedIcon(typeof(KeyView).Assembly.Location);
        tray=new Forms.NotifyIcon{Icon=trayIcon,Text="喵爪键显 3.3 · 双击打开设置",ContextMenuStrip=menu,Visible=true};
        tray.DoubleClick+=delegate {OpenOptions();};
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged+=OnScreensChanged;
    }
    void OnScreensChanged(object sender,EventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(delegate {
            if(handle!=IntPtr.Zero && WindowState==WindowState.Normal)LayoutPet(false);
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
