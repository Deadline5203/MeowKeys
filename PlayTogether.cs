using System;
using System.Windows;
using System.Windows.Media;

internal enum PlayKind { None, Ball, Duck, Tug, Belly }

internal sealed partial class PanelView
{
    internal bool AutoInvite;
    internal PlayKind Together;
    internal bool PlayingTogether {get{return Together!=PlayKind.None;}}
    internal bool CanPlayHit {get{return PlayingTogether || BellyUp;}}
    int playStart,replyAt,invites;
    bool offered,replied,pulling,guarding;
    double grip,pull,pullTarget,startX;
    int PlayElapsed {get{return Math.Max(0,unchecked(Now-playStart));}}
    int Response {get{return replied?Math.Max(0,unchecked(Now-replyAt)):0;}}
    bool BellyUp {
        get {
            if(!DailyBoard || !Sleeping || bowing || Locked)return false;
            int t=(Idle-60000)%28000;
            return t>=12900 && t<=23600;
        }
    }
    double BellyKick {get{return Together==PlayKind.Belly && replied?Interval(Response,0,110,890,370):0;}}
    internal void EndTogether()
    {
        Together=PlayKind.None;
        pulling=guarding=replied=false;
        grip=pull=pullTarget=0;
        InvalidateVisual();
    }
    internal void BeginTogether(PlayKind kind,int time,bool manual)
    {
        EndTogether();
        if(!Board || Skin!=BorderCollie || Locked || Paused || Game || Picked || PlayingAway)return;
        StopTrick();
        pose=0;ask=hoverTime=0;
        bowing=swatting=missed=brushing=patted=false;
        chin=0;
        Together=kind;playStart=time;
        if(manual){
            Now=time;started=true;
            lastInput=kind==PlayKind.Belly?unchecked(time-74000):time;
        }
        offered=true;
    }
    void StepTogether(int ms)
    {
        if(!PlayingTogether){
            if(Idle<1000)offered=false;
            // 隔一轮邀请一次，另一轮保留趴下和偷看的动作。
            if(AutoInvite && !offered && Idle>=22400 && Idle<23000 && !actionDemo && !Trail.Preview &&
               !QuietHours && QuietMoment && !Locked && !composing && ask==0 && !Keys.StillHeld){
                offered=true;
                int index=invites++%6;
                if(index%2==0)BeginTogether((PlayKind)(1+index/2),Now,false);
            }
            return;
        }
        if(!DailyBoard || Locked || heldNow || feedingNow || Petting || Performing || composing ||
           (Together==PlayKind.Belly?!BellyUp:Sleeping) ||
           (!pulling && (replied?Response>=1600:PlayElapsed>=8100))){
            EndTogether();return;
        }
        double blend=1-Math.Exp(-ms/82.0);
        grip+=((guarding || replied?1:0)-grip)*blend;
        pull+=(pullTarget-pull)*blend;
        if(Together==PlayKind.Belly && replied && Response>=1300)replied=false;
    }

    // 绘制与命中使用同一组键盘局部坐标，缩放和切换布局不会改变抓取点。
    double TogetherHead {get{return BoardCenter+lean;}}
    double Reach {get{return Math.Min(78,Math.Min(BoardCenter-23,BoardWidth-BoardCenter-23));}}
    int TugSide {get{return BoardWidth-BoardCenter>=BoardCenter?1:-1;}}
    Point ToyCenter {
        get {
            double x=TogetherHead;
            if(Together==PlayKind.Tug){
                double recoil=replied && !pulling?Math.Sin(Response*.022)*Math.Exp(-Response*.006)*13:0;
                double reach=ClampTo(56+pull*.68-recoil,29,BoardWidth-x-12);
                return new Point(x+TugSide*reach,79-6*Math.Abs(pull)/60+2*Math.Sin(PlayElapsed*.009));
            }
            if(Together==PlayKind.Duck)return new Point(x-3-3*grip,86-10*grip+2*Math.Cos(PlayElapsed*.008));
            if(!replied)return new Point(x-3,80+2*Math.Sin(PlayElapsed*.009));
            double t=Unit(Response/1190.0);
            double arc=t<.58?t/.58:(t-.58)/.42;
            double travel=t<.58?Ease(arc):1-Ease(arc);
            return new Point(x-3+Reach*travel,80-(t<.58?54:30)*4*arc*(1-arc));
        }
    }
    internal PlayKind PlayHit(Point p)
    {
        if(Locked || !DailyBoard)return PlayKind.None;
        if(BellyUp){
            double size=Math.Min(1,(BoardWidth-6)/238);
            double x=ClampTo(BoardCenter,118*size,BoardWidth-118*size);
            if(Math.Abs(p.X-x-16*size)<26*size && Math.Abs(p.Y-94+31*size)<21*size)return PlayKind.Belly;
        }
        if(!PlayingTogether || Together==PlayKind.Belly || PlayElapsed<100)return PlayKind.None;
        Vector delta=p-ToyCenter;
        if(Together==PlayKind.Tug)return Math.Abs(delta.X)<23 && Math.Abs(delta.Y)<16?Together:PlayKind.None;
        return delta.Length<25?Together:PlayKind.None;
    }
    internal void GuardDuck(Point p)
    {
        if(Together==PlayKind.Duck)guarding=(p-ToyCenter).Length<51;
    }
    void Respond(int time)
    {
        replied=true;replyAt=time;
        if(Together!=PlayKind.Belly)lastInput=time;
        Discover((int)Together-1);
        InvalidateVisual();
    }
    internal void GrabToy(PlayKind kind,Point p,int time)
    {
        if(kind==PlayKind.Belly && Together!=kind){
            BeginTogether(kind,time,false);
        }
        if(kind==PlayKind.Tug){
            startX=p.X;pulling=true;replied=false;playStart=time;
        }else if(!replied || Response>=(kind==PlayKind.Ball?1190:400))Respond(time);
    }
    internal void DragToy(Point p,int time)
    {
        if(!pulling)return;
        double dx=(p.X-startX)*TugSide;
        pullTarget=ClampTo(dx,-35,62);
        if(!replied && Math.Abs(dx)>=28)Respond(time);
    }
    internal void DropToy(bool cancel,int time)
    {
        if(cancel){EndTogether();return;}
        if(!pulling)return;
        pulling=false;pullTarget=0;playStart=time;
        if(replied)replyAt=time;
        lastInput=time;
    }
    double PlayTilt {
        get {
            if(Together==PlayKind.Tug)return -pull*.18+Math.Sin(PlayElapsed*.016)*(pulling?4:1);
            if(Together==PlayKind.Duck)return -7*grip+grip*3*Math.Sin(PlayElapsed*.014);
            if(Together==PlayKind.Ball)return replied?8*Math.Sin(Math.PI*Unit(Response/1190.0)):-6;
            return 0;
        }
    }
    Vector ToyPaw(int side)
    {
        if(!PlayingTogether)return new Vector();
        double up=Ease(PlayElapsed/230.0);
        if(Together==PlayKind.Duck)return new Vector(-side*(10+7*grip),-5-9*grip)*up;
        if(Together==PlayKind.Ball){
            double jump=replied?Interval(Response,0,100,245,250):0;
            return new Vector(-side*11+18*jump,-6-(side>0?20:5)*jump)*up;
        }
        return new Vector(-side*4-pull*.1,3*up);
    }
    void DrawTogether(DrawingContext d)
    {
        if(!PlayingTogether || Together==PlayKind.Belly)return;
        double appear=Ease(PlayElapsed/180.0);
        if(!pulling)appear*=1-Ease(replied?(Response-1360)/240.0:(PlayElapsed-7750)/350.0);
        Point toy=ToyCenter;
        d.PushOpacity(appear);
        if(Together==PlayKind.Tug){
            // 两股编绳从嘴角到拉环，松手时弹回。
            Point mouth=new Point(TogetherHead-4,72);
            var dir=toy-mouth;
            At(d,mouth.X,mouth.Y);
            d.PushTransform(new RotateTransform(Math.Atan2(dir.Y,dir.X)*180/Math.PI));
            double len=dir.Length;
            d.DrawLine(Outline(cocoa,10),new Point(),new Point(len,0));
            d.DrawLine(Outline(peach,6),new Point(),new Point(len,0));
            for(int i=1;i<8;i++)d.DrawLine(Outline(brown,2.7),new Point(len*i/9-1,-3),new Point(len*i/9+2,3));
            Oval(d,cream,len,0,11,10,cocoa,2);
            Oval(d,orange,len,0,7,6,edge,1.3);
            Paw(d,len,0,.43,cocoa);
            d.Pop();d.Pop();
        }else{
            At(d,toy.X,toy.Y,.83*appear);
            double angle=Together==PlayKind.Ball?(toy.X-TogetherHead)*2.7:8+grip*14*Math.Sin(PlayElapsed*.014);
            d.PushTransform(new RotateTransform(angle));
            d.DrawDrawing(Together==PlayKind.Duck?ToyArt.Plush:ToyArt.Football);
            d.Pop();d.Pop();
        }
        double hintX=ClampTo(TogetherHead+68,17,BoardWidth-18);
        double hintY=28+2*Math.Sin(PlayElapsed*.006);
        if(replied){
            if(Effects)Heart(d,hintX,hintY-10*Ease(Response/760.0),1);
        }else{
            Oval(d,cream,hintX,hintY,13,13,cocoa,1.5);
            Label(d,this,Together==PlayKind.Tug?"↔":"?",hintX,hintY-1,17,edge,22);
        }
        d.Pop();
    }
}
