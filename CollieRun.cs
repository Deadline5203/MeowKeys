using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView
{
    // 以四脚之间的地面为原点。远侧腿先画，近侧腿最后画。
    static class RunInk
    {
        static Brush Shade(string light,string dark)
        {
            var b=new LinearGradientBrush(((SolidColorBrush)Ink(light)).Color,
                ((SolidColorBrush)Ink(dark)).Color,78);
            b.Freeze();
            return b;
        }
        internal static readonly Brush Coat=Shade("42444B","16161A"),Ruff=Shade("FFFFFF","BEC5D0"),
            Far=Ink("A3AAB8"),Deep=Ink("121318"),
            ShadeFloor=Ink("24483C3E"),Contact=Ink("48433840");
    }

    // 一个跑步周期从后爪触地开始。两只后爪先后蹬离，前爪向前伸出承重，再收回腹下。
    // 疾驰一周期分 16 格，前四格触地时每格后移 13，抵消身体的前进量。
    // 坐标是相对身体中心的前伸量和脚掌离地高度。
    const double GallopStride=208;
    static readonly Point[] FrontPaw={
        new Point(63,0),new Point(50,0),new Point(37,0),new Point(24,0),
        new Point(11,2),new Point(-2,7),new Point(-12,12),new Point(-13,17),
        new Point(-4,21),new Point(15,22),new Point(42,21),new Point(69,19),
        new Point(89,17),new Point(95,14),new Point(87,9),new Point(76,4)
    };
    static readonly Point[] RearPaw={
        new Point(2,0),new Point(-11,0),new Point(-24,0),new Point(-37,0),
        new Point(-50,3),new Point(-70,10),new Point(-83,17),new Point(-86,22),
        new Point(-78,22),new Point(-63,21),new Point(-41,18),new Point(-18,16),
        new Point(2,13),new Point(14,10),new Point(19,7),new Point(14,3)
    };
    static Point GallopPaw(Point[] poses,double phase)
    {
        double frame=(phase-Math.Floor(phase))*16;
        int i=(int)frame;
        double t=frame-i;
        Point a=poses[i&15],b=poses[(i+1)&15];
        Vector start=(b-poses[(i+15)&15])*.5,end=(poses[(i+2)&15]-a)*.5;
        return a+(b-a)*Ease(t)+(start*(1-t)-end*t)*(t*(1-t));
    }
    void RunLeg(DrawingContext d,bool fore,bool near,double phase,double speed,
        double heading,double bob,double reach,double slope,double stretch,double sprint)
    {
        double turn=Math.Abs(heading);
        double cycle=phase-(fore?.46:0)-(near?.105:0);
        cycle-=Math.Floor(cycle);
        const double stance=.26;
        double step=Unit((cycle-stance)/(1-stance));
        double swing=Math.Sin(Math.PI*step)*speed;
        // 支撑期爪子的后移量与地面距离相抵。腾空后才允许脚掌追上身体。
        double offset=142*(stance*.5-cycle+Ease(step))*speed;
        double depth=near?1:-1;
        double x=(fore?23:-27)*heading+depth*(fore?15:21)*(1-turn);
        double floor=(near?0:-5)*turn+offset*slope;
        if(!fore)floor-=6*(1-turn);
        if(!near || !fore)reach=0;
        double tuck=swing*(fore?1.23-.64*step:.66+.68*step);
        double lift=(fore?17:15)*tuck;
        // 离地后后腿继续向后踢，前掌在落地前向前探，腾空时才加这段延伸。
        double extend=fore?34*step*step:-28*(1-step)*(1-step);
        double stride=offset+swing*extend+(fore?12:-10)*speed+depth*3;
        double roll=swing*(fore?122-170*step:74-116*step);
        if(sprint>0){
            // 两对爪子交错着地，腾空时先伸展、再收进腹下。
            double local=phase-(fore?.48:0)-((fore==near)?.09:0);
            var paw=GallopPaw(fore?FrontPaw:RearPaw,local);
            floor+=((near?0:-4)*turn+paw.X*slope-floor)*sprint;
            stride+=(paw.X-(fore?23:-27)-stride)*sprint;
            lift+=(Math.Max(0,paw.Y)-lift)*sprint;
            double air=Unit((local-Math.Floor(local)-.19)/.81);
            double curl=Math.Sin(Math.PI*air);
            tuck+=(curl*(fore?1.4:1.2)-tuck)*sprint;
            double swingAngle=fore?curl*(106-174*air):135*Ease(air/.28)*(1-Ease((air-.38)/.52));
            roll+=(swingAngle-roll)*sprint;
        }
        var foot=new Point(x+stride*heading+reach*21,floor-6-lift-10*reach);
        var hip=new Point(x+(fore?1:-1)*stretch*heading,-46+bob+(fore?5*reach+9*sprint:0));
        // 前腿从肘部向后折，腕关节先于脚趾伸出。后腿的膝、飞节朝相反方向弯。
        double bend=turn*(1-.64*Math.Min(1,Math.Abs(foot.X-hip.X)/32));
        var knee=hip+(foot-hip)*.45+new Vector((fore?-1:1)*(8+9*tuck)*bend,-2*tuck);
        var ankle=knee+(foot-knee)*.58+new Vector((fore?1:-1)*(fore?4+9*tuck:9+8*tuck)*bend,-3-2*tuck);
        if(fore){
            double straight=Ease((foot.X-hip.X-12)/36);
            knee.Y+=(8-6*straight)*sprint;
            ankle.Y+=(5-2*straight)*sprint;
            knee.X+=straight*5*sprint;
        }
        var bone=new StreamGeometry();
        using(var g=bone.Open()){
            g.BeginFigure(hip,false,false);
            // 肘和腕仍保留折角，沿骨段两侧收圆毛发轮廓。
            g.LineTo(knee+(hip-knee)*.2,true,true);
            g.QuadraticBezierTo(knee,knee+(ankle-knee)*.23,true,true);
            g.LineTo(ankle+(knee-ankle)*.25,true,true);
            g.QuadraticBezierTo(ankle,ankle+(foot-ankle)*.25,true,true);
            g.LineTo(foot,true,true);
        }
        bone.Freeze();
        double front=fore?1-Ease(turn/.5):0;
        d.DrawGeometry(null,Outline(collieLine,12.8+3*front),bone);
        d.DrawGeometry(null,Outline(near || front>.5?collieWhite:RunInk.Far,9.4+3*front),bone);
        if(fore && Dressed){
            // 袖口随肘关节转动，伸爪和收腿时都留出白色脚掌。
            var upper=knee-hip;
            At(d,hip.X,hip.Y);
            d.PushTransform(new RotateTransform(-Math.Atan2(upper.X,upper.Y)*180/Math.PI));
            double cuff=Math.Min(22,upper.Length)+7*front;
            Box(d,Wool.Stripes,-8,-7,16,cuff+8,6,Wool.Navy,1.6);
            Box(d,Wool.Denim,-8,cuff-3,16,5,2,Wool.Navy,1.2);
            d.Pop();d.Pop();
        }else if(fore && near && sprint>.01){
            At(d,hip.X,hip.Y,sprint);
            d.PushTransform(new RotateTransform(-Math.Atan2(knee.X-hip.X,knee.Y-hip.Y)*180/Math.PI));
            Path(d,"M-6 -7 Q-10 -2 -10 8 L-8 6 L-7 14 L-4 11 Q0 17 5 11 Q9 4 6 -7Z",RunInk.Ruff);
            Path(d,"M-6 -4 Q-9 1 -9 9 L-7 6 L-6 12",null,collieShade,1.2);
            d.Pop();d.Pop();
        }
        if(!fore){
            d.DrawLine(Outline(near?collieCoat:RunInk.Deep,10),knee,ankle);
            At(d,hip.X,hip.Y);
            double kx=knee.X-hip.X,ky=knee.Y-hip.Y;
            var thigh=new StreamGeometry();
            using(var g=thigh.Open()){
                g.BeginFigure(new Point(-13,-6),true,false);
                g.BezierTo(new Point(-20,5),new Point(kx-14,ky+1),new Point(kx-7,ky+6),true,true);
                g.LineTo(new Point(kx-7,ky+2),true,false);
                g.BezierTo(new Point(kx+11,ky+8),new Point(kx+11,ky-9),new Point(10,-4),true,true);
                g.QuadraticBezierTo(new Point(-2,-18),new Point(-13,-6),false,true);
            }
            thigh.Freeze();
            d.DrawGeometry(near?RunInk.Coat:RunInk.Deep,Outline(collieLine,1.45),thigh);
            if(near)Path(d,"M-13 1 Q-10 -10 4 -6 L0 -4 5 -3 Q-5 -5 -13 1Z",collieLight);
            d.Pop();
        }
        if(lift+reach*10<4)Oval(d,RunInk.Contact,foot.X+1,floor,10-lift,1.9);
        if(fore && turn<.22){
            At(d,foot.X,foot.Y,.72);
            ColliePaw(d);
            d.Pop();
            return;
        }
        At(d,foot.X+heading*2,foot.Y);
        d.PushTransform(new RotateTransform(roll*heading-reach*16));
        d.PushTransform(new ScaleTransform(1-.10*sprint,1-.19*sprint));
        Path(d,"M-6 2 Q-7 -5 -3 -6 Q1 -7 4 -4 C11 -4 12 5 6 6 L-3 6 Q-6 6 -6 2Z",
            near?RunInk.Ruff:RunInk.Far,collieLine,1.7);
        Path(d,"M5 5 Q5 2 4 1",null,collieLight,1.1);
        d.Pop();d.Pop();d.Pop();
    }

    // 正面保持键盘原画的方向。向左跑时只翻转侧脸，不交换正脸的两只折耳。
    void OutingHead(DrawingContext d,double yaw,bool mirrored,double tilt,double blink,double back)
    {
        if(yaw<.14 && back<.45){
            if(mirrored)d.PushTransform(new ScaleTransform(-1,1));
            At(d,-50,-40);
            CollieHead(d,false,false,pupilX,pupilY,false,Hat,false,0,blink,Ear(-1),Ear(1));
            d.Pop();
            if(mirrored)d.Pop();
            return;
        }
        int frame=yaw<.39?0:yaw<.64?1:yaw<.87?2:3;
        d.PushTransform(new RotateTransform(tilt));
        // 眼线对齐颈部的转轴，低头时嘴巴沿同一条弧线碰到玩具。
        double x=-55-2*yaw;
        At(d,x,-46);
        if(back<.58){
            d.DrawImage(CollieArt.Turn.Faces[frame],new Rect(0,0,106,106));
            // 位置来自四张侧脸各自的眼睛，避免眨眼和眼镜留在正脸的位置。
            double eyeX=frame<2?54:frame==2?66:69;
            double eyeY=frame==0?44:46;
            double farX=frame==0?75:72;
            if(Hat==3){
                Path(d,"M28 40 L60 45",null,cocoa,2.5);
                if(frame<2)TurnLens(d,farX,48,frame==0?8:5);
                TurnLens(d,eyeX,eyeY,10);
            }else if(blink>.05){
                TurnBlink(d,eyeX,eyeY,blink);
                if(frame<2)TurnBlink(d,farX,48,blink);
            }
        }else{
            // 朝屏幕深处跑时只露出耳背和颈毛。
            Path(d,"M22 45 Q20 22 39 18 L27 9 Q47 4 54 16 Q74 5 86 26 L73 25 Q85 48 72 66 L37 68Z",
                RunInk.Coat,collieLine,2);
            Path(d,"M29 53 Q53 66 73 51 L75 68 Q56 83 29 67Z",RunInk.Ruff);
        }
        if(Hat!=0 && Hat!=3)CollieHat(d,Hat);
        d.Pop();d.Pop();
    }
    static void TurnLens(DrawingContext d,double x,double y,double w)
    {
        Box(d,night,x-w,y-6,2*w,13,5,cocoa,1.8);
        At(d,x,y);
        Path(d,"M-4 1 L0 -3 M0 2 L3 -1",null,ice,1.5);
        d.Pop();
    }
    static void TurnBlink(DrawingContext d,double x,double y,double amount)
    {
        At(d,x,y);
        d.PushOpacity(Ease(amount));
        Oval(d,collieCoat,0,0,6.5,5.5);
        Path(d,"M-5 0 Q0 4 5 0",null,RunInk.Deep,1.8);
        d.Pop();d.Pop();
    }

    // 键盘边缘是遮挡分界。尾巴先收至键盘后，两只搭在键盘上的前爪错开收起。
    internal void DockTail(DrawingContext d,Point origin,int ms)
    {
        double t=Ease(ms/150.0);
        bool flip=LayoutKind==3 && BoardCenter>=111;
        double size=Math.Min(1,(flip?BoardCenter:BoardWidth-BoardCenter)/118.0);
        At(d,origin.X+lean,origin.Y-22+32*t);
        d.PushTransform(new ScaleTransform(flip?-size:size,size));
        At(d,39-16*t,0);
        Tail(d,heat);
        d.Pop();d.Pop();d.Pop();
    }
    internal void DockPaws(DrawingContext d,Point origin,int ms)
    {
        for(int side=-1;side<=1;side+=2){
            double p=Ease((ms-(side==1?35:0))/140.0);
            if(p>=1)continue;
            double lift=9*Math.Sin(Math.PI*p);
            d.PushOpacity(1-Ease((p-.44)/.56));
            At(d,origin.X+lean+side*(32-9*p),origin.Y-25-2*DeckScale-lift,DeckScale);
            d.PushTransform(new RotateTransform(side*(5+21*p)));
            ColliePaw(d);
            d.Pop();d.Pop();d.Pop();
        }
    }

    internal void RunCollie(DrawingContext d,Point ground,double heading,double distance,
        double speed,double reach=0,double dip=0,double shake=0,double slope=0,
        double face=0,double gather=0,double home=0,bool gallop=false,bool mirrored=false)
    {
        double turn=Math.Abs(heading);
        double yaw=Math.Abs(face);
        bool left=heading<0 || (heading==0 && face<0);
        double phase=distance/(gallop?GallopStride:142);
        double sprint=gallop?Ease((turn-.27)/.65)*speed:0;
        double wave=phase*2*Math.PI;
        // 落地时肩和髋先后下沉。背在后蹬时伸展，前腿承重后再拱起。
        double lean=turn*speed;
        double rest=Breath*.45*(1-speed);
        double bob=rest+speed*(5.5*Math.Cos(wave-4.1)-6)+gather*6+reach*4;
        double hipBob=rest+speed*(5.2*Math.Cos(wave-1.18)-5)+gather*8;
        double stretch=lean*5.4*Math.Cos(wave-2.4);
        // 肩和髋依次承重，腾空时拉长躯干，收腹时拱起腰背。
        double extension=Math.Cos(wave-2.75);
        double arch=sprint*(1-extension)*.32;
        double flight=.5+.5*Math.Cos(2*wave-5.4);
        bob+=sprint*(6*Math.Cos(wave-4.05)-4-5*flight-bob);
        hipBob+=sprint*(6*Math.Cos(wave-1.05)-4-5*flight-hipBob);
        stretch+=(9*extension+4-stretch)*sprint;
        if(gallop){
            hipBob+=5*gather;
            bob+=2*gather;
            stretch-=4*gather;
        }
        double sway=7*Math.Sin(Now*.012)+speed*8*Math.Cos(wave);
        At(d,ground.X,ground.Y);
        Oval(d,RunInk.ShadeFloor,0,-2,37+28*turn+stretch,6.4-2.4*flight*sprint);
        Oval(d,RunInk.ShadeFloor,-2,-2,27+14*turn,4);
        double back=Ease((.85-turn)/.8)*Ease((-slope-.32)/.23)*speed;
        d.PushTransform(new ScaleTransform(left?-1:1,1));
        // 正面露出与键盘旁同侧的白尾尖，转身时先收至身后再向外展开。
        double front=(1-Ease(turn/.5))*(1-home)*(1-back);
        if(front>.01){
            At(d,0,-32+hipBob);
            d.PushTransform(new ScaleTransform(left!=mirrored?-front:front,1));
            At(d,26,0,.85);
            Tail(d,0);
            d.Pop();d.Pop();d.Pop();
        }
        if(back<.12 && turn>.12)RunTail(d,turn,hipBob,stretch,wave,lean,sway,back,sprint);
        RunLeg(d,false,false,phase,speed,turn,hipBob,reach,slope,stretch,sprint);
        RunLeg(d,true,false,phase,speed,turn,bob,reach,slope,stretch,sprint);
        At(d,-4*turn,-45+(hipBob+bob)*.5+2*arch);
        d.PushTransform(new RotateTransform((bob-hipBob)*turn*(1-.42*sprint)));
        d.PushTransform(new ScaleTransform(.66+.34*turn+stretch/45,1-stretch/85));
        var torso=new StreamGeometry();
        using(var g=torso.Open()){
            g.BeginFigure(new Point(-45,4),true,true);
            g.QuadraticBezierTo(new Point(-46,-19),new Point(-31,-21),true,true);
            g.BezierTo(new Point(-15,-26-9*arch),new Point(8,-20-7*arch),new Point(28,-23),true,true);
            g.QuadraticBezierTo(new Point(44,-22),new Point(38,5),true,true);
            g.QuadraticBezierTo(new Point(36,19),new Point(20,20),true,true);
            g.LineTo(new Point(22,15),true,true);
            g.BezierTo(new Point(1,10-10*arch),new Point(-26,20-8*arch),new Point(-40,15),true,true);
            g.LineTo(new Point(-38,11),true,true);
        }
        torso.Freeze();
        d.DrawGeometry(RunInk.Coat,Outline(collieLine,2),torso);
        d.PushClip(torso);
        Path(d,"M-23 12 Q-10 10 8 5 L18 0 20 15 Q10 11 -4 16 L0 12 Q-11 16 -23 12Z",RunInk.Ruff);
        Path(d,"M-38 -8 Q-29 -22 -6 -17 L-14 -15 3 -13 Q-23 -16 -38 -8Z",collieLight);
        if(Dressed){
            d.PushTransform(new RotateTransform(-90));
            Box(d,Wool.Stripes,-24,-21,58,48,7,Wool.Navy,1.8);
            Box(d,Wool.Denim,-22,-21,51,4,2,Wool.Navy,1.1);
            d.Pop();
        }
        Path(d,"M14 -22 L30 -28 Q43 -15 41 9 L32 18 31 14 25 21 25 17 19 19 " +
            "Q11 16 9 11 L14 12 Q9 4 12 -4 L8 0 Q9 -11 18 -19 L12 -16Z",RunInk.Ruff);
        d.Pop();d.Pop();d.Pop();d.Pop();
        RunLeg(d,false,true,phase,speed,turn,hipBob,reach,slope,stretch,sprint);
        if(Dressed && front>.01)Jacket(d,0,-62+bob,.86*front);
        RunLeg(d,true,true,phase,speed,turn,bob,reach,slope,stretch,sprint);
        // 头部只吸收部分起伏，视线保持在前方。回到键盘时对齐原画眼线和尺寸。
        double neck=33*turn+shake*6+12*lean+.6*stretch+9*sprint;
        double nod=3.3*speed*Math.Cos(wave-4.5)+rest+6*gather;
        nod+=sprint*(-4.5-1.65*Math.Cos(wave-4.5));
        double headY=-80+11*turn+nod+6*lean-6*back+reach*7+dip*22;
        headY+=home*(-67.4+Breath-headY);
        double tilt=yaw*4*(1-back)+3*lean*Math.Sin(wave-1)+4*sprint+reach*8+dip*18+shake*10;
        At(d,neck,headY,1.04-.12*yaw-.12*sprint);
        OutingHead(d,yaw,left!=mirrored,tilt,Math.Max(Blink,Ease((dip-.7)/.28)),back);
        d.Pop();
        if(back>=.12){
            At(d,-28*turn,-41+hipBob,back);
            Path(d,"M-30 9 Q-38 -18 -12 -24 L-15 -26 Q-6 -24 0 -25 C22 -26 36 -12 31 8 " +
                "L34 6 Q32 18 24 21 L25 18 Q15 24 0 22 Q-14 25 -23 18 L-22 22 Q-31 18 -34 6Z",RunInk.Coat,collieLine,1.6);
            Path(d,"M-25 -5 Q-19 -24 5 -19 L-1 -16 12 -14 Q-12 -16 -25 -5Z",collieLight);
            d.Pop();
            RunTail(d,turn,hipBob,stretch,wave,lean,sway,back);
        }
        d.Pop();d.Pop();
    }

    void RunTail(DrawingContext d,double turn,double hipBob,double stretch,double wave,
        double lean,double sway,double back,double sprint=0)
    {
        double angle=22*turn-7+lean*(7+10*Math.Cos(wave-1.85));
        angle+=(30+9*Math.Sin(wave-1.3)-angle)*sprint;
        At(d,-36*turn-stretch,-29-17*turn+hipBob-14*back,.76-.15*back);
        d.PushTransform(new ScaleTransform(-.27-.73*turn-.66*back-.33*sprint,1-.20*sprint));
        d.PushTransform(new RotateTransform(angle*(1-back)+(104+14*Math.Sin(wave))*back));
        CollieTail(d,sway*(1-sprint),8*Math.Sin(Now*.012-.34)*(1-sprint),
            9*Math.Sin(Now*.012-.71)*(1-sprint)+12*sprint*Math.Sin(wave-2.3));
        d.Pop();d.Pop();d.Pop();
    }
}
