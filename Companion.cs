using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView
{
    internal bool PlayWithPointer=true;
    bool nearFace, swatting, missed;
    int swatStart, swatSide, twitchAt, nextTwitch, twitchSide;
    double swatX,swatY,alert,tailPhase,wakeDepth,armLift;
    int pats,patSide;
    double affection,patPhase;
    double Cuddle {
        get {
            double swing=Math.Sin(patPhase);
            return affection*(patSide==0?swing:patSide*(.42+.58*swing));
        }
    }
    double Puzzled {
        get {
            if(!missed)return 0;
            int t=unchecked(Now-swatStart);
            return Ease((t-270)/210.0)*(1-Ease((t-820)/310.0));
        }
    }
    static double Ease(double p){p=Unit(p);return p*p*(3-2*p);}
    double RestDepth {
        get {
            if(Paused)return 1;
            if(Wake)return wakeDepth*(1-Ease(unchecked(Now-wakeAt)/330.0));
            return .48*Ease((Idle-30000)/1100.0)+.52*Ease((Idle-58500)/1500.0);
        }
    }
    double Breath {get{return Math.Sin(Now*.00265)*(1.5+.9*RestDepth);}}
    double WakeLift {get{return Wake?Math.Sin(Math.PI*Unit(unchecked(Now-wakeAt)/620.0)):0;}}
    void WakeUp(int time)
    {
        if(Idle<30000 || Paused)return;
        wakeDepth=RestDepth;
        waking=true;wakeAt=time;
    }
    internal double Swat {
        get {
            if(!swatting)return 0;
            int age=unchecked(Now-swatStart);
            return Ease(age/190.0)*(1-Ease((age-245)/310.0));
        }
    }
    // 进入脸部附近只抓一次，离开后重新触发。这里只移动绘制的爪子。
    void Approach(double dx,double dy,double seconds)
    {
        if(!PlayWithPointer || Game || Roam || Trail.Preview || Sleeping || Picked || PlayingAway || Performing || bowing)return;
        double distance=dx*dx+dy*dy;
        if(distance>98*98)nearFace=false;
        if(swatting){
            // 伸爪时追随目标，收爪时保持最后的方向，防止突然甩到另一边。
            int age=unchecked(Now-swatStart);
            if(age<320){
                double k=1-Math.Exp(-seconds/.045);
                swatX+=(swatSide*ClampTo(dx*swatSide,9,62)-swatX)*k;
                swatY+=(ClampTo(dy,-32,21)-swatY)*k;
                if(age>=165 && (distance>98*98 || dx*swatSide < -30))missed=true;
            }
            return;
        }
        if(nearFace || distance>74*74 || Idle<750 || Petting || feedingNow || Yawn)return;
        nearFace=swatting=true;missed=false;swatStart=Now;
        swatSide=dx<0?-1:1;
        swatX=swatSide*ClampTo(Math.Abs(dx),17,56);
        swatY=ClampTo(dy,-25,17);
        pose=nextAction=0;
    }
    void UpdateCompanion(int old)
    {
        if(Game)return;
        int ms=Math.Max(0,Math.Min(120,unchecked(Now-old)));
        StepCozy(ms);
        StepTrick(ms);
        StepDaily();
        StepTogether(ms);
        if(swatting && (unchecked(Now-swatStart)>=555 || Petting || Picked || heldNow || Sleeping))
            swatting=false;
        if(missed && (unchecked(Now-swatStart)>1130 || Petting || Picked || heldNow || Sleeping))missed=false;
        // 只在手势被打断时缓收，击键的落点和时机仍由键盘动画决定。
        armLift=swatting?Swat:armLift*Math.Exp(-ms/42.0);
        if(armLift<.002)armLift=0;
        double love=Petting && !feedingNow?(pats==1?.18:pats==2?.62:1):0;
        affection+=(love-affection)*(1-Math.Exp(-ms/110.0));
        if(affection<.003)affection=0;
        if(affection>0)patPhase=(patPhase+ms*.009)%(2*Math.PI);
        else patPhase=0;
        if(Sleeping)nearFace=false;
        double target=nearFace && !Sleeping?1:0;
        alert+=(target-alert)*(1-Math.Exp(-ms/95.0));
        if(Math.Abs(alert-target)<.005)alert=target;
        if(nextTwitch==0)nextTwitch=idleRandom.Next(2100,4400);
        if(Idle>=nextTwitch && Idle<55000 && !Sleeping && !Petting){
            twitchSide=idleRandom.Next(2)==0?-1:1;
            twitchAt=Now;nextTwitch=Idle+idleRandom.Next(3800,8500);
        }
        if(twitchSide!=0 && unchecked(Now-twitchAt)>=570)twitchSide=0;
        // 保留相位，连打加速、睡着减速时尾巴不会跳到另一边。
        double energy=Board?heat:Frenzy?1:0;
        if(Skin==BorderCollie)energy=Math.Max(energy,affection);
        tailPhase=(tailPhase+ms*(Sleeping?.0012:(.0036+.006*energy)*TailSpeed))%(2*Math.PI);
    }
    bool AnimatingPet {get{return PlayingTogether || DailyMotion || Performing || pant>0 || drooping || (chin>0 && chin<1) || swatting || missed || armLift>0 || affection>0 || twitchSide!=0 || alert>0 && alert<1 || Wake ||
        Idle>=30000 && Idle<31100 || Idle>=58500 && Idle<60100;}}
    internal bool CanSkipFrame(int now)
    {
        if(!Eco || Game || Roam || PlayingAway || Idle<1800 || AnimatingPet || Petting || feedingNow ||
           PoseActive || mood!=WordMood.None || Trail.Items.Count!=0 || Trail.Current.Length!=0)return false;
        int elapsed=unchecked(now-Now);
        return elapsed>=0 && elapsed<(Sleeping?62:Blink>0?14:24);
    }

    // 尾根先动，末端稍后跟上。两段贝塞尔在连接处使用同一切向。
    void Tail(DrawingContext d,double energy)
    {
        if(Skin==BorderCollie)energy=Math.Max(energy,affection);
        double amp=Sleeping?3:8+energy*10;
        double root=amp*Math.Sin(tailPhase);
        double mid=amp*Math.Sin(tailPhase-.48);
        double tip=amp*Math.Sin(tailPhase-1.05);
        if(Skin==BorderCollie){
            CollieTail(d,root,mid,tip);
            return;
        }
        Point bend=new Point(55+mid*.28,-15+mid);
        var tangent=new Vector(2+mid*.2,-10);
        var end=new Point(40+tip*.65,-26+tip);
        var curl=new Point(48+tip*.5,-37+tip);
        var curve=new StreamGeometry();
        using(var p=curve.Open()){
            p.BeginFigure(new Point(0,5),false,false);
            p.BezierTo(new Point(22,8+root*.55),bend-tangent,bend,true,true);
            p.BezierTo(bend+tangent,curl,end,true,true);
        }
        curve.Freeze();
        d.DrawGeometry(null,Outline(cocoa,16),curve);
        d.DrawGeometry(null,Outline(Fur(Skin),11),curve);
        // 复用末段曲线绘制尾尖花色。
        var tuft=new StreamGeometry();
        using(var p=tuft.Open()){
            p.BeginFigure(bend,false,false);
            p.BezierTo(bend+tangent,curl,end,true,true);
        }
        tuft.Freeze();
        d.DrawGeometry(null,Outline(Skin==0?orange:cream,10),tuft);
    }
    static void Pads(DrawingContext d,double amount)
    {
        if(amount<.01)return;
        d.PushOpacity(amount);
        At(d,0,1,.95*amount);
        Oval(d,pink,0,2,5.4,3.8,rose,.8);
        for(int i=-1;i<=1;i++)Oval(d,pink,i*6,-4.5+Math.Abs(i)*1.8,2.15,2.55,rose,.7);
        d.Pop();d.Pop();
    }
    double Ear(int side)
    {
        double bend=RestDepth*.42-alert*.33;
        if(twitchSide==side){
            double t=Unit(unchecked(Now-twitchAt)/570.0);
            bend+=Math.Sin(t*Math.PI)*Math.Sin(t*Math.PI*4)*.9;
        }
        return Math.Round(ClampTo(bend,-.5,1)*12)/12;
    }

    // 左右耳各 19 档，按需缓存。长时间趴睡或竖耳时复用冻结的轮廓。
    static readonly Geometry[,,] heads=new Geometry[2,19,19];
    static Geometry EarShape(bool rabbit,double left,double right)
    {
        int kind=rabbit?1:0, a=6+(int)Math.Round(left*12), b=6+(int)Math.Round(right*12);
        if(heads[kind,a,b]!=null)return heads[kind,a,b];
        double l=left*8,r=right*8;
        var shape=new StreamGeometry();
        using(var g=shape.Open()){
            if(rabbit){
                g.BeginFigure(new Point(10,40),true,true);
                g.QuadraticBezierTo(new Point(13,30),new Point(25,27),true,false);
                g.BezierTo(new Point(11-l,-6+l),new Point(34-l,-13+l),new Point(42,22),true,false);
                g.QuadraticBezierTo(new Point(50,21),new Point(58,22),true,false);
                g.BezierTo(new Point(65+r,-13+r),new Point(89+r,-6+r),new Point(75,27),true,false);
                g.QuadraticBezierTo(new Point(87,30),new Point(90,40),true,false);
                g.BezierTo(new Point(107,68),new Point(80,79),new Point(50,79),true,false);
                g.BezierTo(new Point(20,79),new Point(-7,68),new Point(10,40),true,false);
            }else{
                g.BeginFigure(new Point(10,34),true,true);
                g.QuadraticBezierTo(new Point(7-l*.5,17+l*.4),new Point(11-l,5+l),true,false);
                g.QuadraticBezierTo(new Point(13-l,-2+l),new Point(21-l,2+l),true,false);
                g.QuadraticBezierTo(new Point(28,5+l*.6),new Point(37,14),true,false);
                g.QuadraticBezierTo(new Point(50,11),new Point(63,14),true,false);
                g.QuadraticBezierTo(new Point(72,5+r*.6),new Point(80+r,2+r),true,false);
                g.QuadraticBezierTo(new Point(88+r,-2+r),new Point(90+r,6+r),true,false);
                g.QuadraticBezierTo(new Point(94+r*.5,20+r*.4),new Point(90,34),true,false);
                g.BezierTo(new Point(108,67),new Point(83,78),new Point(50,78),true,false);
                g.BezierTo(new Point(16,78),new Point(-8,66),new Point(10,34),true,false);
            }
        }
        shape.Freeze();
        heads[kind,a,b]=shape;
        return shape;
    }
}
