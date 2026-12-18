using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView
{
    internal Action<Interaction> OnInteraction;
    enum Trick { None, Nose, Ear, Five, Surprise, Song, Sneeze, Hide }
    Trick trick;
    int trickAt, trickSide, taps;
    double pant, pantPhase;
    int TrickAge { get { return Math.Max(0,unchecked(Now-trickAt)); } }
    bool Performing { get { return trick!=Trick.None; } }
    double Pulse(int start,int rise,int fall,int fade)
    {
        int t=TrickAge;
        return Ease((t-start)/(double)rise)*(1-Ease((t-fall)/(double)fade));
    }
    double HugDuck { get { return trick==Trick.Surprise?Pulse(90,420,1660,420):0; } }
    double Singing { get { return trick==Trick.Song?Pulse(0,260,1650,330):0; } }
    double HighFive(int side)
    {
        return trick==Trick.Five && side==trickSide?Pulse(0,205,515,320):0;
    }

    // ReleasePet 已排除拖拽。横坐标以宠物为中心，纵坐标从窗口顶部起算，均已扣除缩放。
    internal void TouchPet(int time,double dx,double y,int heldMs=0)
    {
        int side=dx<0?-1:1;
        int forehead=0;
        Trick hit=Trick.None;
        bool available=Skin==BorderCollie && !Game && !Roam && !Sleeping && !feedingNow && !Locked;
        if(available){
            double x=dx-(Board?lean:LookX*1.5);
            side=x<0?-1:1;
            double ax=Math.Abs(x);
            double drop=Board?ChinDrop+15*RestDepth:14*RestDepth;
            if(Board)drop+=(7+askY-drop)*ask-6*Listening;
            double nose=Board?65+drop:61;
            if(AskingForPat && heldMs<600 && ax<24 && y>=nose+5 && y<=95){
                Pat(time,side);
                if(OnInteraction!=null)OnInteraction(Interaction.Pat);
                return;
            }
            if(Math.Abs(x+4)<=16 && Math.Abs(y-nose)<=14)hit=heldMs>=600?Trick.Sneeze:Trick.Nose;
            else if(ax>=16 && ax<=54 && y>=5+drop && y<=43+drop)hit=Trick.Ear;
            else if(Math.Abs(ax-(Board?32-13*chin:28))<=17 && Math.Abs(y-(Board?90+6*chin:80))<=15)hit=Trick.Five;
            else if(ax<=46 && y>=5 && y<60+drop){
                if(OnInteraction!=null)OnInteraction(Interaction.Pat);
                forehead=patted && unchecked(time-patAt)<850?taps+1:1;
                if(forehead==5)hit=Trick.Hide;
            }
        }
        if(hit==Trick.None){
            Pat(time,Math.Abs(dx)<10?0:Math.Sign(dx));
            taps=forehead;
            return;
        }
        // 连点只比较部位与间隔。交替摸耳要换边，第三下触发后重新计数。
        bool next=hit==trick && unchecked(time-trickAt)<850 && (hit!=Trick.Ear || side!=trickSide);
        taps=next?Math.Min(3,taps+1):1;
        if(taps==3 && hit==Trick.Nose)hit=Trick.Surprise;
        if(taps==3 && hit==Trick.Ear)hit=Trick.Song;
        if(hit==Trick.Five && OnInteraction!=null)OnInteraction(Interaction.Five);
        if(hit==Trick.Surprise){
            if(Board)duckBed=true;
            if(OnInteraction!=null)OnInteraction(Interaction.Duck);
            Discover(11);
        }
        if(hit==Trick.Song)Discover(12);
        if(hit==Trick.Sneeze)Discover(13);
        if(hit==Trick.Hide)Discover(14);
        StartTrick(hit,side,time);
    }
    void StartTrick(Trick action,int side,int time)
    {
        trick=action;trickSide=side;trickAt=time;
        started=true;
        nearFace=true;lastInput=time;
        swatting=missed=patted=bouncing=false;
        affection=armLift=pant=0;
        drooping=false;backspaces=0;
        pose=nextAction=Reaction=0;
        mood=WordMood.None;
        InvalidateVisual();
    }
    void StopTrick()
    {
        trick=Trick.None;taps=0;
    }
    void StepTrick(int ms)
    {
        if(Performing){
            int duration=trick==Trick.Surprise?2100:trick==Trick.Song?2000:
                trick==Trick.Hide?2150:trick==Trick.Sneeze?1400:1000;
            if(Skin!=BorderCollie || Paused || Picked || feedingNow || TrickAge>=duration){
                StopTrick();
                InvalidateVisual();
            }
        }
        // 连打期间用连续相位，避免每次按键都把吐舌动作重置到第一帧。
        bool canPant=Skin==BorderCollie && !Performing && !Petting && !Sleeping && !drooping && mood==WordMood.None;
        double target=0;
        if(canPant && Board && ActiveFace)target=Reaction==5?1:Reaction==1?.7:0;
        if(canPant && !Board && Frenzy)target=1;
        if(pant==0 && target==0)return;
        pant+=(target-pant)*(1-Math.Exp(-ms/(target>0?75.0:110.0)));
        pantPhase=(pantPhase+ms*.016)%(2*Math.PI);
        if(pant<.01 && target==0)pant=pantPhase=0;
        InvalidateVisual();
    }

    double TrickTilt {
        get {
            if(EggActive)return EggTilt;
            if(trick==Trick.Ear)return trickSide*12*Pulse(0,220,490,395);
            if(trick==Trick.Song)return Math.Sin(TrickAge*.0065)*10*Singing;
            if(trick==Trick.Surprise)return -8*HugDuck;
            if(trick==Trick.Hide)return -8*Peek;
            if(trick==Trick.Sneeze)return -6*Inhale+8*Sneeze;
            return 0;
        }
    }
    double TrickBob {
        get {
            if(EggActive)return EggBob;
            if(trick==Trick.Sneeze)return -6*Inhale+12*Sneeze-3*Pulse(665,130,850,300);
            if(trick==Trick.Hide)return 4*Cover-5*Peek;
            if(trick==Trick.Nose)return 5*Pulse(0,110,130,160)-4*Pulse(195,185,400,340);
            if(drooping)return 8*Sad;
            return -4*HighFive(trickSide)-5*HugDuck-(4+3*Math.Sin(TrickAge*.014))*Singing;
        }
    }

    // 在头部局部坐标中绘制，舌头、眼睛和耳朵随原画一起歪头。
    void ExpressCollie(DrawingContext d,bool sleepy,bool happy,double gaze,double gazeY,
        bool surprised,bool yawn,int expression,double blink)
    {
        double flick=trick==Trick.Ear?Math.Sin(TrickAge*.026)*Pulse(0,120,400,470):0;
        double left=Ear(-1)+(trickSide==-1?flick:0)+pant*.54*Math.Sin(pantPhase);
        double right=Ear(1)+(trickSide==1?flick:0)+pant*.54*Math.Sin(pantPhase-1.3);
        double fold=Sad+Cover*.65+Sneeze*.9-Inhale*.45;
        left=ClampTo(left+fold,-.8,1.15);
        right=ClampTo(right+fold,-.8,1.15);
        double lick=trick==Trick.Nose?Pulse(105,175,320,210):0;
        double wink=trick==Trick.Ear?Pulse(40,110,405,225):0;
        if(Performing){
            blink=0;expression=0;
            happy=lick>.62 || HighFive(trickSide)>.74 || Singing>.55 || HugDuck>.84 ||
                Sneeze>.18 || (Cover>.5 && Peek<.32);
            if(Peek>.32)wink=1;
        }
        if(Sad>0){happy=false;expression=0;gaze*=.25;gazeY=4*Sad;}
        double listen=Listening;
        right+=Scratch*.42+ScratchBeat*.4;
        if(listen>0){
            left=-1.55*listen;right=-.98*listen;
            gaze+=(-4-gaze)*listen;gazeY+=(-4-gazeY)*listen;
            surprised=listen>.48;
            blink*=1-listen;
        }
        if(ask>0){
            gaze*=1-ask;gazeY+=(-5-gazeY)*ask;
            blink*=1-ask;
        }
        if(Drowsy>0){
            // 每轮换一只眼偷看，避免指针扫过中心时左右眼来回切换。
            double shut=Drowsy,glance=Glance;
            blink=shut*(1-glance);
            wink=(Idle<47000?-1:1)*shut;
            gazeY=-3*glance;
            CollieHead(d,false,false,gaze,gazeY,false,Hat,false,0,blink,left,right,wink);
            return;
        }
        double eye=wink*trickSide;
        if(PlayingTogether){
            happy=replied && !pulling;
            if(Together==PlayKind.Ball && replied){
                gaze=ClampTo((ToyCenter.X-TogetherHead)*.1,-4,4);
                gazeY=ClampTo((ToyCenter.Y-57)*.15,-4,4);
                happy=Response>=1120;
            }
            if(Together==PlayKind.Duck)eye=grip;
            if(pulling)left=right=.72;
        }
        if(EggActive && EggMotion>0){
            double amount=EggMotion;
            expression=0;
            happy=(egg==Egg.Duck || egg==Egg.SelectAll || egg==Egg.Helmet) && amount>.4;
            if(egg==Egg.Switch){gaze=5*amount*Math.Sin(EggAge*.009);surprised=amount>.4;}
            if(egg==Egg.Desktop)surprised=EggAge>525 && EggAge<900;
            if(egg==Egg.Panic)blink=Math.Max(blink,Interval(EggAge,260,120,710,160));
            if(egg==Egg.Notebook || egg==Egg.Print)gazeY=4*amount;
            if(egg==Egg.Cut){left-=amount;right+=.48*amount;}
            if(egg==Egg.Save)eye=Interval(EggAge,190,100,470,170);
            if(egg==Egg.Find){
                gaze+=(4*Math.Sin(EggAge*.009)-gaze)*amount;
                gazeY+=(-3-gazeY)*amount;
                left-=amount;right-=.7*amount;
            }
            if(egg==Egg.Copy || egg==Egg.Paste)left-=.95*amount;
        }
        bool helmet=egg==Egg.Helmet && EggMotion>.03;
        CollieHead(d,sleepy,happy,gaze,gazeY,surprised,helmet?0:Hat,yawn,expression,blink,left,right,eye);
        if(helmet){
            At(d,53,10+6*EggMotion,1.5*EggMotion);
            d.PushTransform(new RotateTransform(12));
            Helmet(d);d.Pop();d.Pop();
        }
        if(sleepy)return;
        if(Sad>0)SadFace(d);
        if(Sneeze>.1 || Inhale>.2)Oval(d,collieLine,46,65,6,4+3*Inhale);
        if(pant>.01){
            At(d,46,65);
            d.PushTransform(new RotateTransform(10+5*Math.Sin(pantPhase)));
            d.PushTransform(new ScaleTransform(1,pant*(.85+.18*Math.Sin(pantPhase))));
            Path(d,"M-5 0 Q0 -2 5 0 L5 7 C5 14 -5 14 -5 7Z",pink,collieLine,1.25);
            Path(d,"M-1 0 L0 5",null,rose,1.3);
            Path(d,"M-3 6 Q-3 9 -1 9",null,blush,1);
            d.Pop();d.Pop();d.Pop();
        }
        if(lick>.01){
            At(d,46,67);
            d.PushTransform(new RotateTransform(13*Math.Sin((TrickAge-155)*.012)));
            d.PushTransform(new ScaleTransform(1,lick));
            Path(d,"M-4 0 Q-7 -6 -4 -13 C-3 -18 7 -17 6 -11 Q3 -6 4 0 Q0 4 -4 0Z",pink,collieLine,1.1);
            Path(d,"M-2 -11 Q0 -15 3 -13",null,blush,1.6);
            d.Pop();d.Pop();d.Pop();
        }
        if(Singing>.02){
            double beat=.5+.5*Math.Sin(TrickAge*.015);
            Oval(d,collieLine,46,66,6.8*Singing,(4+3*beat)*Singing);
            Oval(d,pink,46,68+beat,3.7*Singing,1.6*Singing);
        }
    }
    // 玩具在两只爪子下层。击掌时爪垫和击掌光点随同一只前爪移动。
    void TrickProps(DrawingContext d,double x,double y)
    {
        double hug=HugDuck;
        if(hug>.01){
            At(d,x,y+13-hug*31,.85*hug);
            d.PushTransform(new RotateTransform(11*Math.Sin(TrickAge*.01)));
            d.DrawDrawing(ToyArt.Plush);
            d.Pop();d.Pop();
        }
        if(!Effects || !Performing)return;
        if(trick==Trick.Sneeze || trick==Trick.Hide)TrickBurst(d,x,y);
        if(trick==Trick.Song){
            for(int i=0;i<5;i++){
                double p=Unit((TrickAge-130-i*298)/650.0);
                if(p<=0 || p>=1)continue;
                double side=i%2==0?-1:1;
                At(d,x+side*(48+10*p),y-20-38*p,Math.Sin(Math.PI*p)*.9);
                d.PushTransform(new RotateTransform(side*13));
                Brush note=i%2==0?ocean:cherry;
                Path(d,"M-1 1 V-13 L9 -10 V-5 L2 -8 V1Z",note,cocoa,1.35);
                Oval(d,note,-3,1,5,3.8,cocoa,1.35);
                d.Pop();d.Pop();
            }
        }
        if(hug>.2){
            for(int i=-1;i<=1;i+=2){
                double p=Unit((TrickAge-(i<0?400:680))/1100.0);
                if(p>0 && p<1)Heart(d,x+i*(44+p*7),y-29-p*36,.8*Math.Sin(Math.PI*p));
            }
        }
        if(trick==Trick.Ear || trick==Trick.Nose){
            double pop=Pulse(190,150,420,360);
            if(pop>.01)Star(d,x+trickSide*54,y-41-13*pop,.95*pop,gold);
        }
    }
    static void FiveSpark(DrawingContext d,double lift)
    {
        if(lift<.08)return;
        for(int i=-1;i<=1;i++){
            d.PushTransform(new RotateTransform(i*45));
            Path(d,"M0 -14 L0 -19",null,gold,2.8);
            d.Pop();
        }
    }
}
