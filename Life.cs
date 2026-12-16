using System;
using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;
using System.Globalization;
using System.Runtime.InteropServices;

// Rolling rates contain only counts per time bucket. Only daily totals, XP and best combo go to disk.
internal sealed class Activity
{
    internal static readonly string DataFile=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MeowKeys.stats");
    internal int Keyboard,Clicks,MinutesMs,Best,Xp,Apm,Cps;
    internal int Level { get { return 1+Xp/500; } }
    internal bool WriteError;
    readonly int[] actions=new int[600], clicks=new int[10];
    int idx,remainder,day,last,flush;
    bool active;
    internal static int Today { get { var d=DateTime.Today; return d.Year*10000+d.Month*100+d.Day; } }
    internal void ResetDay(int date)
    {
        if(day==date) return;
        day=date;
        Keyboard=Clicks=MinutesMs=0;
        Stop();
    }
    internal void Load(string path)
    {
        if(File.Exists(path)) try {
            string[] s=File.ReadAllLines(path);
            if(s.Length==6)
            {
                int[] n=Array.ConvertAll(s,x=>Math.Max(0,int.Parse(x,CultureInfo.InvariantCulture)));
                day=n[0]; Keyboard=n[1]; Clicks=n[2]; MinutesMs=n[3]; Best=n[4]; Xp=n[5];
            }
        } catch(Exception){}
        ResetDay(Today);
    }
    internal void Save(string path)
    {
        try {
            File.WriteAllLines(path,new[]{day.ToString(),Keyboard.ToString(),Clicks.ToString(),MinutesMs.ToString(),Best.ToString(),Xp.ToString()});
            WriteError=false;
        } catch(IOException){WriteError=true;}
        catch(UnauthorizedAccessException){WriteError=true;}
    }
    internal void Stop()
    {
        active=false;
        Apm=Cps=remainder=idx=0;
        Array.Clear(actions,0,actions.Length); Array.Clear(clicks,0,clicks.Length);
    }
    internal void Step(int now)
    {
        if(!active){active=true; last=now;return;}
        int elapsed=unchecked(now-last); last=now;
        if(elapsed<0 || elapsed>60000){ Stop(); return; }
        MinutesMs+=Math.Min(elapsed,2000);
        flush+=elapsed;
        remainder+=elapsed;
        while(remainder>=100)
        {
            remainder-=100;
            idx=(idx+1)%600;
            Apm-=actions[idx]; actions[idx]=0;
            Cps-=clicks[idx%10]; clicks[idx%10]=0;
        }
    }
    internal void Tick(int now)
    {
        ResetDay(Today);
        Step(now);
        if(flush>=30000){ flush=0; Save(DataFile); }
    }
    internal void Add(bool mouse)
    {
        if(mouse){Clicks++;Cps++;clicks[idx%10]++;} else Keyboard++;
        actions[idx]++;Apm++;Xp++;
    }
}

internal sealed class Tones
{
    readonly SoundPlayer click=Make(false), chirp=Make(true);
    bool started;
    int last;
    static SoundPlayer Make(bool pet)
    {
        var m=new MemoryStream(); var w=new BinaryWriter(m);
        const int rate=22050;
        int n=pet?8900:920;
        w.Write(0x46464952);w.Write(36+n*2);w.Write(0x45564157);
        w.Write(0x20746D66);w.Write(16);w.Write((short)1);w.Write((short)1);
        w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);
        w.Write(0x61746164);w.Write(n*2);
        var random=new Random(3);double phase=0;
        for(int i=0;i<n;i++){
            double t=(double)i/n;
            phase+=Math.PI*2*(pet?470+260*Math.Sin(t*4.2):1050-420*t)/rate;
            double v=pet?Math.Sin(Math.PI*t)*(Math.Sin(phase)+.32*Math.Sin(2*phase)+.1*Math.Sin(3*phase)):
                (Math.Exp(-t*10)+.58*Math.Exp(-Math.Abs(t-.39)*20))*(random.NextDouble()*2-1+.66*Math.Sin(phase));
            w.Write((short)(v*(pet?3000:6000)));
        }
        w.Flush();m.Position=0;
        return new SoundPlayer(m);
    }
    internal void Play(int now,bool pet)
    {
        if(!pet && started && unchecked(now-last)<55) return;
        try { (pet?chirp:click).Play(); started=true;last=now; } catch(Exception){}
    }
}

internal sealed class Motion
{
    internal double Speed,Drop,PosX,PosY,Stride,Squash;
    internal bool Ground;
    int facing=-1;
    internal void Place(double x,double y)
    {
        PosX=x;PosY=y;Speed=Drop=Squash=0;Ground=false;
    }
    internal void Move(double dt,double left,double right,double floor,double target,bool walk)
    {
        Squash=Math.Max(0,Squash-dt*5);
        if(!Ground || Math.Abs(PosY-floor)>.5)
        {
            Drop+=1800*dt;PosY+=Drop*dt;
            if(PosY>=floor)
            {
                PosY=floor;Squash=Math.Min(1,Drop/440);
                if(Drop>165) Drop*=-.32;
                else {Drop=0; Ground=true;}
            }
            return;
        }
        if(!walk){Speed=0;return;}
        double dx=target-PosX;
        if(Math.Abs(dx)>95 && Math.Abs(dx)<400) facing=Math.Sign(dx);
        if(PosX<=left+1) facing=1;
        if(PosX>=right-1) facing=-1;
        double desired=facing*(Math.Abs(dx)>95 && Math.Abs(dx)<400?104:56);
        Speed+=(desired-Speed)*Math.Min(1,dt*6);
        PosX=Math.Max(left,Math.Min(right,PosX+Speed*dt));
        Stride+=Speed*dt/8;
    }
}

internal sealed partial class KeyView
{
    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out System.Drawing.Point position);

    // The pet can be inactive or click-through. Map desktop pixels through
    // the actual visual so monitor DPI and the pet's scale are both applied.
    internal static bool TryPointer(FrameworkElement visual,out Point local)
    {
        local=default(Point);
        System.Drawing.Point screen;
        if(PresentationSource.FromVisual(visual)==null || !GetCursorPos(out screen))return false;
        local=visual.PointFromScreen(new Point(screen.X,screen.Y));
        return !double.IsNaN(local.X) && !double.IsInfinity(local.X) &&
               !double.IsNaN(local.Y) && !double.IsInfinity(local.Y);
    }

    readonly Motion travel=new Motion();
    Tones tones;
    int lastStep;
    bool placed;
    Point grab;
    bool heldPet;
    bool ReadShown(int code)
    {
        if(code<=6) return prefs.Mouse && pressed(code);
        if(ordered && LiveKeys.Letter(code)) return prefs.Keyboard && letterDown[code-65];
        if(prefs.Board && prefs.Keyboard){
            int bit=code==16?1:code==17?2:code==18?4:code==91?8:0;
            if(bit!=0){
                int right=code==16?161:code==17?163:code==18?165:92;
                if(pressed(right))panel.SideMask|=bit;else panel.SideMask&=~bit;
            }
        }
        return prefs.Keyboard && pressed(code);
    }
    void ActivateLife()
    {
        panel.Stats.Load(Activity.DataFile);
        panel.Buddy.Load(Care.FileName);
        if(panel.Buddy.Sync(Activity.Today,panel.Stats.MinutesMs))panel.Buddy.Save(Care.FileName);
        if(prefs.Hat==4 && !panel.Buddy.Has(4))prefs.Hat=0;
        panel.Keys.OnPress=delegate(int code,int time){
            bool mouse=code<=6;
            if(ime!=null && ime.WeChatReady){
                bool modified=panel.Keys.Held(17) || panel.Keys.Held(18) || panel.Keys.Held(91) || panel.Keys.Held(16);
                ime.TypingSignal(!modified && LiveKeys.Letter(code),
                    !modified && (code==32 || code>=48 && code<=57 || code>=96 && code<=105));
            }
            panel.Signal(code,time);
            if(code>=256)return;
            panel.Stats.Add(mouse);
            if(!mouse && prefs.KeysSound) Tone(time,false);
        };
    }
    void Tone(int now,bool pet)
    {
        if(tones==null)tones=new Tones();
        tones.Play(now,pet);
    }
    void Carry(MouseButtonEventArgs e)
    {
        if(heldPet) return;
        grab=e.GetPosition(this);
        heldPet=CaptureMouse();
        dragging=heldPet;
        panel.Picked=false;
        e.Handled=true;
    }
    void OnCarry(object sender,MouseEventArgs e)
    {
        if(!heldPet || locked) return;
        Vector delta=e.GetPosition(this)-grab;
        if(!panel.Picked && delta.Length<4)return;
        panel.Picked=true;
        Left+=delta.X;Top+=delta.Y;
        panel.InvalidateVisual();
    }
    void ReleasePet(bool cancel)
    {
        if(!heldPet)return;
        heldPet=false;
        if(IsMouseCaptured)ReleaseMouseCapture();
        if(!cancel && !panel.Picked && running && !prefs.Game)
        {
            panel.Pat(Environment.TickCount);
            if(prefs.Voice) Tone(Environment.TickCount,true);
        }
        dragging=false;panel.Picked=false;
        if(handle!=IntPtr.Zero && !cancel){ LayoutPet(false); Remember(); }
        panel.InvalidateVisual();
    }
    void FadePet(bool near,double factor)
    {
        double target=prefs.Alpha/100.0*(near?.34:1);
        if(Opacity==target)return;
        Opacity=Math.Abs(Opacity-target)<.005?target:Opacity+(target-Opacity)*factor;
        if(floating!=null)floating.Opacity=Opacity;
    }
    void StepLife(int now)
    {
        panel.Stats.Tick(now);
        if(panel.Buddy.Sync(Activity.Today,panel.Stats.MinutesMs))panel.Buddy.Save(Care.FileName);
        FadePet(prefs.AutoFade && !dragging && !locked && IsMouseOver,.2);
        if(dragging || prefs.Game || !IsLoaded){lastStep=now;return;}
        double dt=Math.Min(.045,Math.Max(0,unchecked(now-lastStep)/1000.0));lastStep=now;
        if(!panel.FollowPointer && (!panel.Roam || locked))return;
        Point cursor;
        if(!TryPointer(panel,out cursor))return;
        panel.AimAt(cursor.X-(prefs.Board?panel.BoardCenter:prefs.Mini?74:66),cursor.Y-(prefs.Board?61:53),dt);
        if(!panel.Roam || locked)return;
        if(!placed){travel.Place(Left,Top);placed=true;}
        var bounds=ScreenArea(Left+Width/2,Top+Height/2);
        bool walk=panel.CanWalk && !IsMouseOver;
        travel.Move(dt,bounds.Left,bounds.Right-Width,bounds.Bottom-Height+6*Zoom,
            Left+cursor.X*Zoom-Width/2,walk);
        panel.Stride=travel.Stride;
        panel.Walking=walk && travel.Ground && Math.Abs(travel.Speed)>1;
        panel.Falling=!travel.Ground;
        panel.Squash=travel.Squash;
        if(Math.Abs(Left-travel.PosX)>.49) Left=travel.PosX;
        if(Math.Abs(Top-travel.PosY)>.49) Top=travel.PosY;
    }
}

