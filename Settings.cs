using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

internal sealed partial class Preferences
{
    internal bool Mini=true, Merge=true, JoinLetters=true, ChineseBubbles, WeChatBubbles;
    internal bool JoinChinese=true, WordEffects=true, FollowPointer=true, PlayWithPointer=true;
    internal int BubbleMotion;
    internal bool Board,Game,Roam,Keyboard=true,Mouse=true,Effects=true,Voice,KeysSound;
    internal int Skin=PanelView.BorderCollie,Hat,Layout,Light=1,Bright=72,Tempo=100;
    internal bool Eco=true,AutoFade,PlayToys=true,IconPlay=true,Sweater=true,HideFullScreen=true;
    // 四位依次对应足球、漏食球、小鸭、绳结。旧配置默认全选。
    internal const int AllToys=15;
    internal int IdleToys=AllToys;
    internal int Theme, TypefaceId, PointSize=18, PauseKey=8,LockFunction=9;
    internal int Scale=100, Deck=75, Alpha=100, Life=33;
    internal double X=double.NaN,Y=double.NaN;
    internal readonly System.Collections.Generic.Dictionary<string,Point> Positions=new System.Collections.Generic.Dictionary<string,Point>();
    static readonly CultureInfo Format=CultureInfo.InvariantCulture;
    internal static readonly string FileName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MeowKeys.ini");
    static int Limit(string input,int min,int max)
    {
        return Math.Max(min,Math.Min(max,int.Parse(input,Format)));
    }
    internal static Preferences Read(string file)
    {
        try
        {
            var p=new Preferences();
            if (!File.Exists(file)){p.Board=true;p.Mini=false;return p;}
            foreach(string row in File.ReadAllLines(file))
            {
                var pair=row.Split('=');
                if(pair.Length!=2) continue;
                string v=pair[1];
                if(p.ReadCompanion(pair[0],v))continue;
                if(pair[0].StartsWith("Screen.",StringComparison.Ordinal)){
                    string[] parts=v.Split(',');
                    double sx,sy;
                    if(parts.Length==2 && double.TryParse(parts[0],NumberStyles.Float,Format,out sx) &&
                        double.TryParse(parts[1],NumberStyles.Float,Format,out sy) && Math.Abs(sx)<100000 && Math.Abs(sy)<100000)
                        p.Positions[pair[0]]=new Point(sx,sy);
                    continue;
                }
                switch(pair[0])
                {
                    case "Roam": p.Roam=bool.Parse(v); break;
                    case "Game": p.Game=bool.Parse(v); break;
                    case "Board": p.Board=bool.Parse(v); break;
                    case "Keyboard": p.Keyboard=bool.Parse(v); break;
                    case "Mouse": p.Mouse=bool.Parse(v); break;
                    case "Effects": p.Effects=bool.Parse(v); break;
                    case "KeysSound": p.KeysSound=bool.Parse(v); break;
                    case "Voice": p.Voice=bool.Parse(v); break;
                    case "Skin": p.Skin=Limit(v,0,KeyView.Animals.Length-1); break;
                    case "Hat": p.Hat=Limit(v,0,4); break;
                    case "Layout": p.Layout=Limit(v,0,3); break;
                    case "Light": p.Light=Limit(v,0,4); break;
                    case "Bright": p.Bright=Limit(v,0,100); break;
                    case "Tempo": p.Tempo=Limit(v,50,200); break;
                    case "Eco": p.Eco=bool.Parse(v); break;
                    case "HideFullScreen": p.HideFullScreen=bool.Parse(v); break;
                    case "IconPlay": p.IconPlay=bool.Parse(v); break;
                    case "PlayToys": p.PlayToys=bool.Parse(v); break;
                    case "IdleToys":
                        int mask;
                        if(int.TryParse(v,out mask) && mask>0 && mask<=AllToys)p.IdleToys=mask;
                        break;
                    case "Sweater": p.Sweater=bool.Parse(v); break;
                    case "AutoFade": p.AutoFade=bool.Parse(v); break;
                    case "Theme": p.Theme=Limit(v,0,4); break;
                    case "TypefaceId": p.TypefaceId=Limit(v,0,2); break;
                    case "PointSize": p.PointSize=Limit(v,14,22); break;
                    case "PauseKey": p.PauseKey=Limit(v,1,11); break;
                    case "LockFunction": p.LockFunction=Limit(v,1,11); break;
                    case "Mini": p.Mini=bool.Parse(v); break;
                    case "Merge": p.Merge=bool.Parse(v); break;
                    case "JoinLetters": p.JoinLetters=bool.Parse(v); break;
                    case "ChineseBubbles": p.ChineseBubbles=bool.Parse(v); break;
                    case "WeChatBubbles": p.WeChatBubbles=bool.Parse(v); break;
                    case "JoinChinese": p.JoinChinese=bool.Parse(v); break;
                    case "WordEffects": p.WordEffects=bool.Parse(v); break;
                    case "FollowPointer": p.FollowPointer=bool.Parse(v); break;
                    case "PlayWithPointer": p.PlayWithPointer=bool.Parse(v); break;
                    case "BubbleMotion": p.BubbleMotion=Limit(v,0,4); break;
                    case "Scale": p.Scale=Limit(v,60,200); break;
                    case "Deck": p.Deck=Limit(v,60,100); break;
                    case "Alpha": p.Alpha=Limit(v,30,100); break;
                    case "Life": p.Life=Limit(v,15,60); break;
                    case "X": p.X=double.Parse(v,Format); break;
                    case "Y": p.Y=double.Parse(v,Format); break;
                }
            }
            if(p.Board){p.Mini=p.Roam=p.Game=false;}
            if(p.Game){p.Mini=false;p.Roam=false;}
            if(p.Roam)p.Mini=true;
            return p;
        }
        catch (Exception) { return new Preferences(); }
    }
    internal bool Save(string file)
    {
        try
        {
            var lines=new System.Collections.Generic.List<string> {
                "Layout="+Layout,"Light="+Light,"Bright="+Bright,"Tempo="+Tempo,"Eco="+Eco,"AutoFade="+AutoFade,
                "HideFullScreen="+HideFullScreen,"IdleToys="+IdleToys,
                "Mini="+Mini,"Merge="+Merge,"JoinLetters="+JoinLetters,"Scale="+Scale,"Deck="+Deck,"Alpha="+Alpha,"Life="+Life,
                "ChineseBubbles="+ChineseBubbles,"WeChatBubbles="+WeChatBubbles,
                "JoinChinese="+JoinChinese,"WordEffects="+WordEffects,"FollowPointer="+FollowPointer,"PlayWithPointer="+PlayWithPointer,"BubbleMotion="+BubbleMotion,
                "Board="+Board,"Game="+Game,"Roam="+Roam,"Keyboard="+Keyboard,"Mouse="+Mouse,"Effects="+Effects,
                "Voice="+Voice,"KeysSound="+KeysSound,"Skin="+Skin,"Hat="+Hat,"IconPlay="+IconPlay,"PlayToys="+PlayToys,"Sweater="+Sweater,
                "Theme="+Theme,"TypefaceId="+TypefaceId,"PointSize="+PointSize,
                "PauseKey="+PauseKey,"LockFunction="+LockFunction,
                "X="+X.ToString("R",Format),"Y="+Y.ToString("R",Format)
            };
            SaveCompanion(lines);
            foreach(var item in Positions)
                lines.Add(item.Key+"="+item.Value.X.ToString("R",Format)+","+item.Value.Y.ToString("R",Format));
            File.WriteAllLines(file,lines);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }
}

internal sealed partial class KeyView
{
    Preferences prefs=Preferences.Read(Preferences.FileName);
    Window options;
    bool locked, lockAvailable, saveFailed;
    double Zoom { get { return prefs.Scale/100.0; } }
    Rect ScreenArea(double x,double y)
    {
        var dpi=VisualTreeHelper.GetDpi(this);
        foreach(var screen in System.Windows.Forms.Screen.AllScreens)
        {
            var a=screen.WorkingArea;
            var rect=new Rect(a.Left/dpi.DpiScaleX,a.Top/dpi.DpiScaleY,a.Width/dpi.DpiScaleX,a.Height/dpi.DpiScaleY);
            if(rect.Contains(x,y)) return rect;
        }
        return SystemParameters.WorkArea;
    }
    static double Fit(double v,double a,double b) { return Math.Max(a,Math.Min(b,v)); }
    void LayoutPet(bool restore)
    {
        CancelIcon();
        StopPlay();
        placed=false;
        panel.Skin=prefs.Skin;panel.Hat=prefs.Hat;panel.Sweater=prefs.Sweater;
        panel.AutoInvite=prefs.AutoInvite;
        panel.PetOnly=appMode==AppMode.Pet;
        panel.Game=panel.Keys.Game=prefs.Game && !panel.PetOnly;
        panel.Roam=prefs.Roam && !panel.PetOnly;
        panel.ShowMouse=prefs.Mouse;panel.ShowKeys=prefs.Keyboard;
        panel.Effects=panel.Trail.Effects=prefs.Effects;
        double right=Left+Width,bottom=Top+Height;
        panel.Board=prefs.Board && !panel.PetOnly;
        panel.ToolTip=panel.Board && panel.Skin==PanelView.BorderCollie?
            ToyBoxHint:"右键打开设置，按住左键拖动";
        panel.Mini=prefs.Mini || panel.PetOnly;
        panel.Trail.Mini=panel.Mini || panel.Board;
        panel.Merge=prefs.Merge;
        panel.JoinLetters=prefs.JoinLetters;
        ApplyBubbles(panel);
        panel.PauseHint="Ctrl + Alt + F"+prefs.PauseKey;
        panel.UnlockHint="Ctrl + Alt + F"+prefs.LockFunction;
        double prevCenter=panel.BoardCenter;
        bool adjusting=!restore && prefs.Board && (panel.LayoutKind!=prefs.Layout || Math.Abs(panel.DeckScale*100-prefs.Deck)>.001);
        panel.SetLayout(prefs.Layout,panel.Buddy.Finish);
        panel.Light=prefs.Light;panel.Bright=prefs.Bright;panel.Tempo=prefs.Tempo;panel.Eco=prefs.Eco;
        panel.DeckScale=prefs.Deck/100.0;
        panel.Width=panel.Board?panel.BoardWidth:panel.Game?290:panel.Mini?148:372;
        panel.Height=panel.Board?panel.BoardHeight:panel.Game?60:122;
        if(adjusting){
            right=Left+(prevCenter-panel.BoardCenter+panel.Width)*Zoom;
            bottom=Top+panel.Height*Zoom;
        }
        panel.Trail.Width=332;
        panel.Trail.Height=panel.Trail.Mini?318:270;
        panel.LayoutTransform=new ScaleTransform(Zoom,Zoom);
        panel.Trail.LayoutTransform=new ScaleTransform(Zoom,Zoom);
        Width=panel.Width*Zoom;
        Height=panel.Height*Zoom;
        Opacity=prefs.Alpha/100.0;
        if(floating!=null)
        {
            floating.Opacity=Opacity;
            floating.Width=panel.Trail.Width*Zoom;
            floating.Height=panel.Trail.Height*Zoom;
        }
        if(restore)
        {
            var desktop=SystemParameters.WorkArea;
            right=double.IsNaN(prefs.X)?desktop.Right-32:prefs.X+Width;
            bottom=double.IsNaN(prefs.Y)?desktop.Bottom-32:prefs.Y+Height;
        }
        var area=ScreenArea(right-Width/2,bottom-Height/2);
        Left=Fit(right-Width,area.Left,area.Right-Width);
        Top=Fit(bottom-Height,area.Top+(panel.Trail.Mini?52*Zoom:0),area.Bottom-Height);
        AlignTrail();
        panel.InvalidateVisual();
        panel.Trail.InvalidateVisual();
    }
    void Remember()
    {
        if(WindowState==WindowState.Normal && !panel.PetOnly){ prefs.X=Left; prefs.Y=Top; StorePosition(); }
        saveFailed=!prefs.Save(Preferences.FileName);
    }
    void SetLocked(bool value)
    {
        if(handle==IntPtr.Zero) return;
        CancelIcon();
        StopPlay();
        ReleasePet(true);placed=false;panel.Walking=panel.Falling=false;
        value=value && lockAvailable;
        int style=GetWindowLong(handle,-20);
        SetWindowLong(handle,-20,value ? style|0x20 : style & ~0x20);
        locked=(GetWindowLong(handle,-20)&0x20)!=0;
        panel.Locked=locked;
        HoverAt(0);
        panel.InvalidateVisual();
        if(options!=null){
            Field<CheckBox>("lockCat").IsChecked=locked;
            RefreshAlbum();
        }
    }
    T Field<T>(string name) where T:FrameworkElement { return (T)options.FindName(name); }
    bool updating;
    void RefreshForm()
    {
        if(options==null) return;
        updating=true;
        var on=PanelView.Ink("FFC7C8"); var off=PanelView.Ink("F8E6D6");
        Field<Button>("mini").Background=prefs.Mini&&!prefs.Roam?on:off;
        Field<Button>("board").Background=prefs.Board?on:off;
        Field<Button>("standard").Background=!prefs.Mini&&!prefs.Game&&!prefs.Board?on:off;
        Field<Button>("game").Background=prefs.Game?on:off;
        Field<Button>("roam").Background=prefs.Roam?on:off;
        RefreshStudio(on,off);
        RefreshExtras();
        RefreshCompanion();
        RefreshTabs(on,off);
        RefreshBubbleStudio(on,off);
        RefreshToys();
        RefreshAlbum();
        Field<Slider>("size").Value=prefs.Scale;
        Field<Slider>("deck").Value=prefs.Deck;
        Field<DockPanel>("deckRow").Visibility=prefs.Board?Visibility.Visible:Visibility.Collapsed;
        Field<TextBlock>("deckValue").Text=prefs.Deck+"%";
        Field<Slider>("alpha").Value=prefs.Alpha;
        Field<Slider>("life").Value=prefs.Life;
        Field<TextBlock>("sizeValue").Text=prefs.Scale+"%";
        Field<TextBlock>("alphaValue").Text=prefs.Alpha+"%";
        Field<TextBlock>("lifeValue").Text=(prefs.Life/10.0).ToString("F1")+"s";
        Field<CheckBox>("merge").IsChecked=prefs.Merge;
        Field<CheckBox>("letters").IsChecked=prefs.JoinLetters;
        Field<CheckBox>("letters").IsEnabled=!prefs.Game;
        Field<CheckBox>("chinese").IsChecked=prefs.ChineseBubbles;
        Field<CheckBox>("chinese").IsEnabled=prefs.Keyboard && !prefs.Game;
        Field<CheckBox>("wechat").IsChecked=prefs.WeChatBubbles;
        Field<CheckBox>("wechat").IsEnabled=prefs.ChineseBubbles && prefs.Keyboard && !prefs.Game;
        Field<TextBlock>("imeStatus").Visibility=prefs.ChineseBubbles && prefs.Keyboard && !prefs.Game?Visibility.Visible:Visibility.Collapsed;
        Field<TextBlock>("imeStatus").Text="上次识别 · "+lastImeStatus;
        Field<TextBlock>("demo").Text=prefs.ChineseBubbles && prefs.Keyboard && !prefs.Game?"你好":"hua";
        Field<CheckBox>("lockCat").IsEnabled=lockAvailable;
        Field<CheckBox>("lockCat").IsChecked=locked;
        Field<Button>("pause").Content=panel.Paused?"继续显示":"暂停显示";
        Field<TextBlock>("shortcuts").Text=(lockAvailable?panel.UnlockHint+"   锁定 / 解锁（重启自动解锁）":"锁定快捷键被占用，已禁用穿透")+
            (panel.Hotkey?"\n"+panel.PauseHint+"   暂停 / 继续":"\n暂停快捷键被占用，请用面板按钮")+
            "\n打开设置时，暂不显示输入";
        var error=Field<TextBlock>("error");
        error.Text="设置未能写入，请检查程序所在文件夹的权限";
        error.Visibility=saveFailed || panel.Stats.WriteError || panel.Buddy.WriteError?Visibility.Visible:Visibility.Collapsed;
        updating=false;
    }
    void Change()
    {
        LayoutPet(false);
        Remember();
        RefreshForm();
    }
    void OpenOptions()
    {
        if(hiddenForFullScreen)SetFullScreenHidden(false);
        if(options!=null){ options.Activate(); return; }
        using(var stream=typeof(KeyView).Assembly.GetManifestResourceStream("Settings.xaml"))
            options=(Window)XamlReader.Load(stream);
        options.Owner=this;
        UpdateState();
        var form=options;
        var area=ScreenArea(Left+Width/2,Top+Height/2);
        form.Left=Fit(Left>area.Left+form.Width+12 ? Left-form.Width-12 : Left+Width+12,area.Left,area.Right-form.Width);
        form.MaxHeight=area.Height;
        form.Top=Fit(Top+Height-form.Height,area.Top,area.Bottom-form.Height);
        form.SizeChanged+=delegate {form.Top=Fit(form.Top,area.Top,area.Bottom-form.ActualHeight);};
        form.ContentRendered+=delegate { form.Top=Fit(form.Top,area.Top,area.Bottom-form.ActualHeight); };
        Field<DockPanel>("heading").MouseLeftButtonDown+=delegate(object sender,System.Windows.Input.MouseButtonEventArgs e)
        {
            if(e.LeftButton==System.Windows.Input.MouseButtonState.Pressed) form.DragMove();
        };
        Field<Button>("done").Click+=delegate { form.Close(); };
        Field<Button>("quit").Click+=delegate { Close(); };
        Field<Button>("pause").Click+=delegate { TogglePause(); form.Close(); };
        Field<CheckBox>("startup").Click+=delegate { SyncStartup(Field<CheckBox>("startup").IsChecked==true); };
        SyncStartup();
        InitStudio();
        InitExtras();
        InitBubbleStudio();
        InitActionPreview();
        InitTabs();
        InitCompanion();
        InitAlbum();
        Field<Button>("reset").Click+=delegate {
            prefs=new Preferences{Board=true,Mini=false}; ResetCompanion(); SetLocked(false); BindShortcuts(); LayoutPet(true); Remember(); RefreshForm();
        };
        Field<CheckBox>("merge").Click+=delegate { prefs.Merge=Field<CheckBox>("merge").IsChecked==true; Change(); };
        Field<CheckBox>("letters").Click+=delegate { prefs.JoinLetters=Field<CheckBox>("letters").IsChecked==true; Change(); };
        Field<CheckBox>("chinese").Click+=delegate { prefs.ChineseBubbles=Field<CheckBox>("chinese").IsChecked==true; Change(); };
        Field<CheckBox>("wechat").Click+=delegate { prefs.WeChatBubbles=Field<CheckBox>("wechat").IsChecked==true; Change(); };
        Field<CheckBox>("lockCat").Click+=delegate { SetLocked(Field<CheckBox>("lockCat").IsChecked==true); };
        foreach(string name in new[]{"size","alpha","life","deck"})
        {
            Field<Slider>(name).ValueChanged+=delegate {
                if(updating) return;
                prefs.Scale=(int)Field<Slider>("size").Value;
                prefs.Deck=(int)Field<Slider>("deck").Value;
                prefs.Alpha=(int)Field<Slider>("alpha").Value;
                prefs.Life=(int)Field<Slider>("life").Value;
                LayoutPet(false); RefreshForm();
            };
        }
        form.Closed+=delegate {
            StopBubbleStudio();
            StopActionPreview();
            options=null;
            reportImage=null;
            waitForRelease=true;
            if(handle!=IntPtr.Zero){ Remember(); SyncApplication(); UpdateState(); }
        };
        RefreshForm();
        form.Show();
        form.Activate();
    }
}
