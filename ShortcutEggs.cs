using System;
using System.Collections.Generic;
using System.Windows.Media;

internal sealed partial class PanelView
{
    internal enum Egg { None, Copy, Paste, Duck, Save, Undo, Redo, Find,
        Cut, SelectAll, Print, Notebook, Switch, Desktop, Refresh, Helmet, Panic }
    internal Dictionary<string,Egg> Bindings;
    // 旧版 11～14 已经分给隐藏动作，新增的图鉴从 15 开始。
    internal static int StampId(Egg kind){return (int)kind+(kind<=Egg.Find?3:7);}
    internal bool ShortcutEggs=true;
    Egg egg;
    int eggStart;
    int? copiedAt;
    int streak,streakAt;
    Egg repeated;
    bool mainPressed;
    int EggAge {get{return Math.Max(0,unchecked(Now-eggStart));}}
    bool EggActive {get{return egg!=Egg.None;}}
    double EggMotion {get{return EggActive?Interval(EggAge,0,170,650,300):0;}}
    void CheckShortcut(int time)
    {
        if(!mainPressed)return;
        mainPressed=false;
        if(!ShortcutEggs || Skin!=BorderCollie || Game || Paused || PetOnly || feedingNow ||
           composing || hideCaption)return;
        bool ctrl=Keys.Held(17),alt=Keys.Held(18),win=Keys.Held(91),shift=Keys.Held(16);
        if((ctrl && alt) || (win && (alt || ctrl))){streak=0;return;}
        int key=0;
        foreach(int k in Keys.Order){
            if(k==17 || k==16 || k==18 || k==91 || !Keys.Held(k))continue;
            if(key!=0 || LiveKeys.Mouse(k)){streak=0;return;}
            key=k;
        }
        if(!ctrl && !alt && !win && (shift || key<112 || key>123)){streak=0;return;}
        string modifier=ctrl?"Ctrl":alt?"Alt":win?"Win":"";
        if(shift)modifier+="+Shift";
        Egg next=Egg.None;
        string chord=modifier==""?Keys.Label[key]:modifier+"+"+Keys.Label[key];
        if(Bindings==null || !Bindings.TryGetValue(chord,out next)){
            switch(chord){
                case "Ctrl+C":next=Egg.Copy;copiedAt=time;break;
                case "Ctrl+V":
                    next=copiedAt.HasValue && unchecked((uint)(time-copiedAt.Value))<=3000?Egg.Duck:Egg.Paste;
                    copiedAt=null;
                    break;
                case "Ctrl+S":next=Egg.Save;break;
                case "Ctrl+Z":next=Egg.Undo;break;
                case "Ctrl+Shift+Z":case "Ctrl+Y":next=Egg.Redo;break;
                case "Ctrl+F":next=Egg.Find;break;
                case "Ctrl+X":next=Egg.Cut;break;
                case "Ctrl+A":next=Egg.SelectAll;break;
                case "Ctrl+P":next=Egg.Print;break;
                case "Ctrl+N":next=Egg.Notebook;break;
                case "Alt+Tab":next=Egg.Switch;break;
                case "Win+D":next=Egg.Desktop;break;
                case "F5":next=Egg.Refresh;break;
            }
            if(next==Egg.Save || next==Egg.Undo){
                streak=repeated==next && unchecked((uint)(time-streakAt))<=800?streak+1:1;
                repeated=next;streakAt=time;
                if(streak>=3)next=next==Egg.Save?Egg.Helmet:Egg.Panic;
            }else streak=0;
        }else streak=0;
        if(next==Egg.None)return;
        if(EggActive && unchecked((uint)(time-eggStart))<900 &&
           (egg==next || egg==Egg.Duck && next==Egg.Paste))return;
        egg=next;
        eggStart=time;
        Discover(StampId(next));
    }
    internal void PreviewEgg(Egg effect,int now)
    {
        Clear();actionDemo=true;
        Now=lastInput=eggStart=now;
        started=true;egg=effect;
        InvalidateVisual();
    }
    void StepShortcut(int old)
    {
        if(copiedAt.HasValue && unchecked(Now-copiedAt.Value)>3000)copiedAt=null;
        if(!EggActive)return;
        if(EggAge>=1100 || !ShortcutEggs || Skin!=BorderCollie || Paused || Picked ||
           feedingNow || Performing || Petting || mood!=WordMood.None){
            egg=Egg.None;
            InvalidateVisual();
        }else if(old/24!=Now/24)InvalidateVisual();
    }
    double EggTilt {
        get {
            switch(egg){
                case Egg.Undo:case Egg.Redo:
                    return (egg==Egg.Undo?-1:1)*Math.Sin(EggAge*.009)*12*EggMotion;
                case Egg.Find:return 10*EggMotion;
                case Egg.Duck:return -7*EggMotion;
                case Egg.Switch:return 12*EggMotion*Math.Sin(EggAge*.008);
                case Egg.Refresh:return 13*EggMotion*Math.Sin(EggAge*.015);
                case Egg.Panic:return 11*Interval(EggAge,0,90,290,140)*Math.Sin(EggAge*.033);
                case Egg.Notebook:return -9*EggMotion;
                case Egg.Cut:return 5*EggMotion*Math.Sin(EggAge*.021);
                default:return 0;
            }
        }
    }
    double EggBob {
        get {
            switch(egg){
                case Egg.Save:return 6*Interval(EggAge,0,140,160,200)-3*Interval(EggAge,260,120,420,200);
                case Egg.Duck:return -5*Math.Abs(Math.Sin(EggAge*.008))*EggMotion;
                case Egg.Paste:return 5*Interval(EggAge,200,110,335,200);
                case Egg.Helmet:return 5*Interval(EggAge,130,70,220,170);
                case Egg.Print:return 2.6*EggMotion*Math.Sin(EggAge*.027);
                case Egg.Desktop:return (Board?32:13)*Interval(EggAge,0,245,465,330)-4*Interval(EggAge,710,105,855,220);
                case Egg.SelectAll:return -4*EggMotion;
                default:return 0;
            }
        }
    }
    static void PawNote(DrawingContext d,Brush fill,double x,double y,double angle,double stamp)
    {
        At(d,x,y);
        d.PushTransform(new RotateTransform(angle));
        Box(d,fill,-11,-13,22,26,4,cocoa,1.7);
        Path(d,"M-5 -8 L4 -8",null,edge,1.6);
        if(stamp>0)Paw(d,0,3,.68*stamp,rose);
        d.Pop();d.Pop();
    }
    // 使用头部左侧的空位，紧凑布局则切到空间较大的一侧。保持爪子落键和气泡独立。
    void DrawShortcut(DrawingContext d,double head)
    {
        if(!EggActive)return;
        double t=EggAge;
        double appear=Interval(EggAge,0,140,840,250);
        if(appear<=0)return;
        int side=Board && BoardCenter<112?1:-1;
        double space=Board?(side<0?head:BoardWidth-head):66;
        double size=ClampTo((space-40)/40,.62,1);
        double x=head+side*Math.Min(79,space-23*size);
        double y=37-12*Ease(t/270)+2*Math.Sin(t*.012);
        d.PushOpacity(appear);
        At(d,x,y,size*(.6+.4*appear+.08*Interval(EggAge,100,70,180,100)));
        DrawBadge(d,egg,t);
        d.Pop();d.Pop();
    }
    static void DrawBadge(DrawingContext d,Egg egg,double t)
    {
        switch(egg){
            case Egg.Copy:
                double spread=Ease((t-65)/270);
                PawNote(d,blue,-6*spread,-3*spread,-14*spread,1);
                PawNote(d,paper,5*spread,3*spread,12*spread,1);
                break;
            case Egg.Paste:
                double press=Interval((int)t,160,120,300,150);
                PawNote(d,cream,0,4*press,-7+8*press,Ease((t-210)/70));
                if(t<350)Paw(d,0,-11+17*press,.96,rose);
                break;
            case Egg.Duck:
                At(d,0,6-9*Math.Abs(Math.Sin(t*.008)),.76);
                d.PushTransform(new RotateTransform(14*Math.Sin(t*.012)));
                d.DrawDrawing(ToyArt.Plush);
                d.Pop();d.Pop();
                Heart(d,17,-11-6*Ease(t/600),.7*Ease((t-160)/130));
                break;
            case Egg.Save:
                d.PushTransform(new RotateTransform(12-21*Ease(t/320)));
                Path(d,"M-10 5 L-14 21 L-6 17 L-1 22 L2 6 M1 6 L5 22 L10 17 L16 20 L10 4",rose,cocoa,1.6);
                Oval(d,gold,0,0,15,15,cocoa,1.8);
                Oval(d,vanilla,0,0,11.8,11.8,orange,1.2);
                Paw(d,0,0,.8,edge);
                Star(d,12,-10,.92*Math.Sin(Math.PI*Ease((t-110)/620)),white);
                d.Pop();
                break;
            case Egg.Undo:case Egg.Redo:
                d.PushTransform(new ScaleTransform(egg==Egg.Undo?1:-1,1));
                d.PushTransform(new RotateTransform(280*(1-Ease(t/540))));
                Path(d,"M-16 -9 L-3 -20 L-3 -13 C19 -15 23 13 1 17 C13 10 12 -6 -3 -5 L-3 2 Z",egg==Egg.Undo?lilac:blue,cocoa,1.8);
                d.Pop();d.Pop();
                Paw(d,0,4,.5,rose);
                break;
            case Egg.Find:
                At(d,4*Math.Sin(t*.009),3*Math.Cos(t*.012));
                Path(d,"M6 6 L17 17",null,cocoa,8);
                Path(d,"M6 6 L17 17",null,gold,4);
                Oval(d,blue,-3,-3,13,13,cocoa,2.3);
                Paw(d,-3,-2,.71,edge);
                Path(d,"M-11 -8 Q-9 -12 -4 -12",null,white,2.4);
                d.Pop();
                break;
            default:DrawExtraBadge(d,egg,t);break;
        }
    }
}
