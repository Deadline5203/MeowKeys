using System;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;

internal sealed partial class PanelView
{
    internal bool Board;
    internal double DeckScale=.75;
    internal double BoardWidth { get { return (620-cutX)*DeckScale; } }
    internal double BoardHeight { get { return Math.Ceiling(92+(166-cutY)*DeckScale); } }
    internal double BoardCenter { get { return Center*DeckScale; } }
    const double U=23;
    double Center=278,cutX,cutY;
    internal int LayoutKind;
    internal sealed class Cap
    {
        internal int Code;
        internal string Text;
        internal Rect Area;
        internal Brush Face;
        internal DrawingGroup Legend;
        internal Point Target { get { return new Point(Area.Left+Area.Width/2, Area.Top+3); } }
    }
    internal readonly List<Cap> Caps=new List<Cap>();
    readonly Dictionary<int,Cap> capMap=new Dictionary<int,Cap>();
    static readonly Brush ocean=Ink("58DECB"),warm=Ink("FF977E"),depth=Ink("B87270"),
        recess=Ink("945956"),rim=Ink("FFB39F"),lip=Ink("FFDBBF"),iceKey=Ink("C1EDEA"),poppy=Ink("FF7B80");
    DrawingGroup boardBase;
    double baseDpi;
    readonly int[] pressedAt=new int[260];
    readonly bool[] lit=new bool[260];
    internal sealed class Mitt
    {
        internal Point Home,From,To,Pos;
        internal int Start,Code;
        internal bool Busy;
        internal double ReachAmount,Impact;
        double fromReach;
        int contact;
        internal Mitt(double x){ Home=From=To=Pos=new Point(x,96); }
        internal int flight;
        internal void Reach(int code,int t,Point dest)
        {
            fromReach=ReachAmount;
            From=Pos;To=dest;Start=t;Code=code;Busy=true;
            flight=45+(int)Math.Min(51,(To-From).Length*.14);
            contact=unchecked(t+flight);
            Impact=0;
        }
        internal void Step(int now,bool held)
        {
            if(!Busy)return;
            int t=Math.Max(0,unchecked(now-Start));
            // 落爪短暂压扁，长按时不重复播放落地动作。
            int age=unchecked(now-contact);
            Impact=age>=0 && age<105?Math.Sin(Math.PI*age/105.0):0;
            if(t<flight)
            {
                double p=t/(double)flight;
                double ease=p*p*(3-2*p);
                ReachAmount=fromReach+(1-fromReach)*ease;
                Pos=From+(To-From)*ease-new Vector(0,15*Math.Sin(p*Math.PI));
            }
            else if(t<135 || held){ Pos=To; ReachAmount=1; }
            else if(t<300)
            {
                double p=(t-135)/165.0;
                double ease=p*p*(3-2*p);
                ReachAmount=1-ease;
                Pos=To+(Home-To)*ease-new Vector(0,16*Math.Sin(p*Math.PI));
            }
            else Off();
        }
        internal void Off(){Busy=false;Pos=Home;Code=0;ReachAmount=Impact=0;}
    }
    internal readonly Mitt[] Mitts={new Mitt(233),new Mitt(323)};
    void AddCap(int code,string name,int row,double column,double width=1,Brush tint=null,int rows=1)
    {
        var c=new Cap{Code=code,Text=name,Face=tint??paper,Area=new Rect(16+column*U,106+row*U+(row>0?4:0)-cutY,width*U-3,rows*U-4)};
        Caps.Add(c);
        if(!capMap.ContainsKey(code)) capMap.Add(code,c);
    }
    void AlphaRow(string letters,int row,double x)
    {
        foreach(char c in letters)AddCap(c,c.ToString(),row,x++);
    }
    void MakeBoard()
    {
        if(LayoutKind==3){
            foreach(int key in new[]{87,65,83,68}){
                int x=key==65?0:key==68?2:1;
                var cap=new Cap{Code=key,Text=((char)key).ToString(),Face=key==87?vanilla:paper,
                    Area=new Rect(20+58*x,key==87?103:151,54,43)};
                Caps.Add(cap);capMap.Add(key,cap);
            }
            return;
        }
        if(LayoutKind!=2){
        AddCap(27,"Esc",0,0,1,pink);
        for(int i=0;i<12;i++) AddCap(112+i,"F"+(i+1),0,2+i+(i/4)*.5,1,i/4==1?blush:cream);
        }else AddCap(27,"Esc",1,0,1,pink);
        if(LayoutKind!=2)AddCap(192,"\u0060",1,0,1,blush);
        AlphaRow("1234567890",1,1);
        AddCap(189,"-",1,11);AddCap(187,"=",1,12);AddCap(8,"Back",1,13,2,vanilla);
        AddCap(9,"Tab",2,0,1.5,iceKey);AlphaRow("QWERTYUIOP",2,1.5);
        AddCap(219,"[",2,11.5);AddCap(221,"]",2,12.5);AddCap(220,"\\",2,13.5,1.5);
        AddCap(20,"Caps",3,0,1.75,iceKey);AlphaRow("ASDFGHJKL",3,1.75);
        AddCap(186,";",3,10.75);AddCap(222,"'",3,11.75);AddCap(13,"Enter",3,12.75,2.25,pink);
        AddCap(16,"Shift",4,0,2.25,lilac);AlphaRow("ZXCVBNM",4,2.25);
        AddCap(188,",",4,9.25);AddCap(190,".",4,10.25);AddCap(191,"/",4,11.25);AddCap(161,"Shift",4,12.25,LayoutKind==2?1.75:2.75,lilac);
        AddCap(17,"Ctrl",5,0,1.25,blush);AddCap(91,"Win",5,1.25,1.25,cream);AddCap(18,"Alt",5,2.5,1.25,blush);
        if(LayoutKind==2){
            AddCap(32,"Space",5,3.75,6.25,vanilla);AddCap(165,"Alt",5,10,1,blush);AddCap(93,"☰",5,11);
            AddCap(163,"Ctrl",5,12,1,blush);AddCap(38,"↑",4,14,1,iceKey);
            AddCap(37,"←",5,13,1,iceKey);AddCap(40,"↓",5,14,1,iceKey);AddCap(39,"→",5,15,1,iceKey);
            AddCap(46,"Del",1,15,1,blush);AddCap(33,"Pg↑",2,15);AddCap(34,"Pg↓",3,15);AddCap(35,"End",4,15);
            return;
        }
        AddCap(32,"Space",5,3.75,6.25,vanilla);AddCap(165,"Alt",5,10,1.25,blush);
        AddCap(92,"Win",5,11.25,1.25,cream);AddCap(93,"☰",5,12.5,1.25,cream);AddCap(163,"Ctrl",5,13.75,1.25,blush);
        const double nav=15.4,num=18.8;
        int[] block={44,145,19,45,36,33,46,35,34};
        string[] names={"Prt","Scr","Pau","Ins","Hm","Pg↑","Del","End","Pg↓"};
        for(int i=0;i<9;i++)AddCap(block[i],names[i],i/3,nav+i%3,1,i<3?blush:cream);
        AddCap(38,"↑",4,nav+1,1,iceKey);AddCap(37,"←",5,nav,1,iceKey);
        AddCap(40,"↓",5,nav+1,1,iceKey);AddCap(39,"→",5,nav+2,1,iceKey);
        if(LayoutKind==1)return;
        AddCap(144,"Num",1,num,1,blush); AddCap(111,"/",1,num+1,1,cream);
        AddCap(106,"*",1,num+2,1,cream);AddCap(109,"-",1,num+3,1,cream);
        for(int i=1;i<=9;i++)AddCap(96+i,i.ToString(),4-(i-1)/3,num+(i-1)%3);
        AddCap(107,"+",2,num+3,1,iceKey,2); AddCap(108,"Ent",4,num+3,1,pink,2);
        AddCap(96,"0",5,num,2); AddCap(110,".",5,num+2);
    }
    internal int SideMask;
    int SideCode(int code)
    {
        if(code==16 && (SideMask&1)!=0)return 161;
        if(code==17 && (SideMask&2)!=0)return 163;
        if(code==18 && (SideMask&4)!=0)return 165;
        if(LayoutKind!=2 && code==91 && (SideMask&8)!=0)return 92;
        if(LayoutKind==0 && code==13 && (SideMask&16)!=0)return 108;
        return code;
    }
    void BoardTap(int code,int time)
    {
        if(code!=16 && code!=17 && code!=18 && code!=91)mainPressed=true;
        if(PlayingTogether)EndTogether();
        ResetDaily();
        if(!LiveKeys.Mouse(code)){
            StopTrick();
            if(Skin==BorderCollie && !Game)CollieKey(code,time);
        }
        if(!Board)return;
        PerformStrike(code,time);
    }
    bool BoardHeld(int code)
    {
        if(code==108)return (SideMask&16)!=0 && Keys.Held(13);
        if(code==161)return (SideMask&1)!=0 && Keys.Held(16);
        if(code==163)return (SideMask&2)!=0 && Keys.Held(17);
        if(code==165)return (SideMask&4)!=0 && Keys.Held(18);
        if(code==92)return (SideMask&8)!=0 && Keys.Held(91);
        return SideCode(code)==code && Keys.Held(code);
    }
    void BoardStep(int now)
    {
        bool moving=false;
        foreach(var hand in Mitts)
        {
            if(!hand.Busy)continue;
            bool held=BoardHeld(hand.Code);
            if(held && unchecked(now-hand.Start)>134) hand.Start=unchecked(now-134);
            hand.Step(now,held); moving|=!held || hand.Impact>0 || unchecked(now-hand.Start)<hand.flight+20;
        }
        for(int i=0;i<lit.Length;i++){
            if(!lit[i])continue;
            if(BoardHeld(i)) pressedAt[i]=now;
            else { if(unchecked(now-pressedAt[i])>180)lit[i]=false; moving=true; }
        }
        AdvanceBoard(now,moving);
    }
    void ClearBoard()
    {
        CancelBoardFX();Array.Clear(lit,0,lit.Length);SideMask=0;
        foreach(var m in Mitts)m.Off();
    }
    void DrawKey(DrawingContext d,Cap c,bool active)
    {
        var r=c.Area;double x=r.X,y=r.Y,w=r.Width,h=r.Height;
        bool left=x+w/2<175;
        Brush ink=active?dark:cocoa;
        Brush tile=active?(left?ocean:warm):c.Face;
        if(!active)Box(d,depth,x,y+2,w,h,4.4,recess,1.15);
        if(active){
            Box(d,left?blue:vanilla,x-1,y-1,w+2,h+4,5);
            y+=2;h-=1.4;
        }
        Box(d,tile,x,y,w,h,4.2,active?cocoa:edge,active?1.65:1.0);
        Box(d,active?vanilla:white,x+3.5,y+1.2,w-7,1,0.5);
        if(c.Code==32){
            Paw(d,x+w*.5,y+h*.5,.72,edge);
            Box(d,edge,x+24,y+h*.5,27,1.1,.55);
            Box(d,edge,x+w-51,y+h*.5,27,1.1,.55);
        }
        else
        {
            double size=LayoutKind==3?21:c.Text.Length==1?12:c.Text.Length==2?10:9.5;
            Label(d,this,c.Text,x+w*.5,y+h*.5+.15,size,ink,w-3);
            if(c.Code==70||c.Code==74)Box(d,edge,x+w/2-3,y+h-2.5,6,1,.5);
        }
    }
    void CacheDeck()
    {
        boardBase=new DrawingGroup();
        using(var d=boardBase.Open()){
            Box(d,shadow,6,100,546-cutX,157-cutY,18);
            Box(d,depth,5,95,546-cutX,157-cutY,18,cocoa,2.6);
            Box(d,Shell,5,92,546-cutX,155-cutY,18,cocoa,2.6);
            Box(d,Lining,8,95,540-cutX,148-cutY,15);
            Box(d,TrayFill,13,101,Math.Min(349,530-cutX),140-cutY,10);
            foreach(var c in Caps){
                DrawKey(d,c,false);
                c.Legend=new DrawingGroup();
                using(var ld=c.Legend.Open()){
                    var r=c.Area;
                    double x=r.X+r.Width*.5,y=r.Y+r.Height*.5;
                    if(c.Code==32)Paw(ld,x,y,.72,edge);
                    else Label(ld,this,c.Text,x,y+.15,LayoutKind==3?21:c.Text.Length==1?12:c.Text.Length==2?10:9.5,cocoa,r.Width-3);
                }
                c.Legend.Freeze();
            }
            if(LayoutKind==0){
            Box(d,cream,448.4,106,89,20,9,edge,1.15);
            Paw(d,462,116,.58,rose);
            Label(d,this,"MEOW",499,116,10,edge,48);
            }
            if(LayoutKind<2){
            Heart(d,403,188,.93);
            Star(d,386,189,.57,gold);Star(d,420,189,.57,gold);
            }else if(LayoutKind==3){
                Heart(d,46,126,1);Star(d,161,126,1.1,gold);
            }
        }
        boardBase.Freeze();baseDpi=VisualTreeHelper.GetDpi(this).PixelsPerDip;
    }
    internal Geometry BehindDeck(Point corner,Size scene)
    {
        double s=DeckScale;
        // 远处图标可能让跑动窗口横跨整屏。只从实际窗口范围中扣掉键盘和鼠标。
        var devices=new GeometryGroup{FillRule=FillRule.Nonzero};
        devices.Children.Add(new RectangleGeometry(new Rect(corner.X+5*s,corner.Y+92,
            (546-cutX)*s,(160-cutY)*s),18*s,18*s));
        devices.Children.Add(new RectangleGeometry(new Rect(corner.X+(561-cutX)*s,
            corner.Y+92+(67-cutY)*s,50*s,91*s),25*s,25*s));
        var clip=new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(scene)),devices);
        clip.Freeze();
        return clip;
    }
    internal bool ToyBoxPaw(Point p)
    {
        if(!Board || Skin!=BorderCollie || Locked)return false;
        // 与 DrawDeck 使用同一套缩放和布局偏移，覆盖虚拟鼠标下半部。
        double x=p.X/DeckScale+cutX;
        double y=92+(p.Y-92)/DeckScale+cutY;
        return x>=562 && x<=610 && y>=198 && y<=246;
    }
    void DrawDevice(DrawingContext d)
    {
        Box(d,shadow,562,166,50,88,25);
        Box(d,depth,561,162,50,88,25,cocoa,2.2);
        Box(d,paper,561,159,50,87,25,cocoa,2.2);
        d.PushClip(new RectangleGeometry(new Rect(562,160,48,85),24,24));
        Box(d,lit[1]?ocean:blush,562,158,24,39,0);
        Box(d,lit[2]?warm:blush,586,158,24,39,0);
        Path(d,"M586 159 V197 M561 197 H612",null,edge,1.5);
        d.Pop();
        Box(d,lit[4]?gold:lit[256] || lit[257] || lit[258] || lit[259]?mint:cream,581.5,168,9,20,4.5,cocoa,1.5);
        for(int j=0;j<3;j++)Box(d,edge,584,173+4*j,4,1,.5);
        Box(d,lit[6]?mint:rim,557,193,4.5,10,2,cocoa,1);
        Box(d,lit[5]?mint:rim,557,206,4.5,10,2,cocoa,1);
        // 在鼠标本来的爪印上做一次按压回弹，不再往宠物脸前叠图标。
        double size=Hover==3?1.12:.93;
        if(printed && Effects){
            double t=Unit(unchecked(Now-printAt)/450.0);
            double wave=1-(1-t)*(1-t);
            d.PushOpacity(1-t*t);
            Oval(d,blush,586,221,11+8*wave,11+8*wave,rose,2*(1-t)+.5);
            d.Pop();
            size+=.26*Math.Sin(Math.PI*wave)-.18*(1-Ease(t*6));
        }
        Paw(d,586,221,size,rose);
    }
    void DrawMitt(DrawingContext d,Mitt m,int side)
    {
        double five=HighFive(side);
        double z=1-(Skin==BorderCollie?.08:.22)*m.ReachAmount+five*.38+Cover*(1.26/DeckScale-1);
        At(d,m.Pos.X,m.Pos.Y-6,z);
        d.PushTransform(new RotateTransform(Math.Max(-21,Math.Min(21,(m.Pos.X-m.Home.X)*.13)) + side*5));
        Oval(d,shadow,0,7,14,6);
        d.PushTransform(new ScaleTransform(1+.13*m.Impact,1-.19*m.Impact,0,9));
        double lift=side==swatSide?armLift*(1-m.ReachAmount):0;
        if(m.Busy)lift=Math.Max(lift,.9*Math.Sin(m.ReachAmount*Math.PI));
        if(Skin==BorderCollie)ColliePaw(d);
        else{
            Box(d,Skin==2?slate:paper,-13,-11,26,20,10,cocoa,2.25);
            if(lift<.5)Path(d,"M-4 8 L-4 4 M4 8 L4 4",null,edge,1.5);
        }
        Pads(d,Math.Max(lift,five));
        if(Effects)FiveSpark(d,five);
        d.Pop();
        d.Pop();d.Pop();
    }
}

