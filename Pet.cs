using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView : FrameworkElement
{
    internal readonly LiveKeys Keys = new LiveKeys();
    internal readonly Trails Trail = new Trails();
    internal bool PetOnly;
    internal bool Paused, Hotkey, Wheel, Mini, Locked, Merge=true;
    internal int Hover, Now;
    internal string PauseHint="Ctrl + Alt + F8",UnlockHint="Ctrl + Alt + F9";
    int tapped, foot, lastInput, rapid, wakeAt;
    bool bouncing, waking, started, heldNow;
    internal int Count=1;
    int Idle { get { return heldNow || !started ? 0 : Math.Max(0,unchecked(Now-lastInput)); } }
    internal bool Sleeping { get { return Paused || Idle>=60000; } }
    internal bool Frenzy { get { return rapid>=4 && unchecked(Now-tapped)<480; } }
    internal bool Wake { get { return waking && unchecked(Now-wakeAt)<620; } }
    // 闭眼快，睁眼稍慢。待机时也能看清一次完整眨眼。
    double Blink {
        get {
            if(Sleeping || Wake || Petting || mood!=WordMood.None)return 0;
            double t=(uint)Now%3620;
            if(t>=225)return 0;
            double p=Math.Min(1,Math.Min(t/76,(225-t)/122));
            return p*p*(3-2*p);
        }
    }
    internal bool JoinLetters=true;
    string shownLetters="";
    bool composing, hideCaption;
    string recentCommit;
    int imeTime, commitTime;
    bool TypingKey(bool selecting)
    {
        if(Keys.Visible[17] || Keys.Visible[18] || Keys.Visible[91])return false;
        foreach(int k in Keys.Order){
            if(!Keys.Visible[k] || LiveKeys.Mouse(k))continue;
            if(k==32 || k==13 || k>=48 && k<=57 || k>=96 && k<=105)return true;
            if(!selecting && (LiveKeys.Letter(k) || k==8 || k==27 || k==9 ||
                k>=33 && k<=40 || k>=186 && k<=192 || k==222))return true;
        }
        return false;
    }
    internal void Composition(bool active,string text,int time)
    {
        if(!active && text==null)Trail.BreakPhrase();
        if(!active && text==null && !composing)return;
        if(!composing){
            // The first physical key can arrive before the editor announces composition.
            Trail.Items.RemoveAll(b=>b.Letters && unchecked(time-b.Born)<250);
        }
        if(TypingKey(false)){
            hideCaption=true;
            shownLetters="";
            Trail.SetCurrent("",time);
        }
        composing=active;
        imeTime=time;
        // Some providers deliver the same composition notifications twice.
        if(text!=null && (text!=recentCommit || unchecked(time-commitTime)>=90)){
            recentCommit=text;
            commitTime=time;
            string phrase=Trail.AddChinese(text,time);
            if(WordEffects)RespondTo(phrase,text.Length,time);
        }
        Trail.InvalidateVisual();
        InvalidateVisual();
    }
    static bool SingleLetter(string s){return s.Length==1 && LiveKeys.Letter(s[0]);}
    int tenths;
    string WithCount(string s) { return Count>1 ? (s.Length==1?s.ToUpperInvariant():s)+" × "+Count :
        tenths>=5 && s.Length>0 ? s+"  "+(tenths/10.0).ToString("0.0",CultureInfo.InvariantCulture)+"s" : s; }
    internal PanelView()
    {
        MakeBoard();
        Keys.Strike=BoardTap;
        Keys.Tap = delegate(int time) {
            tenths=0;
            shownLetters="";
            hideCaption=composing?TypingKey(false):recentCommit!=null && unchecked(time-commitTime)<90 && TypingKey(true);
            bool mouse;
            string title=Caption(out mouse);
            CheckShortcut(time);
            bool plain=!Game && SingleLetter(title);
            if(plain) title=title.ToLowerInvariant();
            WakeUp(time);
            missed=swatting=false; nextTwitch=0;
            if(!mouse && !feedingNow)patted=false;
            int gap=unchecked(time-tapped);
            rapid=(started && gap>=0 && gap<=240)?rapid+1:1;
            Count=1;
            if(gap>=0 && Trail.Items.Count!=0)
            {
                var previous=Trail.Items[0];
                if(Merge && gap<=700 && previous.Value==title && unchecked(time-previous.Born)<=700)
                {
                    Count=previous.Count+1;
                    Trail.Items.RemoveAt(0);
                }
                else if(plain && JoinLetters && gap<=500 && previous.Letters &&
                    previous.Value.Length*previous.Count<12 && unchecked(time-previous.Born)<=500)
                {
                    string prefix=previous.Count==1?previous.Value:new string(previous.Value[0],previous.Count);
                    title=prefix+title;
                    Trail.Items.RemoveAt(0);
                }
            }
            if(plain)shownLetters=title;
            tapped=lastInput=time; started=true;
            Stats.Best=Math.Max(Stats.Best,Count);
            if(Effects && (Count==10 || Count==30 || Count==50 || Count==100))
            { Tier=Count; Milestone=time; }
            foot=title=="鼠标左键"?0:title=="鼠标右键"?1:foot^1;
            bouncing=true;
            Trail.SetCurrent(WithCount(title),time); Trail.IsMouse=mouse;
            Trail.CurrentCount=Count; Trail.Pulse=time;
            Trail.InvalidateVisual();
        };
        Keys.Float = delegate(int time) {
            bool mouse;
            string value = Caption(out mouse);
            if (value.Length > 0) Trail.Add(tenths>=5?WithCount(value):value, mouse, time,Count,shownLetters.Length>0 && tenths<5);
            tenths=0;
            shownLetters="";
            Count=1;
        };
    }
    internal void Clear()
    {
        Keys.Clear(); Trail.Clear();
        egg=Egg.None;copiedAt=null;mainPressed=false;streak=0;
        EndTogether();offered=false;
        composing=hideCaption=false;
        mood=WordMood.None;
        recentCommit=null;
        tenths=0;
        shownLetters="";
        bouncing = waking = started = heldNow = false;
        rapid=0; Count=1;
        ResetLife();
        ClearBoard();
        InvalidateVisual();
    }
    internal void Animate(int now, bool changed)
    {
        int old=Now, before=Idle;
        bool wasFast=Frenzy, wasWake=Wake;
        Now = now;
        if(mood!=WordMood.None){
            if(unchecked(now-moodAt)>=1550)mood=WordMood.None;
            if(old/25!=now/25 || mood==WordMood.None)InvalidateVisual();
        }
        if(recentCommit!=null && unchecked(now-commitTime)>=90)recentCommit=null;
        if(composing && unchecked(now-imeTime)>3000)composing=false;
        StepShortcut(old);
        UpdateCompanion(old);
        if(Board)BoardStep(now);
        else if(feedingNow){if(unchecked(now-feeding)>1450)feedingNow=false;InvalidateVisual();}
        if(!started){ started=true; lastInput=now; }
        if(Keys.StillHeld && Count==1 && shownLetters.Length<=1 && !Trail.IsMouse && Trail.Current.Length>0){
            int elapsed=unchecked(now-tapped)/100;
            if(elapsed>=5 && elapsed!=tenths){tenths=elapsed;changed=true;}
        }
        if(changed)
        {
            bool mouse;
            string caption=Caption(out mouse);
            heldNow=caption.Length>0;
            Trail.SetCurrent(WithCount(caption),now);
            Trail.CurrentCount=Count;
            Trail.IsMouse=mouse;
            lastInput=now;
            Trail.InvalidateVisual();
        }
        Trail.Tick(now);
        UpdateLife(old);
        if (changed || (!Board && (AnimatingPet || bouncing || wasFast || wasWake || Wake || Frenzy ||
            (Idle>=10000 && old/55!=now/55) || before/10000!=Idle/10000 ||
            (uint)old % 3620 < 225 || (uint)now % 3620 < 225)))
            InvalidateVisual();
        if (bouncing && unchecked(now-tapped) > 300) bouncing = false;
        if(!Wake) waking=false;
        if(unchecked(now-tapped)>520) rapid=0;
    }
    string Caption(out bool mouse)
    {
        if(hideCaption){mouse=false;return "";}
        if(shownLetters.Length!=0){mouse=false;return shownLetters;}
        var parts = new List<string>();
        mouse = false;
        foreach (int code in Keys.Order)
        {
            if(Game && code==65 && Keys.Game) foreach(int key in Keys.Chord)parts.Add(Keys.Label[key]);
            if(Game && Keys.Game && LiveKeys.Letter(code))continue;
            if (Keys.Visible[code]) { mouse |= LiveKeys.Mouse(code); parts.Add(Keys.Label[code]); }
        }
        return String.Join(" + ", parts);
    }
    internal static Brush Ink(string hex)
    {
        var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
        b.Freeze(); return b;
    }
    static readonly Brush cocoa = Ink("513334"), edge = Ink("72433D"), cream = Ink("FFF6E6"),
        peach = Ink("FFD8B9"), paper = Ink("FFFEF6"), pink = Ink("FFA4A4"), rose = Ink("E97479"),
        orange = Ink("FFB35B"), brown = Ink("775350"), gold = Ink("FFCF55"), dark = Ink("392633"),
        mint = Ink("5FC5AE"), mute = Ink("91645F"), well = Ink("F8E6D6"), lace = Ink("ECC2A7"),
        white = Brushes.White, shadow = Ink("30533332"), lilac = Ink("DACBFF"), blue = Ink("BEEFE3"),
        blush = Ink("FFDBDE"), vanilla = Ink("FFE697");
    static readonly Typeface medium = new Typeface(new FontFamily("Microsoft YaHei UI"),
        FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
    static readonly Typeface regular = new Typeface("Microsoft YaHei UI");
    static readonly Dictionary<string, Geometry> shapes = new Dictionary<string, Geometry>();
    static Geometry Shape(string path)
    {
        Geometry g;
        if (!shapes.TryGetValue(path,out g)) { g = Geometry.Parse(path); g.Freeze(); shapes[path] = g; }
        return g;
    }
    static Pen Outline(Brush brush, double size)
    {
        if (brush == null) return null;
        var p = new Pen(brush,size) { StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round };
        p.Freeze(); return p;
    }
    static void Path(DrawingContext d, string path, Brush fill, Brush border=null, double size=2)
    {
        d.DrawGeometry(fill,Outline(border,size),Shape(path));
    }
    static void Box(DrawingContext d, Brush color, double x, double y, double w, double h, double radius, Brush border=null, double size=2)
    {
        d.DrawRoundedRectangle(color,Outline(border,size),new Rect(x,y,w,h),radius,radius);
    }
    static void Oval(DrawingContext d, Brush color, double x, double y, double rx, double ry, Brush border=null, double size=2)
    {
        d.DrawEllipse(color,Outline(border,size),new Point(x,y),rx,ry);
    }
    static void At(DrawingContext d,double x,double y,double scale=1)
    {
        d.PushTransform(new MatrixTransform(scale,0,0,scale,x,y));
    }
    static void Label(DrawingContext d, FrameworkElement host,string value,double x,double y,double size,Brush color,double width,bool bold=true)
    {
        var t = new FormattedText(value,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,bold ? medium : regular,size,color,VisualTreeHelper.GetDpi(host).PixelsPerDip);
        At(d,x,y,Math.Min(1,width/Math.Max(1,t.Width)));
        d.DrawText(t,new Point(-t.Width/2,-t.Height/2));
        d.Pop();
    }
    static void Paw(DrawingContext d,double x,double y,double scale,Brush color)
    {
        At(d,x,y,scale);
        Path(d,"M -6 3 Q 0 -6 6 3 C 11 11 3 9 0 8 C -3 9 -11 11 -6 3 Z",color);
        Oval(d,color,-9,-1.5,2.5,3.3); Oval(d,color,9,-1.5,2.5,3.3);
        Oval(d,color,-3.4,-6,2.6,3.6); Oval(d,color,3.4,-6,2.6,3.6);
        d.Pop();
    }
    static void Star(DrawingContext d,double x,double y,double scale,Brush fill)
    {
        At(d,x,y,scale);
        Path(d,"M0 -10 Q1 -2 8 0 Q1 2 0 10 Q-1 2 -8 0 Q-1 -2 0 -10Z",fill,edge,1.6);
        d.Pop();
    }
    internal static void Cat(DrawingContext d, bool sleepy, bool happy, double gaze=0, bool surprised=false,
        int skin=0,int accessory=0,double gazeY=0,bool yawn=false,int expression=0,double blink=0,double left=0,double right=0)
    {
        if(skin==BorderCollie){
            CollieHead(d,sleepy,happy,gaze,gazeY,surprised,accessory,yawn,expression,blink,left,right);
            return;
        }
        RoundHead(d,skin,left,right);
        Eyes(d,skin,sleepy,happy,gaze,gazeY,surprised,expression,blink);
        Muzzle(d,skin,happy,surprised,yawn,expression);
        Dress(d,accessory);
    }
    static void RoundHead(DrawingContext d,int skin,double left,double right)
    {
        Geometry face=EarShape(skin==4,left,right);
        Brush fur=Fur(skin);
        d.DrawGeometry(fur,null,face);
        d.PushClip(face);
        if(skin==0){
        Path(d,"M-3 -5 H49 C47 12 45 27 36 33 Q27 40 0 41 Z",orange);
        Path(d,"M55 -2 H101 V43 Q73 43 67 32 Q61 22 55 -2Z",brown);
        }
        if(skin==1 || skin==3){
            Path(d,"M0 44 Q18 36 33 53 Q50 38 67 53 Q82 36 100 44 L100 88 H0 Z",paper);
            if(skin==1) Path(d,"M36 10 L39 22 M50 11 V25 M64 10 L61 22 M4 36 L14 38 M96 36 L86 38",null,tan,5);
            else { Oval(d,cream,30,33,6,3); Oval(d,cream,70,33,6,3); }
        }
        if(skin==2) { Oval(d,slate,50,55,14,11); Path(d,"M44 20 L50 27 L56 20",null,lilac,3); }
        d.PushTransform(new TranslateTransform(-left*4,left*4));
        if(skin==4)Path(d,"M30 24 C18 2 31 1 37 23 Z",pink);
        else Path(d,"M16 27 Q14 18 17 10 Q23 12 30 21Z",pink,edge,1.8);
        d.Pop();
        d.PushTransform(new TranslateTransform(right*4,right*4));
        if(skin==4)Path(d,"M63 23 C69 1 82 2 70 24 Z",pink);
        else Path(d,"M84 27 Q86 18 83 10 Q77 12 70 21Z",pink,cocoa,1.8);
        d.Pop();
        d.Pop();
        d.DrawGeometry(null,Outline(cocoa,3.2),face);
        Oval(d,pink,20,56,7.6,4.7); Oval(d,pink,80,56,7.6,4.7);
    }
    static void Eyes(DrawingContext d,int skin,bool sleepy,bool happy,double gaze,double gazeY,bool surprised,int expression,double blink)
    {
        foreach (int x in new[]{30,70})
        {
            At(d,x+gaze,46+gazeY,surprised?1.24:1);
            Brush eye=skin==2?vanilla:dark;
            if(expression==6)Heart(d,0,0,.78);
            else if(expression==7)Path(d,x<50?"M-5 -5 L5 0 L-5 4":"M5 -5 L-5 0 L5 4",null,eye,3.3);
            else if (sleepy || (blink>.86 && !happy && expression==0)) Path(d,"M-6 0 Q0 6 6 0",null,eye,3.4);
            else if(expression==3){Oval(d,dark,0,0,8,9);Star(d,0,0,1.02,gold);}
            else if (happy) Path(d,"M-6 2 Q0 -7 6 2",null,eye,3.6);
            else
            {
                bool closing=blink>0 && expression==0;
                if(closing)d.PushTransform(new ScaleTransform(1,1-.91*blink,0,1));
                if(skin==2) Oval(d,gold,0,0,7.4,9);
                Oval(d,dark,0,0,5.5,7);
                Oval(d,white,-1.5,-2.5,2,2); Oval(d,white,2,2,1,1);
                if(closing)d.Pop();
                if(expression==2){
                    Oval(d,blue,0,5,5,2.3);
                    Oval(d,iceKey,x<50?-4:4,10,2.8,4.1,cocoa,1);
                    Path(d,x<50?"M-7 -9 Q0 -9 5 -13":"M7 -9 Q0 -9 -5 -13",null,eye,2);
                }
                if(expression==1 || expression==5)Path(d,x<50?"M-6 -10 L6 -6":"M6 -10 L-6 -6",null,eye,2.5);
            }
            d.Pop();
        }
        if(expression==5)Path(d,"M89 16 Q75 37 89 37 Q103 37 89 16Z",iceKey,cocoa,2);
    }
    static void Muzzle(DrawingContext d,int skin,bool happy,bool surprised,bool yawn,int expression)
    {
        if(expression==7){
            Path(d,"M40 54 Q50 57 60 54 C58 71 42 71 40 54Z",dark,cocoa,1.8);
            Oval(d,rose,50,63,4.8,2.8);
        }
        else if(expression==2)Path(d,"M44 60 Q50 55 56 60",null,cocoa,2.3);
        else if(yawn) Oval(d,rose,50,60,6,8,cocoa,2);
        else if(surprised) Oval(d,pink,50,57,3,4,cocoa,1.8);
        else {
            if (happy) Path(d,"M44 56 Q50 69 56 56 L50 53Z",rose,cocoa,2);
            Path(d,"M42 54 Q45 60 50 53 Q55 60 58 54",null,cocoa,2.3);
        }
        if(skin==3) Oval(d,cocoa,50,50,5,3.7);
        else Path(d,"M47 50 Q50 48 53 50 Q50 55 47 50Z",skin==2?pink:cocoa,cocoa,1.3);
        if(skin<3) Path(d,"M12 51 L2 49 M12 57 L2 59 M88 51 L98 49 M88 57 L98 59",null,skin==2?slate:cocoa,2);
        if(skin==0) Path(d,"M37 23 Q35 26 32 27 M31 20 L27 23",null,edge,2.1);
    }
    void Mascot(DrawingContext d,double bounce)
    {
        double t=Idle/1000.0;
        double rest=RestDepth;
        double jump=WakeLift;
        double glance=!FollowPointer && t>=10 && t<30?Math.Sin(t*2.25)*3.2:LookX;
        double rush=Frenzy?Math.Sin(Now*.043):0;
        double breath=Breath;
        double lift=Wake?4*jump:4*bounce;
        if(Dressed)Jacket(d,66+glance*1.5,56+breath*.5,.9);
        At(d,17+glance*1.5+rush*1.7+Cuddle*6,7-lift+rest*14+breath+MoodBob+LookY+TrickBob,.96);
        d.PushTransform(new ScaleTransform(1,1-rest*.13));
        d.PushTransform(new RotateTransform(rest*5+glance*1.35+rush*4+MoodTilt+Cuddle*10+Puzzled*swatSide*10+TrickTilt,50,49));
        if(Skin==BorderCollie)ExpressCollie(d,Sleeping || Yawn,MoodHappy || Petting || (!Wake && bounce>.35 && !Frenzy),
            glance,LookY,Wake,Yawn,MoodFace,bouncing?0:Blink);
        else Cat(d,Sleeping || Yawn,MoodHappy || Petting || (!Wake && (bounce>.35 || Frenzy)),glance,Wake,Skin,Hat,LookY,Yawn,MoodFace,bouncing?0:Blink,Ear(-1),Ear(1));
        d.Pop(); d.Pop();
        d.Pop();
        Box(d,rose,19,83,94,26,8,cocoa,2.6);
        Box(d,blush,19,80,94,25,8,cocoa,2.4);
        for (int i=0;i<8;i++) Box(d,white,26+i*10.3,86,7.4,5,1.8,rose,.85);
        Box(d,paper,44,94,44,6,2.5,rose,1);
        if(Performing)TrickProps(d,66,82);
        for (int i=0;i<2;i++)
        {
            double shift = Frenzy?(i==0?rush:-rush)*8:(foot==i?6:-4)*bounce;
            if(Frenzy)
            {
                d.PushOpacity(.38);
                Box(d,paper,26+i*56,71-shift*.6,24,18,9,rose,1.8);
                d.Pop();
            }
            double reach=swatSide==(i==0?-1:1)?armLift:0;
            int side=i==0?-1:1;
            double five=HighFive(side);
            double x=38+i*56;
            var cover=CoverOffset(side,28,79);
            if(EggActive)cover+=ExtraPaw(side);
            At(d,x+(66+swatX-x)*reach+side*(14*five-12*HugDuck)+cover.X,
                79+shift+(swatY-26)*reach-29*five-7*HugDuck+cover.Y,1+.23*five+.22*Cover);
            if(Skin==BorderCollie)ColliePaw(d);
            else{
                Box(d,Skin==2?slate:paper,-12,-8,24,18,9,cocoa,2.4);
                if(reach<.5)Path(d,"M-4 9 L-4 6 M4 9 L4 6",null,edge,1.6);
            }
            Pads(d,Math.Max(reach,five));
            if(Effects)FiveSpark(d,five);
            d.Pop();
        }
        if(mood==WordMood.None && Puzzled==0 && !Performing && !EggActive)Star(d,Skin==BorderCollie?7:11,30-bounce*6,.78,gold);
        if(Sleeping && !Dream(d,66,132))
        {
            for(int i=0;i<3;i++)
            {
                double phase=(t*.6+i/3.0)%1;
                d.PushOpacity(Math.Sin(phase*Math.PI));
                Label(d,this,"Z",106+phase*18,39-30*phase,10+phase*8,edge,18);
                d.Pop();
            }
        }
        else if(Wake) {
            At(d,119,18,1+jump*.14);
            Box(d,gold,-8,-13,16,26,8,cocoa,1.5);
            Label(d,this,"!",0,0,18,cocoa,14);
            d.Pop();
        }
        else if(!Sleeping && !Performing && mood==WordMood.None && Puzzled==0)Star(d,118,19-bounce*4,.87,gold);
        if(Frenzy)
        {
            if(Effects) Fire(d);
            Path(d,"M9 58 L4 54 M10 67 L4 65 M121 58 L127 54 M120 67 L127 65",null,rose,3);
            Star(d,12,77-rush*3,.63,gold);
            Star(d,122,77+rush*3,.63,gold);
        }
        if (bounce>0) Star(d,130,8+4*bounce,.55*bounce,pink);
    }
    protected override void OnRender(DrawingContext d)
    {
        if(previewToy.HasValue){
            DrawPlay(d,previewToy.Value,Idle,new Point(Width/2,Height-24));
            return;
        }
        double bounce = bouncing ? Math.Sin(Math.PI*Math.Min(1,Math.Max(0,unchecked(Now-tapped)/285.0))) : 0;
        if(Board){ DrawBoard(d,bounce); DrawPreviewPointer(d); return; }
        if(Game){ DrawGame(d); if(feedingNow){At(d,0,0,.5);DrawSnack(d,66,82,0);d.Pop();}return; }
        if(Mini)
        {
            At(d,8,2);
            if(!Picked && !Falling) Oval(d,shadow,66,108,49,6);
            if(PetOnly || Picked || (Roam && (Falling || CanWalk || Idle>=30000 || Petting))) Body(d);
            else Mascot(d,bounce);
            Extras(d);
            DrawShortcut(d,66);
        if(feedingNow)DrawSnack(d,66,76,Math.Sin(Now*.021));
            d.Pop();
            if(Paused || Locked)
            {
                Box(d,Paused?blush:blue,99,91,46,22,11,cocoa,1.5);
                Label(d,this,Paused?"暂停":"锁定",122,102,12,cocoa,40);
            }
            return;
        }
        Box(d,shadow,7,33,359,86,26);
        Box(d,peach,6,29,359,86,26,cocoa,2.7);
        Box(d,cream,6,26,359,85,26,cocoa,2.7);
        Mascot(d,bounce);
        Extras(d);
        DrawShortcut(d,66);
        if(feedingNow)DrawSnack(d,66,76,Math.Sin(Now*.021));
        Paw(d,138,47,.78,rose);
        Label(d,this,Locked?"已锁定":"喵爪键显",184,47,14,cocoa,64);
        Oval(d,Paused ? pink : mint,225,47,4,4);
        Box(d,Hover==1?blush:well,256,34,62,26,13);
        if (Paused) Path(d,"M268 42 L276 47 L268 52 Z",edge);
        else { Box(d,edge,268,42,3,10,1.5); Box(d,edge,273,42,3,10,1.5); }
        Label(d,this,Paused?"继续":"暂停",296,47,12,edge,27);
        Oval(d,Hover==2?pink:well,338,47,13,13);
        Path(d,"M334 43 L342 51 M342 43 L334 51",null,edge,2);
        bool mouse;
        string current = Caption(out mouse);
        bool idle = Paused || current.Length==0;
        Box(d,idle ? paper : mouse ? blue : blush,126,65,224,36,15,idle ? lace : edge,1.45);
        if (!idle)
        {
            Label(d,this,WithCount(current),238,83,19+((Count>1)?bounce*3:0),cocoa,202);
        }
        else
        {
            string hint = Paused ? "暂停中，猫咪睡着啦" : Locked?UnlockHint+" 解锁":Sleeping?"呼噜呼噜…":"等你按键喵～";
            if (!Wheel && ShowMouse && !Paused) hint="滚轮暂不可用";
            if (Hover==1 && Hotkey) hint=PauseHint;
            Label(d,this,hint,238,83,14,mute,204,false);
        }
    }

    internal sealed class Trails : FrameworkElement
    {
        internal sealed class Bubble
        {
            internal int Born, Count;
            internal string Value;
            internal bool Letters,Chinese,Extended;
            internal double Rise, StartRise, X, StartWidth;
            internal Brush Fill;
            internal FormattedText Text;
            internal double WidthAt(int time)
            {
                double target=ClampTo(Text.Width+56,72,246);
                if(!Extended)return target;
                return StartWidth+(target-StartWidth)*Smooth(unchecked(time-Born)/175.0);
            }
        }
        internal readonly List<Bubble> Items = new List<Bubble>();
        int now, sequence;
        internal bool Mini, IsMouse, Effects=true,JoinChinese=true,Preview,Below;
        internal int MotionStyle;
        internal string Current="";
        internal int CurrentCount=1, Pulse, Lifetime=3300;
        internal double AnchorX=166;
        internal string Reminder;
        internal int Theme,FaceIndex,TextSize=18;
        static readonly Typeface[] Fonts={medium,new Typeface("Consolas Bold"),new Typeface("Segoe UI Semibold")};
        static readonly Brush[] Tints={null,blush,blue,lilac,vanilla};
        Brush Tint(Brush normal){return Tints[Theme]??normal;}
        int resized;
        double startWidth=68,endWidth=68;
        FormattedText live;
        string lastCount="";
        FormattedText MakeText(string title)
        {
            return new FormattedText(title,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,Fonts[FaceIndex],TextSize,cocoa,VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }
        double WidthAt(int t){return startWidth+(endWidth-startWidth)*Smooth(unchecked(t-resized)/145.0);}
        internal void SetCurrent(string value,int time)
        {
            if(Current==value)return;
            startWidth=Current.Length==0?68:WidthAt(time);
            lastCount=Current;
            Current=value;resized=time;
            live=value.Length==0?null:MakeText(value);
            endWidth=live==null?68:Math.Min(242,Math.Max(68,live.Width+38));
            if(live==null)lastCount="";
        }
        static readonly Brush[] palette = { blush,vanilla,lilac };
        internal void Clear() { Reminder=null; Items.Clear(); Current=lastCount="";live=null; CurrentCount=1; InvalidateVisual(); }
        internal void BreakPhrase()
        {
            if(Items.Count!=0)Items[0].Chinese=false;
        }
        internal string AddChinese(string text,int time)
        {
            if(JoinChinese && Items.Count!=0 && Items[0].Chinese){
                var last=Items[0];
                int gap=unchecked(time-last.Born);
                if(gap>=0 && gap<=1200 && gap<Lifetime &&
                    "。！？；.!?;".IndexOf(last.Value[last.Value.Length-1])<0 &&
                    new StringInfo(last.Value+text).LengthInTextElements<=10){
                    // Retain the same position and colour when a phrase grows.
                    last.StartWidth=last.WidthAt(time);
                    last.Extended=true;
                    last.Value+=text;
                    last.Text=MakeText(last.Value);
                    last.Born=time;
                    last.StartRise=last.Rise;
                    Tick(time);
                    return last.Value;
                }
            }
            // Keep long phrases legible and avoid splitting surrogate pairs.
            var phrase=new StringInfo(text);
            int length=phrase.LengthInTextElements;
            for(int i=0;i<length && i<60;i+=10){
                string line=phrase.SubstringByTextElements(i,Math.Min(10,length-i));
                Add(i==50 && length>60?line+"…":line,false,time);
                Items[0].Chinese=length<=10;
            }
            return text;
        }
        internal void Add(string value, bool mouse, int time, int count=1, bool letters=false)
        {
            if (Items.Count>=6) Items.RemoveAt(Items.Count-1);
            sequence=(sequence+1)%6;
            Items.Insert(0,new Bubble {
                Born=time, Value=value, Count=count, Letters=letters, X=(sequence%2==0 ? -1 : 1)*(9+sequence%3*5),
                Fill=Effects && count>=30?rainbow:Tint(count>=4?vanilla:mouse?blue:palette[sequence%3]),
                Text=MakeText(count>1?(value.Length==1?value.ToUpperInvariant():value)+" × "+count:value)
            });
            Tick(time);
        }
        static double Smooth(double t)
        {
            t=Math.Min(1,Math.Max(0,t));
            return t*t*(3-2*t);
        }
        // 爪印落在经过的位置，逐个淡出。用上升距离计算，避免为每帧创建粒子。
        static double PawDrift(Bubble item,double rise)
        {
            return item.X+Math.Sign(item.X)*24*Math.Sin(rise*.043);
        }
        void DrawPawTrail(DrawingContext d,Bubble item,double alpha)
        {
            double center=Preview?ActualWidth*.5:AnchorX;
            double bottom=ActualHeight-(Preview?106:Mini?70:22);
            for(int step=0;step<9;step++){
                double rise=step*23;
                double age=(item.Rise-rise-23)/88;
                if(age<=0 || age>=1)continue;
                int side=step%2==0?1:-1;
                double x=center+PawDrift(item,rise)+side*(Preview?64:12);
                double y=bottom-rise*(Preview?.24:1)+(Preview?12:0);
                if(Below)y=ActualHeight-y;
                d.PushOpacity(alpha*.82*Smooth(age/.16)*(1-Smooth(age)));
                At(d,ClampTo(x,12,ActualWidth-12),y,Preview?.55:.72);
                d.PushTransform(new RotateTransform(side*17));
                Paw(d,0,0,1,side>0?rose:InkTeal);
                d.Pop();d.Pop();d.Pop();
            }
        }
        static readonly Brush InkTeal=Ink("36AE9B");
        double FlightLimit {
            get {
                if(Preview || double.IsNaN(Height))return 211.4;
                return ClampTo(Height-(Mini?98:50),2,211.4);
            }
        }
        internal void Tick(int time)
        {
            int prev=now;
            now=time;
            if (Items.Count==0)
            {
                if(Mini && Current.Length!=0 && (unchecked(prev-Pulse)<320 || unchecked(prev-resized)<165)) InvalidateVisual();
                return;
            }
            double floor=0,limit=FlightLimit;
            for (int i=0; i<Items.Count; i++)
            {
                Bubble item=Items[i];
                int age=unchecked(time-item.Born);
                double path=age*191.4/Lifetime+20*Smooth(age/290.0);
                double origin=Math.Min(limit,item.StartRise);
                item.Rise=Math.Max(floor,origin+path*(limit-origin)/211.4);
                if (age>=Lifetime || item.Rise>=limit+30)
                {
                    Items.RemoveRange(i,Items.Count-i);
                    break;
                }
                floor=item.Rise+46*Smooth(age/74.0);
            }
            InvalidateVisual();
        }
        void DrawReminder(DrawingContext d)
        {
            if(!string.IsNullOrEmpty(Reminder) && ActualWidth>=120){
                double card=Math.Min(266,ActualWidth-12);
                double cx=ClampTo(AnchorX,card/2+4,ActualWidth-card/2-4);
                double offset=Mini?Math.Min(86,ActualHeight-26):26;
                double cy=Below?offset:ActualHeight-offset;
                Box(d,shadow,cx-card/2,cy-17,card,42,17);
                Box(d,cream,cx-card/2,cy-21,card,42,17,cocoa,1.8);
                Paw(d,cx-card/2+23,cy,.85,rose);
                Label(d,this,Reminder,cx+14,cy,16,cocoa,card-54);
            }
        }
        protected override void OnRender(DrawingContext d)
        {
            if(MotionStyle==4 && Effects)
                foreach(var item in Items)DrawPawTrail(d,item,1-Smooth((item.Rise-166)/46));
            for (int i=Items.Count-1;i>=0;i--)
            {
                var item=Items[i];
                int age=unchecked(now-item.Born);
                double fade=Math.Max(Smooth((age/(double)Lifetime-.43)/.57),Smooth((item.Rise-FlightLimit+5)/32));
                double alpha=(item.Extended?1:Smooth((age-45)/100.0))*(1-fade);
                if (alpha<=.001) continue;
                double w=item.WidthAt(now);
                double progress=Unit(age/(double)Lifetime);
                double offset=item.X+5*Math.Sin(item.Rise*.046);
                if(MotionStyle==2)offset=Math.Sign(item.X)*(10+88*Smooth(progress)) + 10*Math.Sin(8*progress);
                if(MotionStyle==4)offset=PawDrift(item,item.Rise);
                if(Preview && Items.Count>1)offset=Math.Sign(item.X)*Math.Max(62,Math.Abs(offset));
                double x=ClampTo((Preview?ActualWidth*.5:AnchorX)+offset,w/2+8,ActualWidth-w/2-15);
                double y=Preview?ActualHeight-106-item.Rise*.24:ActualHeight-(Mini?70:22)-item.Rise;
                double scale=((item.Extended?1:.72+.28*Smooth(age/160.0))+.05*Math.Sin(Math.PI*Smooth(age/290.0)))*(1-.32*fade);
                if(MotionStyle==1){
                    double hop=Math.Abs(Math.Sin(age*.009))*Math.Exp(-age/720.0);
                    y-=(Preview?11:Math.Min(26,Math.Max(0,FlightLimit-item.Rise)))*hop;
                    scale+=.09*hop;
                }
                if(Below)y=ActualHeight-y;
                if(MotionStyle==3)scale*=1+.14*Math.Sin(Math.PI*Unit((progress-.38)/.32));
                if(MotionStyle==3 && Effects){
                    double burst=Unit((progress-.48)/.47);
                    if(burst>0 && burst<1){
                        d.PushOpacity(Math.Sin(burst*Math.PI));
                        for(int n=0;n<12;n++){
                            double angle=n*Math.PI/6+item.X;
                            double radius=(1-Math.Pow(1-burst,3))*(n%2==0?1:.74);
                            Star(d,x+Math.Cos(angle)*radius*(w/2+43),y+Math.Sin(angle)*radius*(Preview?27:54)+burst*burst*15,
                                .32+.46*(1-burst),n%3==0?gold:n%3==1?pink:mint);
                        }
                        d.Pop();
                    }
                }
                d.PushOpacity(alpha);
                At(d,x,y,scale);
                Box(d,shadow,-w/2+1,-14,w,35,17.5);
                Box(d,item.Fill,-w/2,-17,w,35,17.5,cocoa,2);
                Paw(d,-w/2+19,0,.7,edge);
                At(d,11,0,Math.Min(1,(w-44)/item.Text.Width));
                d.DrawText(item.Text,new Point(-item.Text.Width/2,-item.Text.Height/2));
                d.Pop();
                Star(d,w/2+5,-10,.62,gold);
                if(Effects && MotionStyle!=3 && MotionStyle!=4 && fade>.12)
                {
                    double spread=(fade-.12)*35;
                    Star(d,-w*.45-spread,-7-spread*.36,.72,blush);
                    Star(d,w*.45+spread,7+spread*.52,.8,vanilla);
                    Star(d,0,-21-spread*.5,.52,blue);
                }
                d.Pop();
                d.Pop();
            }
            DrawReminder(d);
            if (!Mini || Current.Length==0) return;
            double pulse=Math.Sin(Math.PI*Smooth(unchecked(now-Pulse)/270.0));
            double width=WidthAt(now);
            double edgeSpace=(width/2+12)*1.12;
            bool badge=CurrentCount>=3 && width<=180;
            double badgeSpace=badge ? 46 : 0;
            double center=Math.Max(edgeSpace,Math.Min(ActualWidth-edgeSpace-badgeSpace,AnchorX));
            At(d,center,Below?25:ActualHeight-25,1+pulse*(CurrentCount>1?.115:.055));
            Box(d,shadow,-width/2,-15,width,37,18);
            Box(d,Effects && CurrentCount>=30?rainbow:Tint(CurrentCount>=4?vanilla:IsMouse?blue:blush),-width/2,-19,width,38,18,cocoa,2.4);
            double roll=Smooth(unchecked(now-resized)/125.0);
            if(CurrentCount>1 && lastCount.Length>0 && roll<1){
                d.PushClip(new RectangleGeometry(new Rect(-width/2+8,-15,width-16,30)));
                Label(d,this,lastCount,0,-30*roll,TextSize,cocoa,width-20);
                Label(d,this,Current,0,30*(1-roll),TextSize,cocoa,width-20);
                d.Pop();
            } else if(live!=null){
                At(d,0,-pulse*1.4,Math.Min(1,(width-18)/live.Width));
                d.DrawText(live,new Point(-live.Width/2,-live.Height/2));d.Pop();
            }
            Star(d,-width/2-4,-9,.8,gold);
            if(badge)
            {
                At(d,Math.Min(width/2+25,(ActualWidth-center)/1.12-31),-10);
                d.PushTransform(new RotateTransform(-9));
                Box(d,rose,-28,-10,56,20,9,cocoa,1.4);
                Label(d,this,"COMBO",0,0,11,white,47);
                d.Pop(); d.Pop();
            }
            d.Pop();
        }
    }
}

