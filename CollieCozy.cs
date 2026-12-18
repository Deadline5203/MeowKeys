using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView
{
    internal bool Sweater;
    bool Dressed { get { return Sweater && Skin==BorderCollie; } }
    double chin;
    int backspaces,eraseTime;
    bool drooping;

    // 睡眠本身已经会下沉，抵消这部分高度，给鼻尖留出空间。
    double ChinDrop { get { return chin*(11-15*RestDepth); } }
    double Cover { get { return trick==Trick.Hide?Pulse(30,340,1640,460):0; } }
    double Peek { get { return trick==Trick.Hide?Pulse(790,265,1320,250):0; } }
    double Inhale { get { return trick==Trick.Sneeze?Pulse(0,400,430,125):0; } }
    double Sneeze { get { return trick==Trick.Sneeze?Pulse(425,115,550,210):0; } }
    double Sad {
        get {
            if(!drooping)return 0;
            return 1-Ease((unchecked(Now-eraseTime)-650)/450.0);
        }
    }

    void CollieKey(int key,int time)
    {
        // 只记连续退格次数与时刻，不接触输入的文字。
        backspaces=key!=8?0:unchecked(time-eraseTime)<560?Math.Min(2,backspaces+1):1;
        drooping=backspaces==2;
        eraseTime=time;
        chin=0;
    }
    void StepCozy(int ms)
    {
        if(drooping && (unchecked(Now-eraseTime)>=1100 || Petting || Sleeping || mood!=WordMood.None)){
            drooping=false;
            InvalidateVisual();
        }
        // 两次外出之间靠在键盘上，第二轮结束后再趴到睡着。
        bool rest=Skin==BorderCollie && Board && !Paused && !PlayingAway && !PlayingTogether && !Picked &&
            !Performing && !swatting && !Petting && !feedingNow && !Keys.StillHeld &&
            ((QuietHours && Idle>=6500) || (Idle>=22000 && Idle<32500) || Idle>=47000);
        double target=rest?1:0;
        if(chin==target)return;
        chin+=(target-chin)*(1-Math.Exp(-ms/(rest?320.0:95.0)));
        if(Math.Abs(chin-target)<.008)chin=target;
        InvalidateVisual();
    }

    Vector CoverOffset(int side,double restX,double restY)
    {
        double peek=side==-trickSide?Peek:0;
        return new Vector(side*(14-restX+peek*10),53+side*3-restY+peek*27)*Cover;
    }

    void SadFace(DrawingContext d)
    {
        d.PushOpacity(Sad);
        // 下垂的嘴角和将落未落的泪珠，眼睛仍跟随低头动作。
        Oval(d,collieWhite,46,66,11.6,7.4);
        Path(d,"M40 67 Q46 62 52 69",null,collieLine,1.8);
        for(int i=-1;i<=1;i+=2){
            At(d,i<0?37:63,(i<0?42:48)+1.5*Math.Sin(unchecked(Now-eraseTime)*.012));
            Oval(d,iceKey,0,0,3.8,1.8,ocean,.75);
            Oval(d,white,-1,-.5,1,.65);
            d.Pop();
        }
        d.Pop();
    }

    void TrickBurst(DrawingContext d,double x,double y)
    {
        if(trick==Trick.Hide){
            if(Peek>.05)Heart(d,x-trickSide*49,y-52-6*Peek,.84*Peek);
            return;
        }
        double p=Unit((TrickAge-475)/470.0);
        if(p<=0 || p>=1)return;
        d.PushOpacity(Math.Sin(Math.PI*p));
        for(int i=0;i<6;i++){
            int sign=i%2==0?1:-1;
            At(d,x-4+sign*(13+(55+3*i)*p),y-12+(i-2)*11*p+10*p*p,.72+.07*i);
            d.PushTransform(new RotateTransform(-90*sign+9*i));
            Path(d,"M0 -6 Q-6 3 0 3 Q6 3 0 -6Z",iceKey,collieLine,1);
            Oval(d,white,-.7,0,.8,1);
            d.Pop();d.Pop();
        }
        d.Pop();
    }

    // 梦泡每六秒换一个玩具。避开窗口边缘，也不盖住脸。
    bool Dream(DrawingContext d,double center,double width,bool lying=false)
    {
        if(!Sleeping || Paused || !Effects || Skin!=BorderCollie)return false;
        int elapsed=Idle-60000;
        double t=elapsed%6000/6000.0;
        double appear=Ease(t*7)*(1-Ease((t-.84)*7));
        if(appear<.01)return false;
        double sign=width-center>=center?1:-1;
        double room=sign==1?width-center:center;
        double size=Math.Min(1,(room-39)/45);
        if(size<.4)return false;
        double x=center+sign*Math.Min(69,room-24*size);
        double y=28+3*Math.Sin(t*Math.PI*4);
        if(lying){
            // 侧卧时梦泡放在尾巴上方，给翻身时抬起的四只爪子留出空间。
            sign=1;
            size=Math.Min(.87,width/300);
            x=Math.Min(width-26*size,center+171);
            y=23+2*Math.Sin(t*Math.PI*4);
        }
        d.PushOpacity(appear);
        At(d,x,y,size*(.72+.28*appear));
        Oval(d,white,-sign*19,24,2.3,2.3,cocoa,1);
        Oval(d,white,-sign*14,18,4,4,cocoa,1.1);
        Oval(d,white,0,0,22,18,cocoa,1.5);
        bool duck=(elapsed/6000)%2==0;
        At(d,0,1-3*Math.Abs(Math.Sin(t*3*Math.PI)),duck?.58:.49);
        d.PushTransform(new RotateTransform(duck?15*Math.Sin(t*12):t*360));
        d.DrawDrawing(duck?ToyArt.Plush:ToyArt.Football);
        d.Pop();d.Pop();d.Pop();d.Pop();
        return true;
    }

    // 照片里的海军蓝、奶白和姜黄条纹。先画肩部，再让胸前的白毛盖住衣领内侧。
    static class Wool
    {
        internal static readonly Brush Navy=Ink("193759"), Denim=Ink("326287"), Sky=Ink("80B5C9"),
            Milk=Ink("FFF2D4"),Honey=Ink("F6BA50");
        internal static readonly Brush Stripes=Knit();
        static Brush Knit(){
            var pattern=new DrawingGroup();
            using(var d=pattern.Open()){
                d.DrawRectangle(Denim,null,new Rect(0,0,12,23));
                Path(d,"M0 0 H12 V4 L6 6 0 4Z",Navy);
                Path(d,"M0 5 L6 7 12 5 V9 L6 11 0 9Z",Sky);
                Path(d,"M0 11 L6 13 12 11 V19 L6 21 0 19Z",Milk);
                Path(d,"M0 14 L6 16 12 14 V17 L6 19 0 17Z",Honey);
                Path(d,"M0 20 L6 22 12 20 V23 H0Z",Navy);
            }
            var brush=new DrawingBrush(pattern){TileMode=TileMode.Tile,ViewportUnits=BrushMappingMode.Absolute,
                Viewport=new Rect(0,0,12,23)};
            brush.Freeze();
            return brush;
        }
    }
    static void Jacket(DrawingContext d,double x,double y,double size)
    {
        At(d,x,y,size);
        Path(d,"M-46 28 Q-49 12 -39 2 Q-32 -4 -19 2 L0 13 19 2 Q32 -4 39 2 Q49 12 46 28 " +
            "L37 38 -37 38Z",Wool.Stripes,collieLine,2);
        for(int side=-1;side<=1;side+=2){
            d.PushTransform(new ScaleTransform(side,1));
            Path(d,"M22 2 Q38 -8 43 6 Q29 14 24 26 L15 20Z",Wool.Denim,Wool.Navy,1.7);
            Path(d,"M24 4 Q32 0 39 4 M26 8 L31 6",null,Wool.Sky,1.6);
            d.Pop();
        }
        d.Pop();
    }
}
