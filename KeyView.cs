using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

[assembly: System.Reflection.AssemblyTitle("喵爪键显")]
[assembly: System.Reflection.AssemblyProduct("MeowKeys")]
[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("4.0.0.0")]

// Transient animation state only. No files, network or background log.
internal sealed class LiveKeys
{
    internal const int Up = 256, Down = 257, Left = 258, Right = 259;
    internal readonly List<int> Order = new List<int>();
    internal readonly string[] Label = new string[260];
    internal readonly bool[] Visible = new bool[260];
    readonly bool[] held = new bool[260];
    internal bool Held(int code){return held[code];}
    internal Action<int,int> Strike;
    internal bool Game;
    readonly List<int> downOrder=new List<int>();
    internal readonly List<int> Chord=new List<int>();
    internal bool StillHeld { get { return pending && !lingering; } }
    // Ignore the tail of a previous letter when the next key goes down.
    readonly bool[] superseded = new bool[26];
    internal static bool Letter(int code) { return code>=65 && code<=90; }
    int releaseAt, wheelAt, wheel;
    bool lingering, pending, scrollTick;
    internal Action<int> Float;
    internal Action<int> Tap;
    internal Action<int,int> OnPress;

    void Add(int code, string name) { Order.Add(code); Label[code] = name; }
    internal LiveKeys()
    {
        Add(17, "Ctrl"); Add(18, "Alt"); Add(16, "Shift"); Add(91, "Win");
        Add(27, "Esc"); Add(9, "Tab"); Add(20, "Caps Lock"); Add(32, "空格");
        Add(13, "Enter"); Add(8, "退格"); Add(45, "Ins"); Add(46, "Del");
        Add(36, "Home"); Add(35, "End"); Add(33, "PgUp"); Add(34, "PgDn");
        Add(37, "←"); Add(38, "↑"); Add(39, "→"); Add(40, "↓");
        for (int k = 48; k <= 90; k++) if (k <= 57 || k >= 65) Add(k, ((char)k).ToString());
        for (int i = 0; i < 24; i++) Add(112+i, "F" + (i+1));
        Add(192, "`"); Add(189, "-"); Add(187, "="); Add(219, "["); Add(221, "]");
        Add(220, "\\"); Add(186, ";"); Add(222, "'"); Add(188, ","); Add(190, "."); Add(191, "/");
        Add(226, "OEM 102"); Add(144, "Num Lock"); Add(145, "Scroll Lock");
        Add(44, "PrtSc"); Add(19, "Pause"); Add(93, "菜单");
        for (int i = 0; i < 10; i++) Add(96+i, "Num " + i);
        Add(106, "Num ×"); Add(107, "Num +"); Add(109, "Num −"); Add(110, "Num ."); Add(111, "Num /");
        Add(173, "静音"); Add(174, "音量 −"); Add(175, "音量 +"); Add(176, "下一首");
        Add(177, "上一首"); Add(178, "停止"); Add(179, "播放 / 暂停");
        Add(166, "后退"); Add(167, "前进");
        Add(1, "鼠标左键"); Add(2, "鼠标右键"); Add(4, "鼠标中键");
        Add(5, "侧键 1"); Add(6, "侧键 2");
        Add(Up, "滚轮 ↑"); Add(Down, "滚轮 ↓"); Add(Left, "滚轮 ←"); Add(Right, "滚轮 →");
    }
    internal static bool Mouse(int code) { return code <= 6 || code >= Up; }
    internal void Scroll(int direction, int now)
    {
        scrollTick = direction != wheel || unchecked(now - wheelAt) > 105;
        wheel = direction;
        wheelAt = now;
    }
    internal void Clear()
    {
        Array.Clear(held, 0, held.Length);
        Array.Clear(Visible, 0, Visible.Length);
        Array.Clear(superseded,0,superseded.Length);
        downOrder.Clear(); Chord.Clear();
        wheel = 0;
        lingering = pending = scrollTick = false;
    }
    bool HasMainKey()
    {
        foreach (int k in Order)
            if (Visible[k] && k != 17 && k != 18 && k != 16 && k != 91) return true;
        return false;
    }
    internal bool Sample(int now, Func<int, bool> pressed)
    {
        bool added = scrollTick, released = false, wheelEnded = false;
        int newest=0;
        bool newWheel = scrollTick || (wheel != 0 && !held[wheel]);
        scrollTick = false;
        if (wheel != 0 && unchecked(now - wheelAt) >= 350) wheel = 0;
        foreach (int code in Order)
        {
            bool down = code >= Up ? wheel == code : pressed(code) || (code == 91 && pressed(92));
            if (held[code] == down) continue;
            held[code] = down;
            if(Game && Letter(code)){if(down)downOrder.Add(code);else downOrder.Remove(code);}
            if (down) { added = true; if(Letter(code)) newest=code; if (OnPress!=null) OnPress(code,now); if(Strike!=null) Strike(code,now); }
            else if (Letter(code) && superseded[code-65]) { superseded[code-65]=false; }
            else if (code < Up) released = true;
            else wheelEnded = true;
        }
        if (added)
        {
            // Merge modifiers with the next key. A held key never repeats by itself.
            if (pending && (lingering || released || HasMainKey()) && Float != null) Float(now);
            if(!Game && (newest!=0 || (!held[17] && !held[18] && !held[91] && !held[16])))
                for(int k=65;k<=90;k++) superseded[k-65]=held[k] && k!=newest;
            if (wheel != 0 && !newWheel) { held[wheel] = false; wheel = 0; }
            lingering = false;
            pending = true;
        }
        else
        {
            if (released && !lingering) { lingering = true; releaseAt = now; }
            if (!wheelEnded && (!lingering || unchecked(now - releaseAt) < 350)) return false;
            if (pending && Float != null) Float(now);
            lingering = pending = false;
        }
        bool changed = false;
        if(Game){Chord.Clear();Chord.AddRange(downOrder);}
        foreach (int code in Order)
        {
            bool visible=held[code] && !(Letter(code) && superseded[code-65]);
            if (Visible[code] != visible) { Visible[code] = visible; changed = true; }
        }
        if (added && Tap != null) Tap(now);
        return changed;
    }
}
internal static class Native
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    internal static bool Pressed(int code) { return GetAsyncKeyState(code) < 0; }
    [DllImport("user32.dll")] internal static extern bool RegisterHotKey(IntPtr hwnd, int id, uint mods, uint vk);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [StructLayout(LayoutKind.Sequential)]
    struct Device { public ushort Page, Usage; public uint Flags; public IntPtr Target; }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(ref Device device, uint count, uint size);
    [DllImport("user32.dll")] static extern uint GetRawInputData(IntPtr handle, uint kind, IntPtr buffer, ref uint size, uint header);
    // 使用已有的原始输入消息处理字母、滚轮和桌面中键，不安装全局钩子。
    internal static bool EnableLetters(IntPtr handle)
    {
        var keys = new Device { Page=1, Usage=6, Flags=handle==IntPtr.Zero?1u:0x100u, Target=handle };
        return RegisterRawInputDevices(ref keys,1,(uint)Marshal.SizeOf(typeof(Device)));
    }
    internal static bool EnableWheel(IntPtr handle)
    {
        var mouse = new Device { Page = 1, Usage = 2, Flags = handle == IntPtr.Zero ? 1u : 0x100u, Target = handle };
        return RegisterRawInputDevices(ref mouse, 1, (uint)Marshal.SizeOf(typeof(Device)));
    }
    internal static int Direction(int flags, short delta)
    {
        if (delta == 0) return 0;
        if ((flags & 0x400) != 0) return delta > 0 ? LiveKeys.Up : LiveKeys.Down;
        if ((flags & 0x800) != 0) return delta > 0 ? LiveKeys.Right : LiveKeys.Left;
        return 0;
    }
    internal static int ReadDisplayEvent(IntPtr input, IntPtr buffer)
    {
        int header = 8 + 2 * IntPtr.Size;
        uint size = 64;
        uint read = GetRawInputData(input, 0x10000003, buffer, ref size, (uint)header);
        if (read == UInt32.MaxValue || read < header + 8) return 0;
        int kind=Marshal.ReadInt32(buffer);
        if(kind==1)
        {
            int letter=Marshal.ReadInt16(buffer,header+6);
            if(letter==13 && (Marshal.ReadInt16(buffer,header+2)&1)==0)
                return (Marshal.ReadInt16(buffer,header+2)&2)!=0?108:13;
            if(!LiveKeys.Letter(letter))return 0;
            return (Marshal.ReadInt16(buffer,header+2)&1)==0?letter:-letter;
        }
        if(kind!=0)return 0;
        int flags=Marshal.ReadInt16(buffer,header+4);
        if((flags & 0x0010)!=0)return 4; // RI_MOUSE_MIDDLE_BUTTON_DOWN
        return Direction(flags, Marshal.ReadInt16(buffer, header + 6));
    }
}

internal sealed partial class KeyView : Window
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int index, int value);
    Window floating;
    internal static double TrailTop(Rect area,double top,double height,double trailHeight,double inset,out bool below)
    {
        double above=top+inset-area.Top,under=area.Bottom-top-height;
        below=above<trailHeight && under>above;
        return Fit(below?top+height:top+inset-trailHeight,area.Top,area.Bottom-trailHeight);
    }
    internal static double TrailHeight(Rect area,double top,double height,bool mini,double zoom,double inset)
    {
        double room=Math.Max(top+inset-area.Top,area.Bottom-top-height);
        return Fit(Math.Floor(room/zoom),mini?100:54,mini?318:270);
    }
    void AlignTrail()
    {
        if (floating == null) return;
        var area=ScreenArea(Left+Width/2,Top+Height/2);
        double center=Left+(panel.Board?panel.BoardCenter:panel.Game?145:panel.Mini?74:230)*Zoom;
        floating.Left=Fit(center-floating.Width/2,area.Left,area.Right-floating.Width);
        panel.Trail.AnchorX=(center-floating.Left)/Zoom;
        double inset=panel.Mini || panel.Game || panel.Board?0:20*Zoom;
        // 上下都不足时缩短飘动距离，保持气泡文字原来的字号。
        double h=TrailHeight(area,Top,Height,panel.Trail.Mini,Zoom,inset);
        if(panel.Trail.Height!=h){
            panel.Trail.Height=h;
            floating.Height=h*Zoom;
        }
        floating.Top=TrailTop(area,Top,Height,floating.Height,inset,out panel.Trail.Below);
        panel.Trail.InvalidateVisual();
    }
    void CreateTrail()
    {
        floating = new Window {
            Owner=this, WindowStyle=WindowStyle.None, ResizeMode=ResizeMode.NoResize,
            AllowsTransparency=true, Background=Brushes.Transparent, ShowInTaskbar=false,
            Topmost=true, ShowActivated=false, WindowStartupLocation=WindowStartupLocation.Manual,
            Focusable=false, IsHitTestVisible=false, Width=panel.Trail.Width*Zoom, Height=panel.Trail.Height*Zoom,
            Opacity=Opacity, Content=panel.Trail
        };
        floating.SourceInitialized += ClickThrough;
        AlignTrail();
        floating.Show();
    }
    static void ClickThrough(object sender,EventArgs e)
    {
        IntPtr h=new WindowInteropHelper((Window)sender).Handle;
        // WS_EX_TRANSPARENT, WS_EX_NOACTIVATE, WS_EX_TOOLWINDOW.
        SetWindowLong(h,-20,GetWindowLong(h,-20) | 0x080000a0);
    }
    readonly PanelView panel = new PanelView();
    readonly DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Input);
    readonly Func<int,bool> pressed = Native.Pressed;
    HwndSource source;
    IntPtr handle, buffer;
    bool running, waitForRelease;
    bool ordered;
    ImeBubbles ime;
    string lastImeStatus="尚未收到输入法通知";
    readonly bool[] letterDown=new bool[26];
    const int Toggle = 81, LockKey = 82;

    [STAThread]
    static void Main()
    {
        // 登录启动与手动双击相遇时，同一 Windows 会话只显示一只桌宠。
        bool first;
        using(var instance=new System.Threading.Mutex(false,@"Local\MeowKeys.6F8C75C3-6DAD-4CEC-8EAD-C2784609CD87",out first)){
            if(!first)return;
            var app = new Application();
            app.Run(new KeyView());
        }
    }
    internal KeyView()
    {
        Title = "喵爪键显";
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowActivated = false;
        Width = 372; Height = 122;
        Rect area = SystemParameters.WorkArea;
        Left = area.Right - Width - 32; Top = area.Bottom - Height - 32;
        Content = panel;
        shortcutReader=ShortcutKey;
        ActivateLife();
        MouseMove+=OnCarry;
        MouseLeftButtonUp+=delegate { ReleasePet(false); };
        LostMouseCapture+=delegate { ReleasePet(true); };
        MouseDown+=delegate(object sender,MouseButtonEventArgs e)
        {
            if(e.ChangedButton!=MouseButton.Middle || locked || !CanOpenToyBox)return;
            e.Handled=true;
            OpenToyBox();
        };
        MouseRightButtonDown+=delegate(object sender,MouseButtonEventArgs e)
        {
            if(!locked) { e.Handled=true; ReleasePet(true); OpenOptions(); }
        };
        screenWatch.Tick+=delegate { CheckFullScreen(); StepWorkday(); };
        Loaded += delegate {
            if(floating==null)CreateTrail();
            screenWatch.Start();
            CheckFullScreen();
            StepWorkday();
        };
        LocationChanged += delegate { CancelIcon(); StopPlay(); AlignTrail(); };
        TextOptions.SetTextFormattingMode(panel,TextFormattingMode.Display);
        clock.Interval = TimeSpan.FromMilliseconds(10);
        clock.Tick += delegate { RefreshKeys(); };
        SourceInitialized += delegate
        {
            handle = new WindowInteropHelper(this).Handle;
            source = HwndSource.FromHwnd(handle);
            source.AddHook(Message);
            buffer = Marshal.AllocHGlobal(64);
            BindShortcuts();
            CreateTray();
            LayoutPet(true);
            UpdateState();
        };
        IsVisibleChanged += delegate { UpdateState(); };
        StateChanged += delegate { UpdateState(); };
        Closing += delegate
        {
            screenWatch.Stop();
            SaveReport();
            workday.Save();
            if (handle == IntPtr.Zero) return;
            if (panel.Hotkey) Native.UnregisterHotKey(handle,Toggle);
            if (lockAvailable) Native.UnregisterHotKey(handle,LockKey);
            RemoveTray();
            panel.Stats.Save(Activity.DataFile);
            panel.Buddy.Save(Care.FileName);
            Remember();
            source.RemoveHook(Message);
            handle = IntPtr.Zero;
            UpdateState();
            Marshal.FreeHGlobal(buffer);
        };
        MouseMove += delegate(object sender, MouseEventArgs e) { HoverAt(Hit(e.GetPosition(panel))); };
        MouseLeave += delegate { HoverAt(0); };
        MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
        {
            if(locked) return;
            int hit = Hit(e.GetPosition(panel));
            if (hit == 2) Close();
            else if (hit == 1) TogglePause();
            else if (e.LeftButton == MouseButtonState.Pressed)
            {
                Carry(e);
            }
        };
    }
    int Hit(Point p)
    {
        if(locked)return 0;
        if(panel.ToyBoxPaw(p))return 3;
        if(panel.Board || panel.Mini || panel.Game) return 0;
        if (p.Y < 30 || p.Y > 63 || p.X < 254 || p.X > 355) return 0;
        return p.X < 322 ? 1 : 2;
    }
    void HoverAt(int which)
    {
        if (panel.Hover == which) return;
        panel.Hover = which;
        if(panel.Board && panel.Skin==PanelView.BorderCollie)
            panel.ToolTip=which==3?"左键打开玩具箱，按住可拖动":ToyBoxHint;
        Cursor = which == 0 ? Cursors.Arrow : Cursors.Hand;
        panel.InvalidateVisual();
    }
    void TogglePause()
    {
        panel.Paused = !panel.Paused;
        waitForRelease = true;
        UpdateState();
        RefreshForm();
    }
    void UpdateState(bool restart=false)
    {
        bool enable = handle != IntPtr.Zero && IsVisible && WindowState != WindowState.Minimized && !panel.Paused && options==null && appMode!=AppMode.Hide;
        if(running && restart){
            running=false;
            StopInput();
        }
        if (enable != running)
        {
            running = enable;
            CancelIcon();
            StopPlay();
            FadePet(false,1);
            panel.Clear();
            Array.Clear(letterDown,0,26);
            if (running)
            {
                ordered=appMode==AppMode.Normal && prefs.Keyboard && Native.EnableLetters(handle);
                panel.Wheel = appMode==AppMode.Normal && prefs.Mouse && Native.EnableWheel(handle);
                if(appMode==AppMode.Normal && prefs.ChineseBubbles && prefs.Keyboard && !prefs.Game)
                {
                    int version=inputVersion;
                    ime = new ImeBubbles(Dispatcher, delegate(bool composing,string text) {
                        if(running && !dragging && !waitForRelease && !SyncApplication() && version==inputVersion)
                            panel.Composition(composing,text,Environment.TickCount);
                    },delegate(string state){lastImeStatus=state;},prefs.WeChatBubbles);
                }
                clock.Start();
            }
            else StopInput();
        }
        panel.InvalidateVisual();
    }
    int inputVersion;
    void StopInput()
    {
        inputVersion++;
        clock.Stop();
        if(ime!=null){ ime.Stop(); ime=null; }
        panel.Stats.Stop();
        if(ordered)Native.EnableLetters(IntPtr.Zero);
        if(panel.Wheel)Native.EnableWheel(IntPtr.Zero);
        ordered=panel.Wheel=false;
    }
    bool dragging;
    void DisplayEvent(int ev)
    {
        if(!running || ev==0 || SyncApplication() || appMode!=AppMode.Normal)return;
        if(ev==4){
            // 其他应用仍使用自己的中键功能。桌宠窗口的点击由窗口消息处理。
            if(!locked && !waitForRelease && prefs.Mouse && CanOpenToyBox && PointerOnDesktop())OpenToyBox();
            return;
        }
        int code=Math.Abs(ev);
        if(ordered && prefs.Board && (code==13 || code==108)){
            if(code==108)panel.SideMask|=16;else panel.SideMask&=~16;
        }
        else if(ordered && LiveKeys.Letter(code))
        {
            if(ev>0 && (waitForRelease || dragging || !prefs.Keyboard)) return;
            if(letterDown[code-65]==(ev>0)) return;
            letterDown[code-65]=ev>0;
            if(!dragging && !waitForRelease) RefreshKeys();
        }
        else if(ev>=LiveKeys.Up && ev<=LiveKeys.Right && !waitForRelease && prefs.Mouse && !dragging)
        {
            panel.Signal(ev,Environment.TickCount);
            panel.Keys.Scroll(ev,Environment.TickCount);
            RefreshKeys();
        }
    }
    void RefreshKeys()
    {
        if (!running || SyncApplication()) return;
        if (waitForRelease && !panel.PetOnly)
        {
            // 等旧窗口的按键全部松开，防止切出隐藏模式后显示上一窗口仍按着的键。
            foreach(int key in panel.Keys.Order)if(key<LiveKeys.Up && pressed(key))return;
            if(pressed(92))return;
            waitForRelease = false;
        }
        int now = Environment.TickCount;
        // 按键照常采样，只在空闲时减少动画、指针和养成状态的重复计算。
        bool changed=!dragging && !panel.PetOnly && SampleKeys(now);
        if(changed || dragging)CancelIcon();
        if(!changed && !dragging && panel.CanSkipFrame(now))return;
        StepLife(now);
        panel.Animate(now,changed);
        if(heldToy && !panel.PlayingTogether)ReleasePet(true);
        StepPlay();
    }
    IntPtr Message(IntPtr window, int msg, IntPtr w, IntPtr l, ref bool handled)
    {
        // 直接接收主窗口的 WM_MBUTTONDOWN，不依赖 WPF 的鼠标命中和冒泡。
        if(msg==0x0207 && !locked && CanOpenToyBox){
            handled=true;
            OpenToyBox();
        }
        else if (msg == 0x0312 && w.ToInt32() == LockKey)
        {
            handled=true;
            SetLocked(!locked);
            panel.Clear();
            Array.Clear(letterDown,0,26);
            waitForRelease=true;
        }
        else if (msg == 0x0312 && w.ToInt32() == Toggle)
        {
            handled = true;
            TogglePause();
        }
        else if (msg == 0x00ff && running && appMode==AppMode.Normal)
        {
            DisplayEvent(Native.ReadDisplayEvent(l,buffer));
        }
        return IntPtr.Zero;
    }
}


