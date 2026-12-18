using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Threading;

// 比较前台窗口客户区和它所在显示器的完整边界，不读取窗口标题或进程列表。
internal static class FullScreenWindow
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct Bounds { internal int Left,Top,Right,Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    struct Origin { internal int X,Y; }
    [StructLayout(LayoutKind.Sequential)]
    struct Display { internal int Size; internal Bounds Screen,Work; internal int Flags; }

    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Bounds rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window,ref Origin point);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr window,int flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor,ref Display info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,StringBuilder name,int length);

    internal static bool Covers(Bounds screen,int x,int y,int width,int height)
    {
        // 允许缩放取整产生的 1 像素误差，也支持副屏负坐标。
        return screen.Right>screen.Left && screen.Bottom>screen.Top && width>0 && height>0 &&
            x<=screen.Left+1 && y<=screen.Top+1 && x+width>=screen.Right-1 && y+height>=screen.Bottom-1;
    }
    internal static bool? Active()
    {
        IntPtr window=GetForegroundWindow();
        // 切应用期间可能短暂无前台窗口，等下一轮确认，避免闪回。
        if(window==IntPtr.Zero)return null;
        return IsFullScreen(window);
    }
    internal static bool IsFullScreen(IntPtr window)
    {
        if(window==GetShellWindow() || !IsWindowVisible(window) || IsIconic(window))return false;
        Bounds client;
        var origin=new Origin();
        if(!GetClientRect(window,out client) || !ClientToScreen(window,ref origin))return false;
        var monitor=MonitorFromWindow(window,0);
        var display=new Display{Size=Marshal.SizeOf(typeof(Display))};
        if(monitor==IntPtr.Zero || !GetMonitorInfo(monitor,ref display) ||
            !Covers(display.Screen,origin.X,origin.Y,client.Right,client.Bottom))return false;
        // 显示桌面后，壁纸所在的 WorkerW 也可能覆盖整个屏幕。
        var name=new StringBuilder(128);
        GetClassName(window,name,name.Capacity);
        switch(name.ToString()){
            case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd":
                return false;
        }
        return true;
    }
}

internal sealed partial class KeyView
{
    // 隐藏时键鼠采样时钟会停止，全屏检测必须独立运行才能自动恢复。
    readonly DispatcherTimer screenWatch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(250)};
    bool hiddenForFullScreen,confirmReturn,screenChanged;

    void CheckFullScreen()
    {
        if(handle==IntPtr.Zero)return;
        SyncApplication();
        ApplyScreenSample(appMode==AppMode.Hide?true:prefs.HideFullScreen?FullScreenWindow.Active():false);
    }
    void ApplyScreenSample(bool? active)
    {
        if(!active.HasValue)return;
        // 进入全屏立即隐藏，退出时连续确认两次，过滤切换窗口的短暂间隙。
        if(hiddenForFullScreen && !active.Value && prefs.HideFullScreen && !confirmReturn){
            confirmReturn=true;
            return;
        }
        SetFullScreenHidden(active.Value);
    }
    void SetFullScreenHidden(bool hide)
    {
        confirmReturn=false;
        if(hide==hiddenForFullScreen)return;
        if(hide && (!IsVisible || WindowState==WindowState.Minimized))return;
        hiddenForFullScreen=hide;
        waitForRelease=true;
        if(hide){
            ReleasePet(true);
            StopPlay();
            if(options!=null)options.Hide();
            if(floating!=null)floating.Hide();
            // IsVisibleChanged 复用 UpdateState 清空气泡、停止采样和输入法监听。
            Hide();
        }else{
            if(screenChanged){
                screenChanged=false;
                LayoutPet(false);
            }
            Show();
            if(floating!=null)floating.Show();
            if(options!=null){
                options.ShowActivated=false;
                options.Show();
            }
        }
    }
    void SetHideFullScreen(bool enabled)
    {
        prefs.HideFullScreen=enabled;
        Remember();
        if(options!=null)Field<System.Windows.Controls.CheckBox>("hideFullScreen").IsChecked=enabled;
        CheckFullScreen();
    }
}
