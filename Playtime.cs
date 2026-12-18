using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class KeyView
{
    Window playWindow;
    PlaySpace space;
    bool preferRight=true;
    PetAction activeToy;

    void PlaySelectedToy(PetAction toy)
    {
        if(!CanStartPlay() || prefs.Game)return;
        var area=ScreenArea(Left+Width/2,Top+Height/2);
        var board=new Rect(Left,Top,Width,Height);
        if(PlaySpace.FindStage(area,board,Zoom,preferRight).IsEmpty){
            Field<System.Windows.Controls.TextBlock>("playHint").Text="外出空间不够，请将键盘拖到屏幕一侧或缩小桌宠。";
            return;
        }
        options.Close();
        if(!running || !panel.Board)return;
        CancelIcon();
        panel.StartOuting();
        StepPlay(toy);
    }
    // 只在起步时指定玩具，后续帧沿用 activeToy。手动选择不消耗待机玩具的随机顺序。
    void StepPlay(PetAction? requestedToy=null)
    {
        PrepareIcon();
        int age=panel.PlayAge;
        if((!prefs.PlayToys && !panel.ManualOuting) || dragging || age<0 ||
           (panel.PlayingAway && space.Icon!=null && !space.Icon.Visible(new System.Windows.Interop.WindowInteropHelper(playWindow).Handle))){
            StopPlay();
            return;
        }
        if(!panel.PlayingAway){
            // 用户唤醒电脑或移动窗口后，不从半途中突然出现。
            if(age>250){StopPlay();return;}
            var area=ScreenArea(Left+Width/2,Top+Height/2);
            var board=new Rect(Left,Top,Width,Height);
            Rect stage=PlaySpace.FindStage(area,board,Zoom,preferRight);
            DesktopIcon icon=readyIcon;
            readyIcon=null;
            if(icon!=null && icon.Image!=null){
                if(icon.Visible(IntPtr.Zero) && DesktopIcon.Fits(icon.Center,area,board,Zoom))
                    stage=PlaySpace.IconStage(icon.Center,Zoom);
                else icon=panel.ManualOuting?new DesktopIcon():null;
            }
            if(stage.IsEmpty){StopPlay();return;}
            if(space==null){
                space=new PlaySpace(panel);
                playWindow=new Window{
                    Owner=this,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,
                    AllowsTransparency=true,Background=Brushes.Transparent,ShowInTaskbar=false,
                    Topmost=true,ShowActivated=false,Focusable=false,IsHitTestVisible=false,
                    WindowStartupLocation=WindowStartupLocation.Manual,Content=space
                };
                playWindow.SourceInitialized+=ClickThrough;
            }
            if(icon!=null)lastIconVisit=Environment.TickCount;
            activeToy=icon==null?(requestedToy ?? panel.NextToy(prefs.IdleToys)):PetAction.Rope;
            Rect bounds=space.Place(board,stage,area,Zoom,activeToy,icon);
            preferRight=!preferRight;
            playWindow.Left=bounds.Left;playWindow.Top=bounds.Top;
            playWindow.Width=bounds.Width;playWindow.Height=bounds.Height;
            panel.PlayingAway=true;
            panel.InvalidateVisual();
            playWindow.Show();
        }
        if(activeToy==PetAction.Duck && space.ToyAge(age)>=1300)panel.duckBed=true;
        if(playWindow.Opacity!=Opacity)playWindow.Opacity=Opacity;
        space.InvalidateVisual();
    }
    void StopPlay()
    {
        panel.ManualOuting=false;
        if(!panel.PlayingAway)return;
        if(space!=null)space.Icon=null;
        panel.PlayingAway=false;
        if(playWindow.IsVisible)playWindow.Hide();
        panel.InvalidateVisual();
    }
}

internal sealed partial class PanelView
{
    internal bool PlayingAway,ManualOuting;
    int outingStart;
    internal void StartOuting()
    {
        ManualOuting=started=true;
        lastInput=outingStart=Now=Environment.TickCount;
    }
    internal static readonly PetAction[] OutingToys={PetAction.Soccer,PetAction.TreatBall,PetAction.Duck,PetAction.Rope};
    readonly PetAction[] toys=new PetAction[OutingToys.Length];
    int toysLeft,roundMask;
    PetAction? lastToy;
    internal PetAction NextToy(int mask)
    {
        int first=0;
        if(toysLeft==0 || roundMask!=mask){
            // 换轮或修改偏好后重新装入选中的玩具。把刚玩过的放到首位，首抽时跳过。
            roundMask=mask;
            toysLeft=0;
            for(int i=0;i<OutingToys.Length;i++){
                if((mask & (1<<i))==0)continue;
                toys[toysLeft++]=OutingToys[i];
            }
            if(toysLeft>1 && lastToy.HasValue){
                int previous=Array.IndexOf(toys,lastToy.Value,0,toysLeft);
                if(previous>=0){
                    toys[previous]=toys[0];
                    toys[0]=lastToy.Value;
                    first=1;
                }
            }
        }
        int index=idleRandom.Next(first,toysLeft);
        PetAction toy=toys[index];
        toys[index]=toys[--toysLeft];
        lastToy=toy;
        return toy;
    }
    internal int PlayAge {
        get {
            if(!Board || Skin!=BorderCollie || Game || Locked || Paused || Picked || Petting || PlayingTogether || (!PlayingAway && !ManualOuting && QuietHours) ||
               feedingNow || swatting || missed || ask>0 || composing || Keys.StillHeld || mood!=WordMood.None)return -1;
            // 两次玩耍之间保留原来的待机表情，满一分钟照常入睡。
            if(ManualOuting && outingStart!=lastInput)return -1;
            int age=ManualOuting?Idle:Idle-(Idle>=secondOuting?secondOuting:firstOuting);
            return age>=0 && age<PlaySpace.TotalMs?age:-1;
        }
    }
}

// 只覆盖跑动路径和玩耍范围，不移动主窗口，也不改写已保存的键盘位置。
internal sealed class PlaySpace : FrameworkElement
{
    internal const int SceneWidth=300, SceneHeight=174, PlayMs=8000, RunMs=1800, TotalMs=PlayMs+2*RunMs;
    readonly PanelView pet;
    Point ground;
    // 预先量出弯道的长度，往返都用同一条路线，转弯时步频不会突然变快。
    const int Sections=64;
    readonly Point[] path=new Point[Sections+1];
    readonly double[] lengths=new double[Sections+1];
    Geometry deckClip;
    bool passesBelow;
    int direction;
    double zoom;
    PetAction toy;
    internal DesktopIcon Icon;
    int trip,arrivedAt,contactAt;
    internal static Rect IconStage(Point center,double scale)
    {
        return new Rect(center.X-SceneWidth*.5*scale,center.Y-(SceneHeight-24-PanelView.IconHeight)*scale,
            SceneWidth*scale,SceneHeight*scale);
    }
    internal PlaySpace(PanelView owner){pet=owner;}

    internal static Rect FindStage(Rect area,Rect board,double zoom,bool preferRight)
    {
        double w=SceneWidth*zoom,h=SceneHeight*zoom,gap=8*zoom;
        if(w>area.Width || h>area.Height)return Rect.Empty;
        double y=Math.Max(area.Top,Math.Min(board.Bottom-h,area.Bottom-h));
        bool right=area.Right-board.Right>=w+gap,left=board.Left-area.Left>=w+gap;
        // 空间够时多留约一个步幅，让整只边牧跑出键盘后再停下。
        if(right && (preferRight || !left))return new Rect(Math.Min(board.Right+96*zoom,area.Right-w),y,w,h);
        if(left)return new Rect(Math.Max(board.Left-96*zoom-w,area.Left),y,w,h);
        double x=Math.Max(area.Left,Math.Min(board.Left+(board.Width-w)/2,area.Right-w));
        if(board.Top-area.Top>=h+gap)return new Rect(x,board.Top-gap-h,w,h);
        if(area.Bottom-board.Bottom>=h+gap)return new Rect(x,board.Bottom+gap,w,h);
        return Rect.Empty;
    }
    internal Rect Place(Rect board,Rect stage,Rect area,double scale,PetAction action,DesktopIcon icon=null)
    {
        toy=action;zoom=scale;Icon=icon;
        arrivedAt=contactAt=-1;
        var origin=new Point(board.Left+pet.BoardCenter*zoom,board.Top+117*zoom);
        bool target=icon!=null && icon.Image!=null;
        bool sideways=target || stage.Left>=board.Right || stage.Right<=board.Left;
        passesBelow=stage.Top>=board.Bottom;
        double lane=origin.X;
        direction=target?DesktopIcon.Side(icon.Center,area,board,scale):stage.Left>=board.Right?1:-1;
        if(!sideways){
            // 上下方玩耍时先绕到较宽的一侧，转过弯后面向玩具。
            direction=board.Left-area.Left>=area.Right-board.Right?1:-1;
            // 转弯时要给原画两侧的耳尖、配饰和白尾尖留出空间。
            double margin=96*zoom;
            lane=direction>0?Math.Max(area.Left+margin,board.Left-72*zoom)
                            :Math.Min(area.Right-margin,board.Right+72*zoom);
        }
        var bounds=Rect.Union(stage,new Rect(Math.Min(origin.X,lane)-113*zoom,origin.Y-144*zoom,
            Math.Abs(lane-origin.X)+226*zoom,164*zoom));
        bounds.Intersect(area);
        Point home=new Point((origin.X-bounds.X)/zoom,(origin.Y-bounds.Y)/zoom);
        ground=new Point(SceneWidth/2+(stage.X-bounds.X)/zoom,SceneHeight-24+(stage.Y-bounds.Y)/zoom);
        if(target)ground=new Point((icon.Center.X-bounds.X)/zoom,(icon.Center.Y-bounds.Y)/zoom+PanelView.IconHeight);
        var end=ground+new Vector(direction*(icon==null?PanelView.PlayStartX(toy):-PanelView.IconReach),0);
        double bend=(lane-bounds.Left)/zoom;
        path[0]=home;
        for(int i=1;i<=Sections;i++){
            double p=i/(double)Sections;
            double x=home.X+(end.X-home.X)*p;
            if(!sideways){
                // 两段抛物线在弯心相接，弯心处只向纵深跑。
                double u=2*p-1;
                x=bend+((u<0?home.X:end.X)-bend)*u*u;
            }
            double depth=sideways?Math.Max(0,(p-.38)/.62):Math.Max(0,Math.Min(1,(p-.19)/.62));
            double y=home.Y+(end.Y-home.Y)*depth*depth*(3-2*depth);
            path[i]=new Point(x,y);
            Vector delta=path[i]-path[i-1];
            // 桌面纵深按透视缩短，脚掌前后移动的屏幕距离约为水平步幅的一半。
            delta.Y*=1.75;
            lengths[i]=lengths[i-1]+delta.Length;
        }
        // 宠物从键盘后面绕出，键盘和鼠标的圆角轮廓只计算一次。
        // 短途也要有冲刺，固定留出起步、转身和刹车时间。返程与出发共用距离。
        trip=Math.Min(3900,Math.Max(960,300+(int)(lengths[Sections]*1.48)));
        deckClip=pet.BehindDeck(new Point((board.X-bounds.X)/zoom,(board.Y-bounds.Y)/zoom),
            new Size(bounds.Width/zoom,bounds.Height/zoom));
        return bounds;
    }
    // 保持原有的待机总时长，路程长短只改变往返和玩耍各自的占比。
    internal int ToyAge(int age)
    {
        return (age-trip)*PlayMs/(TotalMs-2*trip);
    }
    Point RoutePoint(double distance)
    {
        if(distance<=0)return path[0];
        if(distance>=lengths[Sections])return path[Sections];
        int i=Array.BinarySearch(lengths,distance);
        if(i>=0)return path[i];
        i=~i;
        double part=(distance-lengths[i-1])/(lengths[i]-lengths[i-1]);
        return path[i-1]+(path[i]-path[i-1])*part;
    }
    // 每一步从第一次真正绘制该姿势开始计时。远距离或掉帧时也要先站稳、再低头、最后叼起。
    double IconPhase(int age)
    {
        const int settle=240,contact=150;
        const double touch=1.13;
        int finish=TotalMs-trip;
        if(arrivedAt<0)arrivedAt=age;
        int begin=arrivedAt+settle;
        if(age<=begin || finish-begin<1600)return 0;
        if(contactAt<0){
            double phase=4.0*(age-begin)/(finish-begin-contact);
            if(phase<touch)return phase;
            contactAt=age;
        }
        int lift=contactAt+contact;
        if(age<=lift || finish-lift<900)return touch;
        return touch+(4-touch)*(age-lift)/(finish-lift);
    }
    protected override void OnRender(DrawingContext d)
    {
        int age=pet.PlayAge;
        if(age<0)return;
        d.PushTransform(new ScaleTransform(zoom,zoom));
        if(age>=trip && age<TotalMs-trip){
            d.PushTransform(new ScaleTransform(direction,1,ground.X,0));
            if(Icon!=null)pet.DrawIconGame(d,ground,direction,Icon,IconPhase(age));
            else pet.DrawPlay(d,toy,ToyAge(age),ground,direction<0);
            d.Pop();
        }else{
            bool returning=age>=TotalMs-trip;
            // 起步先观察、蓄力，再向前蹬。回程沿原路走，转头的先后顺序不倒放。
            int elapsed=returning?age-(TotalMs-trip):age;
            int left=trip-elapsed;
            bool chase=!returning && (toy==PetAction.Soccer || toy==PetAction.TreatBall);
            double t=Math.Max(0,Math.Min(1,(elapsed-115.0)/(trip-220)));
            const double ramp=.17;
            double speed=Math.Min(1,Math.Min(t,1-t)/ramp);
            double p=(t<ramp?t*t/(2*ramp):t>1-ramp?1-ramp-(1-t)*(1-t)/(2*ramp):t-ramp/2)/(1-ramp);
            if(returning)p=1-p;
            double length=lengths[Sections],distance=p*length;
            Point pos=RoutePoint(distance);
            // 取前后约半个身长，避免急弯处一帧之内翻转方向。
            const double radius=38;
            Vector tangent=RoutePoint(distance+radius)-RoutePoint(distance-radius);
            double span=Math.Min(length,distance+radius)-Math.Max(0,distance-radius);
            tangent*=(returning?-1:1)/span;
            // 头先转，肩胯随后。缓坡上只改变步幅的投影，避免直跑时脸忽左忽右。
            double turn=Smooth((elapsed-46)/230.0)*(chase?1:Smooth((left-45)/245.0));
            double heading=tangent.X*turn;
            double face=Smooth(elapsed/236.0)*(chase?1:Smooth((left-70)/230.0));
            double yaw=(tangent.X<0?-1:1)*face*(tangent.Y<-.3?1:Smooth(Math.Abs(tangent.X)/.79));
            double gather=Math.Sin(Math.PI*Smooth(elapsed/250.0));
            // 绕到键盘前面后再解除遮挡，避免身体穿过键帽。
            bool behind=!passesBelow || p<.5;
            if(behind)d.PushClip(deckClip);
            int dock=returning?left:elapsed;
            if(dock<150)pet.DockTail(d,path[0],dock);
            pet.RunCollie(d,pos,heading,returning?length-distance:distance,speed,
                slope:tangent.Y,face:yaw,gather:gather,home:Smooth((240-dock)/240.0),gallop:true);
            if(behind)d.Pop();
            if(dock<175)pet.DockPaws(d,path[0],dock);
        }
        d.Pop();
    }
    static double Smooth(double t)
    {
        t=Math.Max(0,Math.Min(1,t));
        return t*t*(3-2*t);
    }
}
