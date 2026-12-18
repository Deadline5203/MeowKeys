using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;

internal sealed partial class PanelView
{
    internal int Character,Hour=-1;
    int? lastCuddle;
    bool Morning {get{return DailyBoard && !actionDemo && Hour>=6 && Hour<10;}}
    bool Night {get{return Hour>=22 || Hour>=0 && Hour<6;}}
    bool QuietHours {get{return DailyBoard && !actionDemo && (Night || Hour>=12 && Hour<14);}}
    bool Contented {get{return lastCuddle.HasValue && unchecked((uint)(Environment.TickCount-lastCuddle.Value))<120000;}}
    internal string Feeling {
        get {
            if(Skin!=BorderCollie || Buddy.Full<30)return Buddy.Mood;
            if(Contented)return "很满足";
            if(QuietHours)return Night?"想睡了":"想午休";
            return Character==2?"求摸摸":Character==1?"很放松":Buddy.Mood;
        }
    }
    double TailSpeed {
        get {
            if(Skin!=BorderCollie || actionDemo)return 1;
            double speed=Character==1?.72:Character==2?1.18:1;
            if(Contented)speed*=1.15;
            return QuietHours?speed*.67:speed;
        }
    }
}

// 时间间隔使用单调时钟，日期和下班时间使用本地时钟。只保存当天的专注总时长。
internal sealed class Workday
{
    internal enum Phase { Idle, Focus, Rest }
    internal Phase State;
    internal int LeftMs,TodayMs;
    internal int Day {get{return day;}}
    internal bool Paused,WriteError;
    internal int water,move;
    int previous,day,endDay,previousMinute=-1;
    bool ticking,dirty;
    string focusMessage,intervalMessage;
    bool leaving;
    internal string Pending {
        get {return leaving?"辛苦啦，收工陪我玩吧":focusMessage??intervalMessage;}
    }
    internal string TakeMessage()
    {
        string message=Pending;
        if(leaving)leaving=false;
        else focusMessage=null;
        intervalMessage=null;
        return message;
    }
    internal void SetWater(){water=0;intervalMessage=null;}
    internal void SetMove(){move=0;intervalMessage=null;}
    internal void SetEnd(){previousMinute=-1;leaving=false;}
    static readonly string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MeowKeys.focus");
    internal Workday()
    {
        day=Activity.Today;
        try{
            if(!File.Exists(file))return;
            string[] s=File.ReadAllLines(file);
            int total;
            if(s.Length==2 && s[0]==day.ToString() && int.TryParse(s[1],out total) && total>=0 && total<=90000000)
                TodayMs=total;
        }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal void Save()
    {
        if(!dirty)return;
        try{
            File.WriteAllLines(file,new[]{day.ToString(),TodayMs.ToString()});
            dirty=WriteError=false;
        }catch(IOException){WriteError=true;}catch(UnauthorizedAccessException){WriteError=true;}
    }
    internal void Toggle(Preferences p)
    {
        if(State==Phase.Idle){
            State=Phase.Focus;
            focusMessage=null;
            LeftMs=p.FocusMinutes*60000;
        }else Paused=!Paused;
    }
    internal void Stop()
    {
        State=Phase.Idle;LeftMs=0;Paused=false;focusMessage=null;
        Save();
    }
    internal void ResetAlerts()
    {
        SetWater();SetMove();SetEnd();
    }
    static bool Due(ref int elapsed,int minutes,int delta)
    {
        if(minutes==0)return false;
        elapsed+=delta;
        if(elapsed<minutes*60000)return false;
        elapsed-=minutes*60000;
        return true;
    }
    internal void Tick(Preferences p,int now,DateTime local,bool suspended)
    {
        int date=local.Year*10000+local.Month*100+local.Day;
        if(date!=day){
            day=date;TodayMs=0;dirty=false;SetEnd();intervalMessage=null;
        }
        int minute=local.Hour*60+local.Minute;
        if(p.EndMinutes>0 && previousMinute>=0 && previousMinute<p.EndMinutes && minute>=p.EndMinutes && endDay!=day){
            endDay=day;
            leaving=true;
        }
        previousMinute=minute;
        int delta=unchecked(now-previous);
        previous=now;
        bool advance=ticking && !suspended && delta>0 && delta<=10000;
        ticking=!suspended;
        if(!advance)return;
        bool drink=Due(ref water,p.WaterMinutes,delta);
        bool stand=Due(ref move,p.MoveMinutes,delta);
        if(drink || stand)
            intervalMessage=drink && stand?"起来走走，顺便喝口水":"现在"+(drink?"喝口水吧":"起来活动一下吧");
        if(State==Phase.Idle || Paused)return;
        if(State==Phase.Focus){
            int before=TodayMs;
            TodayMs+=Math.Min(delta,LeftMs);
            dirty=true;
            if(before/60000!=TodayMs/60000)Save();
        }
        LeftMs-=delta;
        if(LeftMs>0)return;
        if(State==Phase.Focus){
            State=Phase.Rest;
            LeftMs+=p.BreakMinutes*60000;
            focusMessage="专注完成，休息 "+p.BreakMinutes+" 分钟吧";
            Save();
        }else{
            Stop();
            focusMessage="休息结束，准备好了吗？";
        }
    }
}

internal sealed partial class KeyView
{
    readonly Workday workday=new Workday();
    int reminderStart;
    void StepWorkday()
    {
        var local=DateTime.Now;
        int now=Environment.TickCount;
        panel.Hour=prefs.DayCycle?local.Hour:-1;
        panel.Character=prefs.Character;
        bool suspend=hiddenForFullScreen || panel.Paused || appMode==AppMode.Hide || WindowState==WindowState.Minimized;
        int date=DailyHistory.DateKey(local);
        bool rollover=workday.Day!=date;
        if(rollover)panel.Stats.ResetDay(date);
        workday.Tick(prefs,now,local,suspend);
        if(rollover || unchecked((uint)(now-reportTick))>=30000){
            if(options!=null && tabIndex==9)RefreshReport();
            else if(!suspend || rollover)SaveReport();
        }
        if(options!=null && tabIndex==6)RefreshClock();
        if(!running || suspend)return;
        if(panel.Trail.Reminder!=null && unchecked(now-reminderStart)>=6500){
            panel.Trail.Reminder=null;
            panel.Trail.InvalidateVisual();
        }
        if(workday.Pending!=null && panel.Trail.Reminder==null){
            panel.Trail.Reminder=workday.TakeMessage();
            reminderStart=now;
            panel.Trail.InvalidateVisual();
        }
    }
    string TimerLabel()
    {
        bool idle=workday.State==Workday.Phase.Idle;
        int seconds=idle?prefs.FocusMinutes*60:(workday.LeftMs+999)/1000;
        string label=idle?"准备专注":workday.Paused || panel.Paused?"已暂停":
            workday.State==Workday.Phase.Focus?"专注中":"休息中";
        return label+"   "+(seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
    }
    void RefreshClock()
    {
        bool idle=workday.State==Workday.Phase.Idle;
        Field<TextBlock>("countdown").Text=TimerLabel();
        Field<TextBlock>("focusTotal").Text=workday.WriteError?"今日时长未能保存":"今日专注 "+workday.TodayMs/60000+" 分钟";
        Field<Button>("focusStart").Content=idle?"开始专注":workday.Paused?"继续":"暂停";
        Field<Button>("focusStart").IsEnabled=!panel.Paused;
        Field<Button>("focusStop").IsEnabled=!idle;
        Field<ComboBox>("focusTime").IsEnabled=Field<ComboBox>("breakTime").IsEnabled=idle;
    }
    static string Duration(int n,bool clock)
    {
        if(n==0)return "关闭";
        return clock?(n/60).ToString("00")+":"+(n%60).ToString("00"):n+" 分钟";
    }
    void SetDuration(string id,int value,int[] values,Action<int> set)
    {
        var box=Field<ComboBox>(id);
        bool clock=id=="endTime";
        foreach(int n in values)box.Items.Add(Duration(n,clock));
        if(!box.Items.Contains(Duration(value,clock)))box.Items.Add(Duration(value,clock));
        box.SelectionChanged+=delegate{
            if(updating || box.SelectedIndex<0)return;
            set(box.SelectedIndex<values.Length?values[box.SelectedIndex]:value);
            Remember();RefreshClock();
        };
    }
    void InitCompanion()
    {
        InitRules();
        Field<Button>("page6").Click+=delegate{SelectPage(6);RefreshClock();};
        Field<Button>("showRules").Click+=delegate{ShowRules(true);};
        Field<Button>("showRoutine").Click+=delegate{ShowRules(false);};
        var character=Field<ComboBox>("character");
        character.ItemsSource=new[]{"活泼","温顺","黏人"};
        character.SelectionChanged+=delegate{
            if(updating || character.SelectedIndex<0)return;
            prefs.Character=character.SelectedIndex;
            Remember();RefreshForm();
        };
        Field<CheckBox>("dayCycle").Click+=delegate{
            prefs.DayCycle=Field<CheckBox>("dayCycle").IsChecked==true;
            Remember();RefreshForm();
        };
        SetDuration("focusTime",prefs.FocusMinutes,new[]{1,5,15,25,30,45,50,60,90},n=>prefs.FocusMinutes=n);
        SetDuration("breakTime",prefs.BreakMinutes,new[]{1,3,5,10,15,20},n=>prefs.BreakMinutes=n);
        int[] intervals={0,1,15,20,30,45,60,90,120};
        SetDuration("waterTime",prefs.WaterMinutes,intervals,n=>{prefs.WaterMinutes=n;workday.SetWater();});
        SetDuration("moveTime",prefs.MoveMinutes,intervals,n=>{prefs.MoveMinutes=n;workday.SetMove();});
        SetDuration("endTime",prefs.EndMinutes,new[]{0,960,990,1020,1050,1080,1110,1140,1170,1200,1230,1260,1320,1380},n=>{prefs.EndMinutes=n;workday.SetEnd();});
        Field<Button>("focusStart").Click+=delegate{StepWorkday();workday.Toggle(prefs);RefreshClock();};
        Field<Button>("focusStop").Click+=delegate{StepWorkday();workday.Stop();RefreshClock();};
    }
    void ShowRules(bool show)
    {
        Field<StackPanel>("routine").Visibility=show?Visibility.Collapsed:Visibility.Visible;
        Field<StackPanel>("appRules").Visibility=show?Visibility.Visible:Visibility.Collapsed;
        Field<ScrollViewer>("pages").ScrollToTop();
    }
    void ResetCompanion()
    {
        workday.Stop();workday.ResetAlerts();RefreshRules();
        RefreshBindings();Field<TextBlock>("bindingNote").Text="已恢复默认彩蛋";
        Field<TextBlock>("ruleMessage").Text="";
    }
    void RefreshCompanion()
    {
        panel.Character=prefs.Character;
        panel.Hour=prefs.DayCycle?DateTime.Now.Hour:-1;
        Field<ComboBox>("character").SelectedIndex=prefs.Character;
        Field<CheckBox>("dayCycle").IsChecked=prefs.DayCycle;
        string[] hints={"爱摇尾巴，空闲时最多出去玩两次","尾巴轻轻摆，少出门，喜欢安静陪你","更快凑过来求摸，摇尾巴也更欢"};
        Field<TextBlock>("characterHint").Text=hints[prefs.Character]+(prefs.DayCycle?"。早上伸懒腰，午间和夜里早些趴下。":"。");
        Field<ComboBox>("focusTime").SelectedItem=Duration(prefs.FocusMinutes,false);
        Field<ComboBox>("breakTime").SelectedItem=Duration(prefs.BreakMinutes,false);
        Field<ComboBox>("waterTime").SelectedItem=Duration(prefs.WaterMinutes,false);
        Field<ComboBox>("moveTime").SelectedItem=Duration(prefs.MoveMinutes,false);
        Field<ComboBox>("endTime").SelectedItem=Duration(prefs.EndMinutes,true);
        RefreshClock();
    }
}
