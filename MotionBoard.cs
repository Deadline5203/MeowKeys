using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView
{
    internal int Light=1, Bright=72, Tempo=100, Finish;
    internal bool Eco=true;
    internal readonly Care Buddy=new Care();
    static readonly Brush[] shells={rim,Ink("61CFBF"),Ink("A797EB"),Ink("B0C9FF")};
    static readonly Brush[] linings={lip,Ink("B7EFE0"),Ink("DCD0FF"),Ink("D8E6FF")};
    static readonly Brush[] trays={blush,Ink("E4FFF4"),Ink("F2EAFF"),Ink("E6EEFF")};
    Brush Shell {get{return shells[Finish];}}
    Brush Lining {get{return linings[Finish];}}
    Brush TrayFill {get{return trays[Finish];}}
    internal void SetLayout(int kind,int finish)
    {
        if(LayoutKind==kind && Finish==finish)return;
        LayoutKind=kind; Finish=finish;
        cutX=kind==1?101:kind==2?156:kind==3?347:0;
        cutY=kind==2?27:kind==3?43:0;
        Center=278-cutX*.5;
        for(int i=0;i<2;i++)Mitts[i].Home=new Point(Center+(i==0?-45:45),96);
        Caps.Clear();capMap.Clear();boardBase=null;
        ClearBoard();MakeBoard();
    }
    sealed class Ring
    {
        internal Point Origin;
        internal int Start;
    }
    readonly List<Ring> waves=new List<Ring>();
    static readonly Brush[] neon={Ink("FF618E"),Ink("FF995B"),Ink("FFE351"),Ink("5CDF91"),Ink("3CDAF3"),Ink("709BFF"),Ink("BA78FF"),Ink("FC7ADC")};
    readonly Random idleRandom=new Random();
    internal int Reaction, FaceUntil, LastStroke;
    int eraseHits,mouseHits,pace,animTick,lastAction,nextAction,poseStart,pose,poseLength,feeding;
    double lean,leanSpeed,heat,pupilX,pupilY;
    double lickPose,stretchPose,tiltPose;
    bool firstStroke=true, feedingNow;
    internal bool ActiveFace {get{return Reaction!=0 && unchecked(Now-FaceUntil)<0;}}
    internal void Snack(int t){feeding=t;feedingNow=true;Pat(t);}
    internal void CancelBoardFX()
    {
        waves.Clear();firstStroke=true;eraseHits=mouseHits=pace=Reaction=0;
        nextAction=pose=animTick=0; lean=leanSpeed=heat=pupilX=pupilY=0;feedingNow=false;
        lickPose=stretchPose=tiltPose=0;
    }
    void PerformStrike(int code,int time)
    {
        int k=SideCode(code);
        int gap=firstStroke?9999:Math.Max(0,unchecked(time-LastStroke));
        firstStroke=false;LastStroke=time;
        eraseHits=k==8?(gap<560?eraseHits+1:1):0;
        mouseHits=k==1||k==2?(gap<430?mouseHits+1:1):0;
        pace=gap<220?Math.Min(10,pace+1):1;
        heat=Math.Min(1,heat+.19);
        React(eraseHits>=2?2:mouseHits>=3?3:k==13||k==108?4:pace>=7?5:pace>=4?1:0,time);
        pose=nextAction=0;lastAction=time;
        Cap c;Point target;
        bool mouse=LiveKeys.Mouse(code);
        if(capMap.TryGetValue(k,out c))target=c.Target;
        else if(mouse)target=new Point((k==1?575:k==2?599:k==5||k==6?559:587)-cutX,(k==5?207:k==6?195:166)-cutY);
        else return;
        pressedAt[k]=time;lit[k]=true;
        if(Light==1 && Bright>0){
            if(waves.Count>=5)waves.RemoveAt(0);
            waves.Add(new Ring{Origin=target,Start=time});
        }
        // A repeat can arrive before the first tap has finished returning.
        // Reuse the same paw instead of treating it as a second held key.
        bool repeat=false;
        foreach(var m in Mitts)if(m.Busy && m.Code==k){
            m.Reach(k,time,k==32?m.To:target);repeat=true;
        }
        if(repeat)return;
        bool l=Mitts[0].Busy && BoardHeld(Mitts[0].Code);
        bool r=Mitts[1].Busy && BoardHeld(Mitts[1].Code);
        if(k==32 && !l && !r){
            Mitts[0].Reach(k,time,target-new Vector(28,0));
            Mitts[1].Reach(k,time,target+new Vector(28,0));return;
        }
        // With two simultaneous targets the leftmost one always goes to the left paw.
        if(mouse && r && LiveKeys.Mouse(Mitts[1].Code)){Mitts[1].Reach(k,time,target);return;}
        if(l!=r){
            var held=l?Mitts[0]:Mitts[1];
            int keep=held.To.X<=target.X?0:1;
            if(held!=Mitts[keep])Mitts[keep].Reach(held.Code,time,held.To);
            Mitts[1-keep].Reach(k,time,target);
            return;
        }
        int hand=mouse?1:target.X<Center?0:1;
        if(!mouse && !l && !r){
            double a=(target-Mitts[0].Pos).Length,b=(target-Mitts[1].Pos).Length;
            if(target.X>=Mitts[0].Pos.X && target.X<=Mitts[1].Pos.X)
                hand=(a+(Mitts[0].Busy?42:0)<b+(Mitts[1].Busy?42:0))?0:1;
        }
        if(l && r && !mouse) hand=target.X<(Mitts[0].To.X+Mitts[1].To.X)*.5?0:1;
        Mitts[hand].Reach(k,time,target);
    }
    void React(int value,int now)
    {
        Reaction=value;
        FaceUntil=unchecked(now+(value==4?520:value==2?900:620));
    }
    static double Unit(double x){return Math.Min(1,Math.Max(0,x));}
    static double ClampTo(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    double WavePhase(Ring w,int time){return Math.Max(0,unchecked(time-w.Start))*(Tempo/100.0);}
    internal void AdvanceBoard(int now,bool moving)
    {
        int dt=animTick==0?16:Math.Max(0,Math.Min(85,unchecked(now-animTick)));animTick=now;
        for(int i=waves.Count-1;i>=0;i--)if(WavePhase(waves[i],now)>890)waves.RemoveAt(i);
        if(feedingNow && unchecked(now-feeding)>1450)feedingNow=false;
        if(!ActiveFace)Reaction=0;
        if(heldNow || Petting || swatting || missed || Performing || ask>0){pose=nextAction=0;}
        if(chin>0 || Scratch>0 || PlayingTogether)pose=0;
        if(nextAction==0)nextAction=idleRandom.Next(6000,11800);
        if(!PlayingTogether && !PlayingAway && chin==0 && ask==0 && Scratch==0 && Idle>=nextAction && Idle<55000 && !Sleeping && !Petting && !heldNow && !swatting && !missed){
            int prior=pose;
            if(Morning && nextAction==5550)pose=2;
            else do {pose=idleRandom.Next(1,5);}while(prior==pose);
            poseLength=pose==1?1940:pose==2?2260:pose==3?1120:1640;
            poseStart=now;nextAction=Idle+poseLength+idleRandom.Next(4900,10300);
        }
        // 姿势被按键打断时，保留上一帧的位置，逐渐让位给落爪动作。
        double wave=PoseWave;
        double blend=1-Math.Exp(-dt/66.0);
        lickPose+=((pose==1?wave:0)-lickPose)*blend;
        stretchPose+=((pose==2?wave:WakeLift)-stretchPose)*blend;
        tiltPose+=((pose==4?wave:0)-tiltPose)*blend;
        double aim=0;int hands=0;
        foreach(var m in Mitts)if(m.Busy){aim+=m.Pos.X;hands++;}
        double scale=DeckScale;
        double goal=hands==0?LookX*1.5:(aim/hands-Center)*scale*.67;
        if(ask>0)goal+=(askX-goal)*ask;
        if(PlayingTogether)goal=Together==PlayKind.Tug?-pull*.14:0;
        goal=ClampTo(goal,-Math.Max(0,BoardCenter-66),Math.Max(0,BoardWidth-BoardCenter-72));
        double old=lean;
        // 临界阻尼回正，换向时保留当前速度。按秒计算，避免帧率改变手感。
        double seconds=dt*.001;
        double rate=hands==0?16:31;
        double decay=Math.Exp(-rate*seconds);
        double impulse=leanSpeed+rate*(lean-goal);
        lean=goal+(lean-goal+impulse*seconds)*decay;
        leanSpeed=(leanSpeed-rate*impulse*seconds)*decay;
        heat=Math.Max(0,heat-dt*.00054);
        double look=hands==0?LookX:ClampTo((aim/hands-Center)*.055,-3.6,3.6);
        pupilX+=(look-pupilX)*(1-Math.Exp(-dt/65.0));
        pupilY+=((hands==0?LookY:2.3)-pupilY)*(1-Math.Exp(-dt/70.0));
        bool following=hands==0 && !Sleeping && Math.Abs(pupilX-look)+Math.Abs(pupilY-LookY)>.12;
        bool active=moving || following || Math.Abs(old-lean)>.05 || ActiveFace || PoseActive || feedingNow || Petting || Blink>0 || AnimatingPet ||
            lickPose+stretchPose+tiltPose>.01;
        int period=active?15:(waves.Count>0 || Light>=2 && Bright>0 && !Sleeping)?(Eco?33:20):Sleeping?130:Eco?72:42;
        if(unchecked(now-lastAction)>=period || unchecked(now-lastAction)<0 || lastAction==0){
            lastAction=now;InvalidateVisual();
        }
    }
    bool PoseActive {get{return pose!=0 && unchecked(Now-poseStart)<poseLength && !Paused;}}
    double PoseWave {get{return PoseActive?Math.Sin(Math.PI*Unit(unchecked(Now-poseStart)/(double)poseLength)):0;}}
    void ColorBoard(DrawingContext d)
    {
        if(Paused || Light==0 || Bright==0 || (Light==1 && waves.Count==0))return;
        double t=((uint)Now%1000000)*Tempo*.00001;
        foreach(var c in Caps){
            if(lit[c.Code])continue;
            var r=c.Area;
            double x=r.X+r.Width*.5,y=r.Y+r.Height*.5;
            double a=0,hue=0;
            if(Light==1){
                foreach(var w in waves){
                    double age=WavePhase(w,Now);
                    double distance=(new Point(x,y)-w.Origin).Length;
                    double spread=Math.Abs(distance-age*.79);
                    double power=Unit(1-spread/75)*Unit((890-age)/420);
                    if(power>a){a=power;hue=distance/88+age/206;}
                }
            }else if(Light==2){a=.72;hue=x/83+y/166+t*1.7;}
            else if(Light==3){a=.42+.33*Math.Sin(t*1.86);hue=4+1.8*Math.Sin(t*.86);}
            else {double f=Math.Sin(t*9+x*.1+y*.02);a=(.23+.72*heat)*(.84+.16*f);hue=2-1.9*heat+.44*f;}
            a*=Bright*.0093;
            if(a<.035)continue;
            Brush col=neon[((int)Math.Floor(hue)+8)%8];
            d.PushOpacity(a);
            Box(d,col,r.X-1,r.Y-.5,r.Width+2,r.Height+2.5,4.5);
            d.Pop();
            if(a>.17)d.DrawDrawing(c.Legend);
        }
    }
    void Arm(DrawingContext d,Point shoulder,Point paw,int side,bool busy)
    {
        var span=paw-shoulder;
        if(span.Length<9)return;
        if(Skin==BorderCollie){
            CollieArm(d,shoulder,span,side,Dressed);
            return;
        }
        var elbow=shoulder+span*.46+new Vector(side*Math.Min(17,span.Length*.18),-Math.Min(26,span.Length*.14));
        var g=new StreamGeometry();
        using(var p=g.Open()){
            p.BeginFigure(shoulder,false,false);p.QuadraticBezierTo(elbow,paw,true,true);
        }
        g.Freeze();
        double thick=busy?16.8:18;
        d.DrawGeometry(null,Outline(cocoa,thick+3),g);
        d.DrawGeometry(null,Outline(Fur(Skin),thick),g);
        if(span.Length>42){
            var stripe=shoulder+.18*span+.3*(elbow-shoulder-span*.46);
            Oval(d,Skin==0?(side>0?brown:orange):Fur(Skin),stripe.X,stripe.Y,thick*.4,thick*.4);
        }
    }
    void DrawDeck(DrawingContext d)
    {
        if(boardBase==null || Math.Abs(baseDpi-VisualTreeHelper.GetDpi(this).PixelsPerDip)>.001)CacheDeck();
        d.DrawDrawing(boardBase);ColorBoard(d);
        d.PushTransform(new TranslateTransform(-cutX,-cutY));DrawDevice(d);d.Pop();
    }
    void DrawBoard(DrawingContext d,double bounce)
    {
        if(PlayingAway || Lounging){
            At(d,0,92*(1-DeckScale),DeckScale);
            DrawDeck(d);
            d.Pop();
            if(Lounging){
                DrawLounge(d);
                DrawBoardStatus(d);
            }
            return;
        }
        double drift=lean;
        bool groom=lickPose>.15;
        double stretch=stretchPose;
        double tilt=tiltPose*11+Cuddle*11+Puzzled*swatSide*12;
        int face=mood!=WordMood.None?MoodFace:ActiveFace?Reaction:0;
        bool feed=feedingNow && !Paused;
        double eat=feed?Math.Sin(unchecked(Now-feeding)*.021):0;
        double nod=Breath+(face==4?Math.Sin(Unit(unchecked(Now-LastStroke)/520.0)*Math.PI)*6:0);
        double skullX=BoardCenter+drift+Cuddle*7;
        double sway=ClampTo(drift*.11,-11,11)+tilt-lickPose*10+MoodTilt+pupilX*.9+TrickTilt-10*chin;
        sway+=PlayTilt;
        double bob=11+4*bounce+nod+RestDepth*15-stretch*4+eat*2+MoodBob+pupilY*.8+TrickBob+ChinDrop;
        double listen=Listening;
        double scratch=Scratch;
        sway+=scratch*10+ScratchBeat*2.6;
        bob+=scratch*5+ScratchBeat*1.4;
        sway+=listen*6-ask*7;
        bob-=listen*6;
        bob+=(18+askY+nod*.35-bob)*ask;
        if(!Paused && Skin!=4){
            double tailSpace=BoardWidth-skullX;
            bool flip=LayoutKind==3 && BoardCenter>=111;
            At(d,skullX,95);
            double tailScale=Math.Min(1,(flip?skullX:tailSpace)/118.0);
            d.PushTransform(new ScaleTransform(flip?-tailScale:tailScale,tailScale));
            At(d,39,0);
            Tail(d,heat);
            d.Pop();d.Pop();d.Pop();
        }
        if(Skin!=BorderCollie)Oval(d,Fur(Skin),skullX,94,48+RestDepth*3,25-Breath,cocoa,2.6);
        if(Dressed)Jacket(d,skullX,61+Breath*.55+chin*6,1);
        if(Skin==BorderCollie)At(d,skullX-52,bob-3,1.04);
        else At(d,skullX-56,bob,1.12);
        d.PushTransform(new RotateTransform(sway,50,64));
        bool wink=pose==3 && PoseWave>.6;
        bool sleepy=Sleeping || Yawn || (pose==2 && stretch>.25) || wink;
        bool happy=MoodHappy || feed || groom || Petting || face==4 || (face==0 && bounce>.4) || scratch>.54;
        if(Skin==BorderCollie)ExpressCollie(d,sleepy,happy,pupilX,pupilY,Wake,Yawn,face,Blink);
        else Cat(d,sleepy,happy,pupilX,Wake,Skin,Hat,pupilY,Yawn,face,Blink,Ear(-1),Ear(1));
        // 边牧笑脸本身就有舌头，舔爪和进食时不再叠画一层。
        if((groom || feed) && Skin!=BorderCollie)Oval(d,pink,50,64,4,4+Math.Sin(Now*.016)*2,cocoa,1.4);
        d.Pop();d.Pop();
        if(scratch>0)ScratchEar(d,skullX,scratch,ScratchBeat);
        if(Sleeping && !Paused && !Dream(d,skullX,BoardWidth)){
            double side=BoardWidth-skullX>98?1:-1;
            for(int i=0;i<3;i++){
                double p=((Idle-60000)*.0004+i/3.0)%1;
                d.PushOpacity(Math.Sin(p*Math.PI));
                Label(d,this,"Z",skullX+side*(55+22*p),58-42*p,11+p*8,edge,20);
                d.Pop();
            }
        }
        else if(mood!=WordMood.None)DrawMood(d,skullX,38+nod,68);
        else if(ask>.5 && Effects)Heart(d,skullX+45,29-10*ask,ask*.65);
        else if(!Sleeping && Effects && Puzzled==0 && !Performing && !EggActive && !PlayingTogether && chin<.5){
            if(skullX>79)Star(d,skullX-72,45+nod,.83,gold);
            if(BoardWidth-skullX>81)Star(d,skullX+74,27-nod,.72,face==3?pink:gold);
        }
        At(d,0,92*(1-DeckScale),DeckScale);
        DrawDeck(d);
        if(Performing){
            d.PushTransform(new ScaleTransform(1/DeckScale,1/DeckScale));
            TrickProps(d,skullX,92*DeckScale);
            d.Pop();
        }
        double body=Center+drift/DeckScale;
        Point[] tips=new Point[2];
        for(int i=0;i<2;i++){
            int side=i==0?-1:1; Mitt hand=Mitts[i];
            double follow=(1-hand.ReachAmount)*(drift/DeckScale+side*(32/DeckScale-45));
            double idle=1-hand.ReachAmount;
            double lick=i==0?lickPose*idle:0;
            double reach=stretch*idle;
            tips[i]=hand.Pos+new Vector(follow+side*reach*18+lick*32/DeckScale,reach*14-lick*15/DeckScale);
            double five=HighFive(side);
            tips[i]+=new Vector(side*(13*five-16*HugDuck),-39*five-12*HugDuck)/DeckScale;
            tips[i]+=(CoverOffset(side,32,92-2*DeckScale)+new Vector(-side*13,6)*chin*idle)/DeckScale;
            tips[i]+=ToyPaw(side)/DeckScale;
            if(EggActive)tips[i]+=ExtraPaw(side)*idle/DeckScale;
            if(side==swatSide && armLift>0){
                var target=new Point(Center+swatX/DeckScale,92+(swatY-25)/DeckScale);
                tips[i]+=(target-tips[i])*(armLift*idle);
            }
        }
        if(tips[0].X>tips[1].X){var tmp=tips[0];tips[0]=tips[1];tips[1]=tmp;}
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            Arm(d,new Point(body+side*31/DeckScale,92-4/DeckScale),tips[i]-new Vector(0,6),side,Mitts[i].Busy);
        }
        if(PlayingTogether){
            d.PushTransform(new MatrixTransform(1/DeckScale,0,0,1/DeckScale,0,-92*(1-DeckScale)/DeckScale));
            DrawTogether(d);
            d.Pop();
        }
        foreach(var c in Caps)if(lit[c.Code]){
            double a=Unit((180-unchecked(Now-pressedAt[c.Code]))/95.0);
            d.PushOpacity(a);DrawKey(d,c,true);d.Pop();
        }
        for(int i=0;i<2;i++){
            Mitt m=Mitts[i];
            var delta=tips[i]-m.Pos;
            At(d,delta.X,delta.Y);
            DrawMitt(d,m,i==0?-1:1);d.Pop();
        }
        d.Pop();
        At(d,skullX-66,0);Extras(d);d.Pop();
        DrawShortcut(d,skullX);
        if(feed)DrawSnack(d,skullX,bob+77,eat);
        DrawBoardStatus(d);
    }
    void DrawBoardStatus(DrawingContext d)
    {
        if(Paused || Locked){
            Box(d,Paused?blush:blue,8,57,60,24,12,cocoa,1.6);
            Label(d,this,Paused?"已暂停":"已锁定",38,69,12,cocoa,52);
        }
    }
}
