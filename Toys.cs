using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView
{
    // 玩具的图案只画一次。滚动、挤压和绳结摆动在外层完成。
    static class ToyArt
    {
        static readonly Brush lime=Ink("B5E532"),leaf=Ink("678C29"),navy=Ink("24364B"),
            fruit=Ink("8EC617"),sky=Ink("2772BA"),lemon=Ink("FFCF34"),honey=Ink("E99018"),
            beak=Ink("FF8229"),yarn=Ink("884E21"),flax=Ink("F4D69C"),rope=Ink("A76C46");
        internal static readonly DrawingGroup Football=Make(Soccer), Feeder=Make(GreenBall),
            Plush=Make(Duck), Tug=Make(Rope);
        static DrawingGroup Make(Action<DrawingContext> paint)
        {
            var picture=new DrawingGroup();
            using(var d=picture.Open())paint(d);
            picture.Freeze();
            return picture;
        }
        static void Soccer(DrawingContext d)
        {
            for(int i=0;i<6;i++){
                d.PushTransform(new RotateTransform(60*i+12));
                Path(d,"M-3 -18 L-4 -26 Q0 -28 4 -26 L3 -18Z",lime,leaf,1.4);
                Path(d,"M-2 -24 L2 -25",null,white,1);
                d.Pop();
            }
            Oval(d,paper,0,0,21,21,collieLine,2);
            d.PushClip(new EllipseGeometry(new Point(),21,21));
            for(int i=0;i<5;i++){
                d.PushTransform(new RotateTransform(i*72));
                Path(d,"M0 -10 V-15 L-8 -20 M0 -15 L8 -20",null,collieCoat,1.4);
                Path(d,"M0 -15 L-8 -20 V-24 H8 V-20Z",collieCoat);
                Path(d,"M8 -3 L15 -6 21 0 15 6 8 3Z",collieCoat);
                Paw(d,14,0,.31,paper);
                d.Pop();
            }
            Path(d,"M0 -10 L9.5 -3 6 8 -6 8 -9.5 -3Z",paper,collieLine,1.4);
            Paw(d,0,0,.54,collieLine);
            d.Pop();
        }
        static void GreenBall(DrawingContext d)
        {
            Oval(d,lime,0,0,21,21,navy,2.3);
            Path(d,"M-18 7 Q5 19 19 -5 Q18 14 3 20 Q-12 22 -18 7Z",fruit);
            Path(d,"M-15 -13 Q-1 -18 14 -14 M-20 -6 Q-1 -10 20 -6 M-20 4 L2 4 M-15 13 Q-2 11 15 13",null,navy,2.3);
            Oval(d,leaf,11,4,5.5,5.5);
            Oval(d,navy,11,4,4,4);
            Paw(d,-7,-.5,.6,sky);
            Path(d,"M-14 -10 Q-11 -14 -6 -15",null,paper,1.9);
        }
        static void Duck(DrawingContext d)
        {
            for(int sign=-1;sign<=1;sign+=2){
                d.PushTransform(new ScaleTransform(sign,1));
                Path(d,"M10 -3 Q25 -2 25 8 Q23 13 13 8Z",lemon,yarn,1.7);
                Path(d,"M5 13 Q-2 22 7 20 Q12 23 13 19 Q21 18 13 12Z",beak,yarn,1.6);
                d.Pop();
            }
            Oval(d,lemon,0,4,16,13,yarn,1.9);
            Path(d,"M-14 4 Q0 17 14 4 Q12 16 0 16 Q-12 16 -14 4Z",honey);
            for(int i=-1;i<=1;i++){
                At(d,0,6+i*4);
                Path(d,"M-9 -2 l3 2 3 -1 3 2 3 -2 3 1 3 -2",null,i==1?lemon:honey,1.4);
                d.Pop();
            }
            Path(d,"M-11 -11 Q-11 -19 -4 -20 Q-8 -26 -1 -23 Q3 -27 4 -20 Q13 -18 12 -10 C12 2 -11 2 -11 -11Z",lemon,yarn,1.9);
            Path(d,"M-8 -14 Q-6 -17 -3 -17",null,vanilla,1.8);
            Oval(d,dark,-5,-11,1.7,2);Oval(d,dark,6,-11,1.7,2);
            Oval(d,beak,1,-6,5,2.7,yarn,1.2);
        }
        static void Rope(DrawingContext d)
        {
            const string loop="M0 0 C-26 3 -63 31 -69 6 C-75 -16 -28 -11 0 0";
            Path(d,loop,null,cocoa,10);
            Path(d,loop,null,flax,6.5);
            for(int i=0;i<8;i++){
                At(d,-64+i*5,-7.5+i*.4);
                Path(d,"M-2 4 L1 -3",null,rope,3.2);
                d.Pop();
            }
            for(int i=-1;i<=1;i++){
                d.PushTransform(new RotateTransform(i*19));
                Path(d,"M4 0 Q19 -5 28 0 T48 1",null,cocoa,7);
                Path(d,"M4 0 Q19 -5 28 0 T48 1",null,i==0?flax:rope,4.2);
                d.Pop();
            }
            Box(d,rope,-13,-7,24,14,5,cocoa,2);
            for(int i=-8;i<=7;i+=5){
                At(d,i,0);
                Path(d,"M0 -5 L3 5",null,flax,2);
                d.Pop();
            }
        }
    }

    internal static double PlayStartX(PetAction toy)
    {
        return toy==PetAction.Duck?-45:toy==PetAction.Rope?-38:-44;
    }
    internal void DrawPlay(DrawingContext d,PetAction toy,int age,Point center,bool mirrored=false)
    {
        At(d,center.X,center.Y);
        double t=age%4000*.001;
        int side=age>=4000?-1:1;
        double appear=Ease(Math.Min(age,PlaySpace.PlayMs-age)/350.0);
        if(toy==PetAction.Soccer || toy==PetAction.TreatBall)
            PlayBall(d,toy==PetAction.TreatBall,t,side,appear,mirrored);
        else if(toy==PetAction.Duck)PlayDuck(d,age*.001,appear,15*Math.Sin(Now*.014),mirrored);
        else PlayRope(d,t,appear,mirrored);
        d.Pop();
    }

    void PlayBall(DrawingContext d,bool feeder,double t,int side,double appear,bool mirrored)
    {
        double run=Ease((t-.94)/1.13),pull=Ease((t-2.8)/1.2);
        double roll=Unit((t-.55)/1.55);
        double origin=PlayStartX(PetAction.Soccer);
        double x=side*origin*(1-2*run);
        double ball=(24+94*roll*(2-roll)-142*pull)*side;
        // 先看向球再出爪，后腿蹬地追上，拨回时转身，准备反向追球。
        double bounce=roll<.62?Math.Sin(Math.PI*roll/.62)*28:Math.Sin(Math.PI*(roll-.62)/.38)*10;
        if(feeder)bounce*=.26;
        double push=Ease((t-.2)/.35)*(1-Ease((t-.55)/.32));
        double scoop=Ease((t-2.4)/.4)*(1-Ease((t-2.85)/.42));
        double eat=feeder?Ease((t-1.96)/.48)*(1-Ease((t-2.55)/.32)):0;
        double turn=(side==1?1:Ease(t/.42))*(1-Ease((t-2.85)/1.15));
        double face=(side==1?1:Ease(t/.32))*(1-Ease((t-2.74)/1.12));
        double gait=Ease((t-.94)/.18)*(1-Ease((t-1.89)/.18));
        RunCollie(d,new Point(x,0),side*turn,-2*origin*run,gait,push+scoop,eat,face:side*face,mirrored:mirrored);
        if(appear<.001)return;
        d.PushOpacity(appear);
        Oval(d,shadow,ball,1,20-bounce*.29,4);
        At(d,ball,-22-bounce,.75+.25*appear);
        d.PushTransform(new RotateTransform((ball+12)*180/(Math.PI*21)));
        d.DrawDrawing(feeder?ToyArt.Feeder:ToyArt.Football);
        d.Pop();d.Pop();
        if(feeder && t>1.55 && t<2.43){
            double drop=Ease((t-1.55)/.68);
            At(d,side*(105-14*drop),-21+10*drop-10*Math.Sin(drop*Math.PI),1-Ease((t-2.28)/.15));
            d.PushTransform(new RotateTransform(135*drop));
            Box(d,orange,-5,-4,10,8,3,edge,1.6);
            Path(d,"M-2 0 L2 0",null,vanilla,1.6);
            d.Pop();d.Pop();
        }
        if(Effects){
            if(feeder && t>2.38 && t<3.1)Heart(d,x+side*48,-94-26*(t-2.38),Math.Sin((t-2.38)*Math.PI/.72));
            if(!feeder && t>.55 && t<.97)Star(d,ball-side*24,-44-bounce,Math.Sin((t-.55)*Math.PI/.42),gold);
        }
        d.Pop();
    }
    // 小鸭用完整的八秒。先侧躺，再把小鸭搂到胸口，最后松爪起身。
    void PlayDuck(DrawingContext d,double t,double appear,double wag,bool mirrored)
    {
        double edgeTime=Math.Min(t,PlaySpace.PlayMs*.001-t);
        double lie=Ease((edgeTime-.25)/1.05);
        double grip=Ease((edgeTime-.55)/.75);
        double hug=Ease((edgeTime-1.3)/.48);
        double rock=hug*Math.Sin((t-1.7)*3.6);
        double squeeze=hug*(.5+.5*Math.Cos((t-2.25)*4.2));
        double kick=hug*Math.Sin(t*7);
        double start=PlayStartX(PetAction.Duck);
        double hips=start+99*lie;
        double chest=start+37*lie;
        double belly=(chest+hips)*.5;
        double tx=6-hug*(5+6*squeeze)+rock*3;
        double ty=-20-hug*(16+Breath)+rock*4;
        Oval(d,shadow,belly-14*lie,0,47+63*lie,6+lie);

        // 后腿随身体翻向一侧，白尾尖贴着地面摆动。
        At(d,hips+18,-21,.82);
        CollieTail(d,wag*.65,wag*.65,wag*.65);
        d.Pop();
        Oval(d,collieCoat,belly,-33,34+31*lie,27+3*lie+Breath*.42,collieLine,2.4);
        if(lie>0){
            At(d,chest,-33+Breath*.45,lie);
            Path(d,"M0 -17 Q20 -29 44 -24 L39 -21 Q56 -22 66 -11 L58 -12 Q60 -2 52 6 L55 2 Q37 19 10 14Z",collieShade);
            Path(d,"M0 -16 Q18 -27 40 -22 L34 -18 Q52 -20 59 -11 L52 -10 Q48 3 33 6 L36 1 Q24 13 5 10Z",collieWhite);
            Path(d,"M15 19 Q41 25 69 12 L64 17 74 15 Q55 29 31 25 L37 24Z",collieLight);
            d.Pop();
        }
        At(d,chest,-33);
        d.PushTransform(new RotateTransform(-84*lie));
        if(Dressed)Jacket(d,0,-9,.69);
        Path(d,"M-27 -13 Q-33 -1 -18 14 L-19 7 Q-14 18 1 23 L-2 16 Q10 20 19 8 L18 14 Q32 5 27 -13 Q0 -33 -27 -13Z",collieWhite,collieLine,2);
        d.Pop();d.Pop();
        for(int s=-1;s<=1;s+=2){
            double px=hips+s*30*(1-lie)+lie*(s<0?-13:-7)+s*kick*4;
            double py=-12-(s<0?58:16)*lie+s*kick*4;
            if(lie>0){
                At(d,px,py,lie);
                d.PushTransform(new RotateTransform((s<0?19:-18)-kick*7));
                Path(d,"M0 -7 Q15 -7 19 -11 C39 -23 47 4 29 11 Q15 14 0 7Z",collieCoat,collieLine,2);
                Path(d,"M0 -6 L17 -8 L13 -4 L18 -1 Q13 2 18 9 L0 6Z",collieWhite);
                Path(d,"M17 -8 Q28 -17 34 -7 Q28 -11 23 -7 L25 -5Z",collieLight);
                d.Pop();d.Pop();
            }
            At(d,px,py,.74+.15*lie);
            d.PushTransform(new RotateTransform(lie*(s<0?-48:-88)+kick*10));
            ColliePaw(d);
            Pads(d,lie);
            d.Pop();d.Pop();
        }

        // 两只前爪都跟随鸭子的中心，先托住下沿，再收拢到两侧。
        var lower=new Point(start-17,-10);
        var upper=new Point(start+17,-10);
        lower+=(new Point(tx-16+squeeze*3,ty+9)-lower)*grip;
        upper+=(new Point(tx+17-squeeze*3,ty+2)-upper)*grip;
        var near=new Point(chest-17,-38+19*lie);
        var far=new Point(chest+17,-38-5*lie);
        CollieArm(d,far,upper-far,1,Dressed);
        CollieArm(d,near,lower-near,-1,Dressed);
        At(d,start+14*lie+6*squeeze,-53+20*lie+Breath+rock*2,1.04-.14*lie);
        d.PushTransform(new RotateTransform(-75*lie+rock*6+5*squeeze));
        if(mirrored)d.PushTransform(new ScaleTransform(-1,1));
        At(d,-50+4*lie,-66);
        CollieHead(d,false,squeeze>.68,4,2,false,Hat,false,0,Blink,Ear(-1),Ear(1));
        d.Pop();d.Pop();d.Pop();
        if(mirrored)d.Pop();

        if(appear>0){
            d.PushOpacity(appear);
            Oval(d,shadow,tx,1,22-9*hug,4-2*hug);
            At(d,tx,ty);
            d.PushTransform(new RotateTransform(rock*13-12*hug));
            d.PushTransform(new ScaleTransform(1-.09*squeeze,1+.04*squeeze));
            d.DrawDrawing(ToyArt.Plush);
            d.Pop();d.Pop();d.Pop();
        }
        At(d,lower.X,lower.Y,.9);
        d.PushTransform(new RotateTransform(-72*grip));
        ColliePaw(d);d.Pop();d.Pop();
        At(d,upper.X,upper.Y,.9);
        d.PushTransform(new RotateTransform(75*grip));
        ColliePaw(d);d.Pop();d.Pop();
        if(Effects && squeeze>.1)Heart(d,-9+5*rock,-92-8*squeeze,.9*squeeze);
    }

    void PlayRope(DrawingContext d,double t,double appear,bool mirrored)
    {
        double turn=Ease(t/.48)*(1-Ease((t-3.52)/.48));
        double hold=Ease((t-1.13)/.46)*(1-Ease((t-2.78)/.46));
        double dip=Ease((t-.45)/.68)*(1-Ease((t-3.24)/.68))*(1-hold);
        double shake=hold*Math.Sin((t-1.15)*15);
        double x=PlayStartX(PetAction.Rope);
        double face=Ease(t/.38)*(1-Ease((t-3.44)/.48));
        RunCollie(d,new Point(x,0),turn,0,0,0,dip,shake,face:face,mirrored:mirrored);
        if(appear<.001)return;
        double tx=x+49+hold*(8+3*shake),ty=-17+hold*(-30+Breath*.45+shake*4);
        d.PushOpacity(appear);
        Oval(d,shadow,x+49,1,48,4);
        At(d,tx,ty);
        // 绳圈比头部延迟一点甩动。
        d.PushTransform(new RotateTransform(hold*(-8+14*Math.Sin((t-1.26)*15))));
        d.PushTransform(new ScaleTransform(1+.055*shake,1-.08*shake));
        d.DrawDrawing(ToyArt.Tug);
        d.Pop();d.Pop();d.Pop();
        if(Effects && hold>.1){
            At(d,tx+57,ty,hold);
            Path(d,"M0 -15 Q10 -4 5 9 M11 -12 Q17 -5 14 3",null,orange,2.4);
            d.Pop();
        }
        d.Pop();
    }
}
