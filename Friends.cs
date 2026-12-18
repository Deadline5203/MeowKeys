using System;
using System.Windows;
using System.Windows.Media;
internal sealed partial class PanelView
{
    internal readonly Activity Stats=new Activity();
    internal bool Roam, Game, Picked, Walking, Falling, Effects=true, ShowMouse=true, ShowKeys=true;
    internal double LookX,LookY,Stride,Squash;
    internal bool FollowPointer=true, WordEffects=true;
    internal enum WordMood { None, Love, Laugh, Nuzzle }
    internal WordMood mood;
    int moodAt;
    double MoodTime { get { return Unit(unchecked(Now-moodAt)/1550.0); } }
    double MoodTilt { get { return mood==WordMood.Nuzzle?Math.Sin(MoodTime*Math.PI*3)*11:0; } }
    double MoodBob { get { return mood==WordMood.Laugh?-Math.Abs(Math.Sin(MoodTime*Math.PI*6))*5:0; } }
    bool MoodHappy { get { return mood==WordMood.Nuzzle || mood==WordMood.Love; } }
    int MoodFace { get { return mood==WordMood.Love?6:mood==WordMood.Laugh?7:0; } }
    static int KeywordEnd(string phrase,string word)
    {
        int index=phrase.LastIndexOf(word,StringComparison.Ordinal);
        return index<0?0:index+word.Length;
    }
    void RespondTo(string phrase,int added,int time)
    {
        int love=Math.Max(KeywordEnd(phrase,"爱你"),KeywordEnd(phrase,"喜欢你"));
        int laugh=KeywordEnd(phrase,"哈哈");
        int rub=KeywordEnd(phrase,"摸摸");
        if(Math.Max(love,Math.Max(laugh,rub))<=phrase.Length-added)return;
        mood=rub>laugh && rub>love?WordMood.Nuzzle:laugh>love?WordMood.Laugh:WordMood.Love;
        moodAt=time;
    }
    void DrawMood(DrawingContext d,double x,double y,double distance)
    {
        if(mood==WordMood.None || !Effects)return;
        double t=MoodTime;
        d.PushOpacity(Unit(t*8)*Unit((1-t)*5));
        for(int i=0;i<2;i++){
            double sign=i==0?-1:1;
            double px=x+sign*(distance+3*Math.Sin(t*9+i)),py=y+12*i-13*t;
            if(mood==WordMood.Laugh){
                At(d,px,py,1);
                d.PushTransform(new ScaleTransform(sign,1));
                Path(d,"M0 0 L7 -6 M3 6 L12 5",null,rose,3);
                d.Pop();d.Pop();
            }
            else if(mood==WordMood.Love)Heart(d,px,py,.7+.15*Math.Sin(t*12+i));
            else Star(d,px,py,.85,gold);
        }
        d.Pop();
    }
    internal void AimAt(double dx,double dy,double seconds)
    {
        if(PlayingTogether)return;
        if(Skin==BorderCollie)StrokeHead(dx,dy);
        Approach(dx,dy,seconds);
        if(Board && Skin==BorderCollie)RequestPat(dx,dy,seconds);
        // A direction vector keeps the gaze responsive even when the cursor
        // is far away. A soft centre prevents jitter right over the nose.
        double distance=Math.Sqrt(dx*dx+dy*dy+78*78);
        double ax=FollowPointer && !Sleeping?5.2*dx/distance:0;
        double ay=FollowPointer && !Sleeping?3.8*dy/distance:0;
        double k=1-Math.Exp(-seconds/.065);
        double mx=(ax-LookX)*k,my=(ay-LookY)*k;
        LookX+=mx;LookY+=my;
        if(!Board && !Sleeping && (Math.Abs(mx)+Math.Abs(my)>.01))InvalidateVisual();
    }
    internal int Skin,Hat,Tier,Milestone;
    int patAt,printAt,keyAt,mouseAt,wheelAt;
    bool patted,printed,keyOn,mouseOn,wheelOn;
    internal bool Petting {get{return patted && unchecked(Now-patAt)<950;}}
    internal bool CanWalk {get{return !Paused && !Picked && !Petting && Idle>=2300 && Idle<30000;}}
    bool Yawn {get{return QuietHours && Idle>=6200 && Idle<7700 || Idle>=27600 && Idle<29300 || Idle>=57900 && Idle<59300;}}
    static readonly Brush charcoal=Ink("474051"),slate=Ink("918193"),tan=Ink("DB713A"),
        cinnamon=Ink("EF995B"),cherry=Ink("FF667E"),night=Ink("252334"),ice=Ink("E2DBFB"),dim=Ink("786D89");
    static readonly Brush rainbow=BuildRainbow();
    static Brush BuildRainbow(){
        var b=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(1,.2)};
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)blush).Color,0));
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)vanilla).Color,.33));
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)blue).Color,.67));
        b.GradientStops.Add(new GradientStop(((SolidColorBrush)lilac).Color,1));
        b.Freeze();return b;
    }
    static Brush Fur(int i){return i==1?orange:i==2?charcoal:i==3?cinnamon:paper;}
    internal void Signal(int code,int t)
    {
        if(code>=256){wheelAt=t;wheelOn=true;}
        else if(code<=6){mouseAt=printAt=t; mouseOn=true; printed=Effects;}
        else {keyAt=t;keyOn=true;}
        if(Game || printed) InvalidateVisual();
    }
    internal void Pat(int t,int side=0)
    {
        StopTrick();
        WakeStretch(t);
        WakeUp(t);
        pats=feedingNow?0:patted && unchecked(t-patAt)<850?Math.Min(3,pats+1):1;
        patSide=side;
        missed=swatting=false;
        lastCuddle=t;patAt=t;patted=true;lastInput=t;started=true;
        InvalidateVisual();
    }
    void ResetLife()
    {
        ResetDaily();
        StopTrick();pant=pantPhase=0;
        chin=0;backspaces=0;drooping=false;
        swatting=nearFace=missed=false;alert=wakeDepth=armLift=affection=patPhase=0;
        twitchSide=nextTwitch=pats=patSide=0;
        Walking=Falling=patted=printed=keyOn=mouseOn=wheelOn=false;
        Tier=0;Squash=0;LookX=LookY=0;
    }
    void UpdateLife(int old)
    {
        bool active=patted||printed||Tier!=0||keyOn||mouseOn||wheelOn;
        if(unchecked(Now-patAt)>950)patted=false;
        if(unchecked(Now-printAt)>450)printed=false;
        if(unchecked(Now-Milestone)>1400)Tier=0;
        if(unchecked(Now-keyAt)>700)keyOn=false;
        if(unchecked(Now-mouseAt)>700)mouseOn=false;
        if(unchecked(Now-wheelAt)>700)wheelOn=false;
        if(Board)return;
        if(Picked || Falling || Walking || Squash>0 || active || (old/100!=Now/100 && (Game || !Sleeping))) InvalidateVisual();
    }
    static void Heart(DrawingContext d,double x,double y,double size)
    {
        At(d,x,y,size);
        Path(d,"M0 8 C-22 -6 -5 -14 0 -6 C5 -14 22 -6 0 8Z",cherry,cocoa,1.6);
        Path(d,"M-7 -3 Q-6 -6 -4 -5",null,white,1.6);
        d.Pop();
    }
    static void Dress(DrawingContext d,int hat)
    {
        if(hat==1){
            At(d,76,21);
            d.PushTransform(new RotateTransform(21));
            Path(d,"M0 0 Q-23 -23 -16 4 Q-15 14 0 3 Q17 16 17 1 Q20 -19 0 0Z",cherry,cocoa,2.4);
            Oval(d,blush,0,1,5,5,cocoa,2);d.Pop();d.Pop();
        }
        if(hat==2){
            Path(d,"M27 24 Q27 3 51 3 Q70 3 73 24Z",mint,cocoa,2.5);
            Oval(d,gold,50,4,4,3,cocoa,1.5);
            Box(d,blue,25,20,52,10,5,cocoa,2.2);
            Star(d,50,13,.72,gold);
        }
        if(hat==4){
            Path(d,"M35 23 L31 6 L42 13 L50 2 L58 13 L69 6 L65 23 Z",gold,cocoa,2.2);
            Box(d,vanilla,34,20,32,6,3,cocoa,1.8);Oval(d,cherry,50,16,3,3,cocoa,1.1);
        }
        if(hat==3){
            Path(d,"M13 40 L87 40 M43 44 Q50 40 57 44",null,cocoa,3);
            for(int x=30;x<=70;x+=40){
                At(d,x,44);Box(d,night,-14,-6,28,17,7,cocoa,2);
                Path(d,"M-10 2 L-5 -3 M-5 4 L2 -3",null,ice,2);d.Pop();
            }
        }
    }
    internal static DrawingImage Portrait(int skin,int hat){
        var group=new DrawingGroup();
        using(var d=group.Open())Cat(d,false,false,0,false,skin,hat);
        group.Freeze(); return new DrawingImage(group);
    }
    void Fire(DrawingContext d){
        for(int j=0;j<2;j++){
            At(d,j==0?14:118,94,.78+.09*Math.Sin(Now*.028+j));
            Path(d,"M0 0 Q-15 -3 -9 -24 L-4 -16 Q2 -24 1 -36 Q22 -4 0 0Z",cherry,cocoa,2);
            Path(d,"M0 -2 Q-8 -5 1 -18 Q11 -5 0 -2Z",gold);
            d.Pop();
        }
    }
    void Body(DrawingContext d)
    {
        if(Skin==BorderCollie){CollieBody(d);return;}
        bool sleep=Sleeping&&!Picked;
        double w=Walking?Math.Sin(Stride):0;
        double hang=Picked?Math.Sin(Now*.009):0;
        double stretch=Picked?1.12:Falling?1.06:1-Squash*.15;
        double roll=sleep?Math.Min(1,(Idle-60000)/930.0):0;
        if(Paused)roll=0;
        double settle=Picked?0:Ease((Idle-30000)/1100.0);
        d.PushTransform(new ScaleTransform(1+(1-stretch)*.4,stretch,66,107));
        d.PushTransform(new RotateTransform(7*hang+2*w,66,20));
        d.PushTransform(new TranslateTransform(0,-Math.Abs(w)*3));
        if(Skin!=4){
            At(d,83,86,.74);
            Tail(d,Walking?.8:0);
            d.Pop();
        }
        if(roll>.01){
            At(d,66,75+Math.Sin(Now*.002)*1.8);
            d.PushTransform(new RotateTransform((1-roll)*(-28)));
            d.PushTransform(new ScaleTransform(.78,.78));
            Oval(d,Fur(Skin),30,2,43,34,cocoa,3);
            Oval(d,cream,28,3,27,22);
            At(d,-77,-46);d.PushTransform(new RotateTransform(-20*roll,48,45));
            Cat(d,true,false,0,false,Skin,Hat);d.Pop();d.Pop();
            for(int i=0;i<4;i++){
                double x=i<2?15:57,y=i%2==0?-18:19;
                Oval(d,paper,x,y,11,9,cocoa,2.8);Paw(d,x,y,.56,pink);
            }
            d.Pop();d.Pop();d.Pop();
        }else{
            for(int i=0;i<2;i++){
                double side=i==0?-1:1;
                At(d,66+side*(15+hang*4),96+side*w*3+(Picked?4:0));
                d.PushTransform(new RotateTransform(-side*14+hang*22+w*side*18));
                Box(d,Fur(Skin),-8,-13,16,25,7,cocoa,2.6);
                Oval(d,paper,0,8,9,6,cocoa,2.4);
                d.Pop();d.Pop();
            }
            Oval(d,Fur(Skin),66,81,31+settle*10,22+settle*2,cocoa,2.7);
            Oval(d,cream,66,84,18,14);
            Path(d,"M44 70 Q66 82 88 70",null,rose,5);
            Oval(d,gold,66,77,5,5,cocoa,1.5);
            double s=.9;
            At(d,21+LookX+Cuddle*6,6+settle*17+Math.Sin(Now*.003)*1.5+LookY*.75,s);
            d.PushTransform(new RotateTransform(2*w+Cuddle*10+MoodTilt+LookX,50,45));
            Cat(d,Yawn,MoodHappy || Petting,LookX,Picked,Skin,Hat,LookY,Yawn,MoodFace,Picked?0:Blink,Ear(-1),Ear(1));
            d.Pop();d.Pop();
            for(int i=0;i<2;i++){
                double side=i==0?-1:1;
                At(d,66+side*27,78+settle*15);
                d.PushTransform(new RotateTransform(-side*(Picked?42:20)+hang*20-w*side*23));
                Box(d,Fur(Skin),-7,-7,15,22,7,cocoa,2.2);
                Oval(d,paper,0,10,8,6,cocoa,2.2);d.Pop();d.Pop();
            }
        }
        d.Pop();d.Pop();d.Pop();
        if(sleep){
            for(int i=0;i<3;i++){
                double p=(Idle*.00045+i/3.0)%1;
                Label(d,this,"Z",98+p*22,51-p*38,11+8*p,edge,20);
            }
        }
    }
    void Extras(DrawingContext d){
        DrawMood(d,66,32,55);
        if(Puzzled>0){
            d.PushOpacity(Puzzled);
            Label(d,this,"?",66+53*swatSide,22-7*Puzzled,23,cocoa,24);
            d.Pop();
        }
        if(Petting && !feedingNow){
            double f=Math.Max(0,unchecked(Now-patAt)/950.0);
            d.PushOpacity(Math.Min(1,(1-f)*4));
            Heart(d,112+4*Math.Sin(f*6),39-f*27,.8+.1*pats);
            if(pats>=2)Heart(d,18,40-f*28,.8);
            if(pats>=3){
                Heart(d,124,54-f*26,.58);
                Heart(d,8,61-f*24,.55);
            }
            d.Pop();
        }
        if(!Board && printed && Effects){
            double f=Math.Max(0,unchecked(Now-printAt)/450.0);
            d.PushOpacity(Math.Max(0,1-f*f));At(d,65,95-12*f,.7+.45*f);
            Oval(d,cream,0,0,14,14,edge,1.7);Paw(d,0,0,.9,rose);d.Pop();d.Pop();
        }
        if(Tier>0){
            double f=Math.Max(0,unchecked(Now-Milestone)/1400.0);
            d.PushOpacity(Math.Max(0,Math.Min(1,(1-f)*4)));
            for(int i=0;i<(Tier>=100?15:7);i++){
                double a=(i*2.4+f*2),x=66+56*Math.Cos(a),y=55+41*Math.Sin(a);
                if(Tier==50 || Tier>=100 && i%2==0)Heart(d,x,y,.65);
                else Star(d,x,y,.86,Tier>=30?lilac:gold);
            }
            Box(d,Tier>=100?rainbow:Tier>=50?blush:Tier>=30?lilac:vanilla,34,2,65,19,9,cocoa,1.7);
            Label(d,this,Tier+" 连击",66,11.5,12,cocoa,60);d.Pop();
        }
    }
    void DrawGame(DrawingContext d)
    {
        Box(d,night,1,1,288,58,16,dim,1.5);
        At(d,9,10,.49); Cat(d,Paused,Frenzy,0,false,Skin,Hat);d.Pop();
        Label(d,this,Paused?"已暂停":Trail.Current==""?(Locked?"已锁定":"等待输入"):Trail.Current,123,19,16,white,122);
        for(int i=0;i<3;i++){
            bool enabled=i==0?ShowKeys:ShowMouse;
            bool live=i==0?keyOn:i==1?mouseOn:wheelOn;
            Brush b=!enabled?dim:live?mint:i==2&&!Wheel?rose:ice;
            Oval(d,b,66+i*42,42,3.2,3.2);
            Label(d,this,i==0?"键盘":i==1?"鼠标":"滚轮",84+i*42,42,10,b,24,false);
        }
        Box(d,dim,190,10,1,40,0);
        Label(d,this,"APM",215,20,11,ice,27);
        Label(d,this,"CPS",215,40,11,ice,27);
        Label(d,this,Stats.Apm.ToString(),257,20,15,blue,44);
        Label(d,this,Stats.Cps.ToString(),257,40,15,vanilla,44);
    }
}
