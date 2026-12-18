using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;

internal enum AppMode { Normal, Pet, Shortcuts, Hide }

internal sealed partial class Preferences
{
    internal readonly Dictionary<string,AppMode> Rules=new Dictionary<string,AppMode>(StringComparer.OrdinalIgnoreCase);
    internal int Character,EndMinutes,WaterMinutes,MoveMinutes,FocusMinutes=25,BreakMinutes=5;
    internal bool DayCycle=true,ShortcutEggs=true,AutoInvite=true;
    internal static string ProgramName(string input)
    {
        string name=input.Trim();
        if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
        if(name.Length==0 || name.Length>240 || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
            name.Contains("=") || name=="." || name=="..")return "";
        return name;
    }
    bool ReadCompanion(string key,string value)
    {
        if(key.StartsWith("Egg.",StringComparison.Ordinal)){
            LoadBinding(key.Substring(4),value);
            return true;
        }
        int n;
        if(key.StartsWith("Rule.",StringComparison.Ordinal)){
            string name=ProgramName(key.Substring(5));
            if(name!="" && int.TryParse(value,out n) && n>=1 && n<=3)Rules[name]=(AppMode)n;
            return true;
        }
        if(!int.TryParse(value,out n))return false;
        switch(key){
            case "Character": Character=n>=0 && n<=2?n:0;break;
            case "DayCycle": DayCycle=n!=0;break;
            case "ShortcutEggs": ShortcutEggs=n!=0;break;
            case "AutoInvite": AutoInvite=n!=0;break;
            case "EndMinutes": EndMinutes=n>=1 && n<1440?n:0;break;
            case "WaterMinutes": WaterMinutes=n>=1 && n<=180?n:0;break;
            case "MoveMinutes": MoveMinutes=n>=1 && n<=180?n:0;break;
            case "FocusMinutes": FocusMinutes=n>=1 && n<=180?n:25;break;
            case "BreakMinutes": BreakMinutes=n>=1 && n<=60?n:5;break;
            default:return false;
        }
        return true;
    }
    void SaveCompanion(List<string> lines)
    {
        lines.Add("Character="+Character);
        lines.Add("DayCycle="+(DayCycle?1:0));
        lines.Add("ShortcutEggs="+(ShortcutEggs?1:0));
        lines.Add("AutoInvite="+(AutoInvite?1:0));
        lines.Add("EndMinutes="+EndMinutes);
        lines.Add("WaterMinutes="+WaterMinutes);
        lines.Add("MoveMinutes="+MoveMinutes);
        lines.Add("FocusMinutes="+FocusMinutes);
        lines.Add("BreakMinutes="+BreakMinutes);
        foreach(var item in Rules)lines.Add("Rule."+item.Key+"="+(int)item.Value);
        foreach(var item in Bindings)lines.Add("Egg."+item.Key+"="+item.Value);
    }
}

internal sealed partial class KeyView
{
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out int pid);
    [DllImport("kernel32.dll")] static extern int GetCurrentProcessId();
    AppMode appMode;
    int lastPid;
    IntPtr lastFront;
    string lastProgram;
    static readonly string[] modeNames={"正常显示","只留宠物","只显快捷键","完全隐藏"};

    // 只在用户设置了规则时查询前台程序。按窗口和进程缓存，切换时先清掉旧输入。
    AppMode FrontMode()
    {
        if(prefs.Rules.Count==0)return AppMode.Normal;
        IntPtr front=FullScreenWindow.GetForegroundWindow();
        int pid;
        if(front==IntPtr.Zero || GetWindowThreadProcessId(front,out pid)==0)
            return appMode==AppMode.Hide?appMode:AppMode.Pet;
        if(pid==GetCurrentProcessId())return options==null?appMode:AppMode.Normal;
        if(front!=lastFront || pid!=lastPid){
            lastFront=front;lastPid=pid;lastProgram=null;
            try{
                using(var process=Process.GetProcessById(pid))lastProgram=process.ProcessName;
            }catch(InvalidOperationException){}catch(ArgumentException){}catch(System.ComponentModel.Win32Exception){}
        }
        if(string.IsNullOrEmpty(lastProgram))return AppMode.Pet;
        AppMode mode;
        return prefs.Rules.TryGetValue(lastProgram,out mode)?mode:AppMode.Normal;
    }
    bool SyncApplication()
    {
        return ChangeApplication(FrontMode());
    }
    bool ChangeApplication(AppMode next)
    {
        if(next==appMode)return false;
        bool resize=appMode==AppMode.Pet || next==AppMode.Pet;
        appMode=next;
        waitForRelease=true;
        ReleasePet(true);
        if(resize)LayoutPet(false);
        UpdateState(next!=AppMode.Hide);
        if(next==AppMode.Hide)SetFullScreenHidden(true);
        return true;
    }

    bool SampleKeys(int now)
    {
        if(appMode==AppMode.Normal)return panel.Keys.Sample(now,ReadShown);
        if(appMode!=AppMode.Shortcuts || !prefs.Keyboard)return false;
        // 只接受 Ctrl、Alt 或 Win 组合，Shift 单独按下仍可能在输入正文。
        return panel.Keys.Sample(now,HasShortcut()?shortcutReader:noKeys);
    }
    static readonly Func<int,bool> noKeys=key=>false;
    Func<int,bool> shortcutReader;
    bool HasShortcut()
    {
        if(!pressed(17) && !pressed(18) && !pressed(91) && !pressed(92))return false;
        foreach(int key in panel.Keys.Order)
            if(key!=17 && key!=18 && key!=16 && key!=91 && !LiveKeys.Mouse(key) && pressed(key))return true;
        return false;
    }
    bool ShortcutKey(int key){return !LiveKeys.Mouse(key) && ReadShown(key);}

    void InitRules()
    {
        var modes=Field<ComboBox>("ruleMode");
        modes.ItemsSource=new[]{modeNames[1],modeNames[2],modeNames[3]};
        modes.SelectedIndex=0;
        var name=Field<TextBox>("ruleProgram");
        var note=Field<TextBlock>("ruleMessage");
        Field<Button>("pickProgram").Click+=delegate{
            var dialog=new Microsoft.Win32.OpenFileDialog{Filter="应用程序 (*.exe)|*.exe",CheckFileExists=true};
            if(dialog.ShowDialog(options)==true)name.Text=dialog.SafeFileName;
        };
        Field<Button>("addRule").Click+=delegate{
            string key=Preferences.ProgramName(name.Text);
            if(key=="" || key.Equals("MeowKeys",StringComparison.OrdinalIgnoreCase)){
                note.Text="请填写其他程序的文件名，例如 Weixin.exe";return;
            }
            prefs.Rules[key]=(AppMode)(modes.SelectedIndex+1);
            Remember();
            note.Text=saveFailed?"保存失败，请检查文件夹权限":"已保存 "+key+".exe，切换到该程序时生效";
            name.Clear();RefreshRules();
        };
        RefreshRules();
    }
    void RefreshRules()
    {
        var list=Field<StackPanel>("ruleList");
        list.Children.Clear();
        foreach(var entry in prefs.Rules){
            string key=entry.Key;
            var row=new DockPanel{Margin=new Thickness(0,6,0,0)};
            var remove=new Button{Content="移除",Padding=new Thickness(8,3,8,3),FontSize=12};
            remove.Click+=delegate{
                prefs.Rules.Remove(key);Remember();RefreshRules();
                Field<TextBlock>("ruleMessage").Text="已移除 "+key+".exe 的规则";
            };
            DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);
            var mode=new TextBlock{Text=modeNames[(int)entry.Value],Width=94,FontSize=13,Foreground=PanelView.Ink("24655B")};
            DockPanel.SetDock(mode,Dock.Right);row.Children.Add(mode);
            row.Children.Add(new TextBlock{Text=key+".exe",FontSize=13,TextTrimming=TextTrimming.CharacterEllipsis,ToolTip=key+".exe"});
            list.Children.Add(row);
        }
    }
}
