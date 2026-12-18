using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView
{
    // 陪伴动作共用桌宠的空闲时钟。鼠标只提供相对于脸部的位置。
    double hoverTime,ask,askX,askY;
    internal bool duckBed;
    bool planned,actionDemo;
    int firstOuting=9000,secondOuting=34000,listenAt=3800,scratchAt;
    int brushDirection,brushStart;
    double brushEdge;
    bool brushing;
    // 每段空闲只安排一次，预览保持固定时间。给趴下和第二次外出各留几百毫秒收爪。
    void PlanIdle()
    {
        if(actionDemo)return;
        if(Idle<1000){planned=false;return;}
        if(planned)return;
        planned=true;
        firstOuting=idleRandom.Next(8500,10100);
        secondOuting=idleRandom.Next(33300,35000);
        listenAt=idleRandom.Next(3380,4020);
        scratchAt=idleRandom.Next(Character==1?4:2)==0?idleRandom.Next(5960,6240):0;
        if(Character!=0)secondOuting=int.MaxValue;
        if(QuietHours){
            firstOuting=secondOuting=int.MaxValue;
            scratchAt=0;
        }else if(Morning){
            scratchAt=0;
            nextAction=5550;
        }
    }
    double Scratch {
        get {return scratchAt>0 && QuietMoment && ask==0?Interval(Idle-scratchAt,0,400,1570,430):0;}
    }
    double ScratchBeat {
        get {return Scratch*Math.Sin((Idle-scratchAt-380)*.021)*Interval(Idle-scratchAt,310,160,1450,180);}
    }
    // 以额头为区域，往返各走够一段距离才算一次。只保留本次转向点，不记录鼠标轨迹。
    void StrokeHead(double dx,double dy)
    {
        double y=dy+(Board?61-ChinDrop-15*RestDepth:53-14*RestDepth);
        if(Skin!=BorderCollie || !PlayWithPointer || Locked || Game || Roam || Sleeping || bowing ||
           PlayingAway || Picked || heldNow || Keys.StillHeld || Performing || feedingNow || Trail.Preview ||
           Math.Abs(dx)>49 || y<7 || y>46){
            brushing=false;return;
        }
        if(!brushing || unchecked(Now-brushStart)>1400){
            brushing=true;brushDirection=0;brushEdge=dx;brushStart=Now;return;
        }
        double travel=dx-brushEdge;
        if(brushDirection==0){
            if(Math.Abs(travel)<20)return;
            brushDirection=Math.Sign(travel);
        }else if(travel*brushDirection<=-20){
            if(unchecked(Now-brushStart)<140)return;
            Pat(Now);
            nearFace=true;
            brushDirection=-brushDirection;
            brushStart=Now;
            if(OnInteraction!=null)OnInteraction(Interaction.Pat);
        }else if(travel*brushDirection<=0)return;
        brushEdge=dx;
    }
    bool bowing;
    int bowAt,napAtWake;
    int BowAge { get { return Math.Max(0,unchecked(Now-bowAt)); } }
    bool DailyBoard { get { return Board && Skin==BorderCollie && !Paused && !Picked && !PlayingAway && !Game; } }
    bool Lounging { get { return DailyBoard && (Sleeping || bowing); } }
    internal bool AskingForPat { get { return DailyBoard && ask>.5; } }
    bool QuietMoment { get { return DailyBoard && !Sleeping && !bowing && !Performing &&
        !Petting && !feedingNow && !swatting && !missed && mood==WordMood.None && !heldNow; } }
    static double Interval(int age,int start,int rise,int fall,int fade)
    {
        return Ease((age-start)/(double)rise)*(1-Ease((age-fall)/(double)fade));
    }
    double Listening { get { return QuietMoment && ask==0?Interval(Idle-listenAt,0,240,1230,610):0; } }
    double Drowsy { get { return QuietMoment && ask==0 && chin>.8?
        Interval(GlanceAge,0,300,2940,360):0; } }
    int GlanceAge { get { return Idle-(Idle<47000?24100:50000); } }
    double Glance { get { return Interval(GlanceAge,840,230,1910,380); } }
    bool DailyMotion {
        get {
            if(!DailyBoard)return false;
            if(ask>0 || bowing || Listening>0 || Drowsy>0 || Scratch>0)return true;
            if(!Sleeping)return false;
            int t=(Idle-60000)%28000;
            return Idle<61600 || t>=11300 && t<=12900 || t>=23800 && t<=25400 || Kick(t)>0;
        }
    }
    void ResetDaily()
    {
        hoverTime=ask=askX=askY=0;
        bowing=brushing=planned=duckBed=false;
    }
    void RequestPat(double dx,double dy,double seconds)
    {
        // 先让原来的追指针动作收爪。指针停在嘴边才凑过去，经过时不触发。
        bool nearby=PlayWithPointer && !Locked && QuietMoment && Idle>=750 && Idle<57000 &&
            Math.Abs(dx)<49 && dy>=2 && dy<=34;
        hoverTime=nearby?hoverTime+seconds:0;
        double target=hoverTime>=(Character==2?.25:Character==1?.85:.55)?1:0;
        if(target==0 && ask==0)return;
        double k=1-Math.Exp(-seconds/.12);
        if(target>0){
            askX+=(ClampTo(dx+2,55-BoardCenter,BoardWidth-55-BoardCenter)-askX)*k;
            askY+=(ClampTo(dy-17,-11,5)-askY)*k;
        }
        ask+=(target-ask)*(1-Math.Exp(-seconds/(target>0?.19:.11)));
        if(ask<.005 && target==0)ask=0;
    }
    void StepDaily()
    {
        if(PlayingAway)return;
        if(heldNow || feedingNow || Paused || Picked || Skin!=BorderCollie){ResetDaily();return;}
        if(!Board)return;
        PlanIdle();
        if(Performing){hoverTime=ask=0;bowing=brushing=false;return;}
        if(!PlayWithPointer || Locked || Sleeping || Petting)hoverTime=ask=0;
        if(Sleeping && Night && !actionDemo)duckBed=true;
        if(bowing && BowAge>=2360)bowing=duckBed=false;
    }
    // 醒来先从仰卧翻回侧卧，再压低前胸、伸直前腿，最后把四肢收回键盘边。
    void WakeStretch(int time)
    {
        if(!DailyBoard || !Sleeping || feedingNow)return;
        napAtWake=Idle-60000;
        bowAt=time;
        bowing=true;
    }
    static double Kick(int t)
    {
        return Interval(t,15400,150,15560,360)+.76*Interval(t,16010,130,16140,330)
            +Interval(t,21100,170,21280,380);
    }
    // 后腿先屈膝抬起，再由脚腕带动脚尖轻蹭耳后。键盘前的两只爪子保持落地。
    static void ScratchEar(DrawingContext d,double x,double lift,double beat)
    {
        At(d,x,0);
        var heel=new Point(58+7*lift,110-42*lift+beat*3);
        var toe=new Point(36+12*lift+beat*3,116-66*lift+beat*7);
        var leg=new StreamGeometry();
        using(var g=leg.Open()){
            g.BeginFigure(new Point(36,97),false,false);
            g.QuadraticBezierTo(new Point(56,94),heel,true,true);
            g.QuadraticBezierTo(heel+new Vector(-1,-7*lift),toe,true,true);
        }
        leg.Freeze();
        d.DrawGeometry(null,Outline(collieLine,17),leg);
        d.DrawGeometry(null,Outline(collieCoat,13),leg);
        d.DrawLine(Outline(collieWhite,12),heel+(toe-heel)*.36,toe);
        At(d,45,109-19*lift);
        Path(d,"M-16 3 C-20 -17 -6 -26 7 -19 Q20 -14 15 1 L12 -2 Q12 10 -2 11Z",RunInk.Coat,collieLine,2);
        Path(d,"M-9 -8 Q-6 -21 6 -16 L1 -14 5 -13 Q-5 -13 -9 -8Z",collieLight);
        d.Pop();
        SleepFoot(d,toe,133-14*beat,0,.88);
        d.Pop();
    }
    static void SleepFoot(DrawingContext d,Point foot,double angle,double pads,double size)
    {
        At(d,foot.X,foot.Y,size);
        d.PushTransform(new RotateTransform(angle));
        ColliePaw(d);
        Pads(d,pads);
        d.Pop();d.Pop();
    }
    static void SleepHindLeg(DrawingContext d,int side,double roll,double push,double bow)
    {
        // 后膝向腹部折，飞节在后侧，蹬腿时先打开膝盖再伸脚尖。
        var knee=new Point(-9-3*roll,4-14*roll+9*bow);
        var ankle=new Point(8+side*3-9*roll+11*push,8-roll*(32+side*5)-9*push+14*bow);
        var toe=new Point(-17+side*5+roll*(6+side*5)+push*12+bow*16,
            10-roll*(46+side*5)-16*push+27*bow+side*1.5);
        var bone=new StreamGeometry();
        using(var g=bone.Open()){
            g.BeginFigure(knee,false,false);
            g.LineTo(ankle,true,true);
            g.LineTo(toe,true,true);
        }
        bone.Freeze();
        d.DrawGeometry(null,Outline(collieLine,17),bone);
        d.DrawGeometry(null,Outline(side>0?collieWhite:collieShade,13),bone);
        d.DrawLine(Outline(collieCoat,15),knee,ankle);
        d.DrawLine(Outline(collieCoat,13),ankle,ankle+(toe-ankle)*.28);
        At(d,-3,-1);
        d.PushTransform(new RotateTransform(roll*42-bow*24));
        Path(d,"M-14 -7 Q-4 -22 10 -12 Q20 -6 12 6 L11 3 Q6 15 -12 12 L-10 10 Q-22 7 -14 -7Z",
            side>0?RunInk.Coat:collieCoat,collieLine,1.7);
        Path(d,"M-14 3 Q-14 -11 1 -11 L-3 -9 L4 -9 Q-9 -7 -14 3Z",collieLight);
        d.Pop();d.Pop();
        SleepFoot(d,toe,-64+roll*62+side*13+push*14+bow*34,roll,.83);
    }
    void DrawLounge(DrawingContext d)
    {
        int nap=bowing?napAtWake:Idle-60000;
        int t=nap%28000, wake=bowing?BowAge:0;
        double lie=Ease(nap/1150.0)*(1-Ease((wake-1640)/720.0));
        double roll=Interval(t,11300,1600,23800,1600)*(1-Ease(wake/510.0))*lie;
        double kick=Math.Max(Kick(t),BellyKick*(.65+.35*Math.Sin(Response*.031)))*roll;
        double bow=Interval(wake,390,620,1390,610)*lie;
        double breath=Breath*.48;
        double hug=duckBed?Ease((nap-440)/880.0)*(1-Ease(wake/410.0)):0;
        double snuggle=hug*(.5+.5*Math.Sin(nap*.0032));
        var duck=new Point(-21+15*roll-2*snuggle,-24-9*roll+breath);
        // 最窄的 WASD 键盘也要放得下尾尖和前爪。地面锚在键盘上沿。
        double fit=Math.Min(1,(BoardWidth-6)/238);
        double size=1+(fit-1)*lie;
        double center=BoardCenter+(ClampTo(BoardCenter,118*fit,BoardWidth-118*fit)-BoardCenter)*lie;
        At(d,center,94,size);
        double hip=49*lie,seat=-23-27*bow;
        double shoulder=-21*lie,chest=-28+breath+6*bow;
        double length=hip-shoulder;
        At(d,39+17*lie,1-13*lie-27*bow,1-.18*lie);
        d.PushTransform(new RotateTransform(-16*bow));
        CollieTail(d,breath,breath+4*bow,breath+15*bow);
        d.Pop();d.Pop();
        if(lie>0){
            // 脊背从肩胛通向抬起的后胯，胸口白毛跟随呼吸翻到上方。
            At(d,shoulder,chest);
            d.PushTransform(new RotateTransform(Math.Atan2(seat-chest,Math.Max(1,length))*180/Math.PI));
            Oval(d,RunInk.Coat,length*.5,-1,31+length*.5,25-breath,collieLine,2.1);
            At(d,0,0,lie);
            Path(d,"M-22 -5 Q-14 -25 20 -25 L14 -23 Q38 -28 61 -21 L55 -20 Q76 -17 78 -10 Q54 -18 35 -14 L39 -17 Q12 -20 -22 -5Z",collieLight);
            d.Pop();
            At(d,1,4-11*roll,lie);
            Path(d,"M-19 -18 Q3 -29 22 -17 L19 -21 Q34 -23 52 -13 L48 -12 Q63 -7 56 2 L60 1 Q42 21 21 16 L25 20 Q2 20 -19 10Z",collieShade);
            Path(d,"M-22 -16 Q0 -27 24 -15 L19 -19 Q40 -18 49 -10 L44 -9 Q61 -5 50 2 Q39 11 24 10 L29 14 Q1 15 -17 6Z",collieWhite);
            d.Pop();d.Pop();d.Pop();
            for(int i=0;i<2;i++){
                double side=i==0?-1:1;
                double push=kick*(BellyKick>0?1+side*Math.Sin(Response*.018):t>=21000?1-side:1+side)*.5;
                At(d,hip+side*9*lie,seat+3,lie);
                SleepHindLeg(d,(int)side,roll,push,bow);
                d.Pop();
            }
        }
        if(Dressed)Jacket(d,shoulder,chest-4,1-.34*lie);
        if(lie>0){
            At(d,shoulder-6,chest,.92*lie);
            Path(d,"M-12 -18 Q12 -30 30 -12 L23 -11 Q33 -6 32 6 L27 3 Q26 20 12 23 L14 19 Q1 26 -16 16Z",RunInk.Ruff);
            d.Pop();
        }
        var paws=new Point[2];
        for(int i=0;i<2;i++){
            int side=i==0?-1:1;
            var basePaw=new Point(side*19,-5);
            var resting=new Point(-37+side*14+roll*(23-side*2)+10*Math.Sin(roll*Math.PI)-bow*(45+side*2),
                -8-roll*(48-side*7+breath)+side*2*bow);
            paws[i]=basePaw+(resting-basePaw)*lie;
            var grip=duck+new Vector(side*(13-2*snuggle),5+side*3-8*roll);
            paws[i]+=(grip-paws[i])*hug;
            var root=new Point(shoulder+side*(28-20*lie)-8*bow,chest+13-12*roll-5*bow);
            CollieArm(d,root,paws[i]-root,side,Dressed,1-bow*.92);
        }
        // 头部绕颈侧枕下，耳朵、舌尖和后脚有各自的节奏。
        double headX=-58*lie+3*bow+3*snuggle;
        double rise=Ease((wake-1490)/540.0);
        double headY=-18-14*lie+breath-4*bow-10*rise;
        At(d,headX,headY,1.04-.24*lie);
        d.PushTransform(new RotateTransform((-10-56*lie-23*roll+58*bow)*(1-rise)));
        At(d,-50,-55);
        bool asleep=!bowing || wake<385 || bow>.57;
        CollieHead(d,asleep,false,2,-2,false,Hat,false,0,0,.4,.5);
        double tongue=Ease((nap-930)/640.0)*(1-Ease(wake/300.0))*(1-roll)*lie;
        if(tongue>.01){
            At(d,46,65,tongue);
            d.PushTransform(new RotateTransform(11+breath*3));
            Path(d,"M-4 0 Q0 1 4 0 C6 11 -6 12 -4 0Z",pink,collieLine,1.3);
            Path(d,"M0 1 V4",null,rose,1);
            d.Pop();d.Pop();
        }
        d.Pop();d.Pop();d.Pop();
        if(hug>.01){
            At(d,duck.X,duck.Y,.86*hug);
            d.PushTransform(new RotateTransform(-12+22*roll+5*snuggle));
            d.DrawDrawing(ToyArt.Plush);
            d.Pop();d.Pop();
        }
        for(int i=0;i<2;i++)SleepFoot(d,paws[i],-10*lie-55*bow+(i==0?-18:15)*roll+
            (i==0?-52:62)*hug,roll*(1-hug),.95-.16*lie);
        d.Pop();
        if(BellyKick>0 && Effects)Heart(d,center+17*size,23-10*Ease(Response/1200.0),BellyKick*.85);
        if(!bowing && !Dream(d,center+headX*size,BoardWidth,true)){
            d.PushOpacity(lie);
            Label(d,this,"z",center-14*size,21+breath,14,edge,18);
            Label(d,this,"Z",center-2*size,10+breath,11,edge,16);
            d.Pop();
        }
    }
}
