using System;
using System.Windows;
using System.Windows.Media;

internal sealed partial class PanelView
{
    static void Helmet(DrawingContext d)
    {
        Path(d,"M-17 5 Q-17 -10 -6 -13 Q4 -17 13 -9 Q17 -5 17 5Z",gold,cocoa,1.9);
        Path(d,"M-4 1 L-5 -12 Q0 -17 5 -12 L4 1",orange,cocoa,1.6);
        Path(d,"M-12 -2 Q-12 -6 -9 -7",null,white,2.2);
        Box(d,gold,-20,3,40,7,3,cocoa,1.9);
        Box(d,paper,-6,-7,12,12,4,edge,1);
        Paw(d,0,-1,.44,rose);
    }
    static void TinyWindow(DrawingContext d,Brush fill,double x,double y)
    {
        At(d,x,y);
        Box(d,paper,-13,-10,26,21,4,cocoa,1.7);
        Box(d,fill,-12,-9,24,5,2);
        Oval(d,edge,-8,-6.5,1,1);
        Oval(d,edge,-5,-6.5,1,1);
        Paw(d,0,3,.58,edge);
        d.Pop();
    }
    static void DrawExtraBadge(DrawingContext d,Egg kind,double t)
    {
        double wave=Math.Sin(t*.013);
        switch(kind){
            case Egg.Cut:
                Box(d,vanilla,-17,-14,34,12,3,edge,1.5);
                Path(d,"M-10 -8 L-6 -8 M-2 -8 L2 -8 M6 -8 L10 -8",null,edge,1.6);
                At(d,-6+12*Ease(t/740),3);
                for(int side=-1;side<=1;side+=2){
                    d.PushTransform(new RotateTransform(side*(21+13*wave)));
                    Path(d,"M0 5 L-2 -14 Q-1 -21 2 -17 L2 5Z",iceKey,cocoa,1.6);
                    Oval(d,side<0?pink:blue,0,9,5,6,cocoa,1.6);
                    Oval(d,paper,0,9,2,3);
                    d.Pop();
                }
                Oval(d,gold,0,0,2.3,2.3,cocoa,1.3);
                d.Pop();break;
            case Egg.SelectAll:
                double r=18-5*Interval((int)t,100,260,690,235);
                for(int i=0;i<4;i++){
                    d.PushTransform(new RotateTransform(i*90));
                    At(d,r,r);
                    Path(d,"M-9 0 H0 V-9",null,cocoa,5);
                    Path(d,"M-9 0 H0 V-9",null,mint,2.4);
                    d.Pop();d.Pop();
                }
                Heart(d,0,0,.94+.13*wave);
                break;
            case Egg.Print:
                Box(d,paper,-11,-18,22,14,2,cocoa,1.6);
                Box(d,lilac,-17,-10,34,20,5,cocoa,1.8);
                Oval(d,blue,11,-5,2,2,cocoa,1);
                Box(d,cocoa,-13,0,26,6,2);
                d.PushClip(Shape("M-14 3 H14 V24 H-14Z"));
                PawNote(d,paper,0,-10+18*Ease((t-110)/570),0,1);
                d.Pop();break;
            case Egg.Notebook:
                Box(d,mint,-19,-13,38,28,4,cocoa,1.8);
                Path(d,"M0 -12 Q9 -17 16 -13 V10 Q9 7 0 12 Q-8 7 -16 10 V-13 Q-9 -17 0 -12Z",cream,cocoa,1.6);
                Path(d,"M0 -12 V11 M-12 -7 H-5 M-12 -2 H-6",null,edge,1.2);
                Paw(d,8,0,.56,rose);
                d.PushTransform(new ScaleTransform(Math.Cos(Math.PI*Ease((t-105)/545)),1));
                Path(d,"M0 -12 Q8 -21 15 -16 L15 7 Q8 6 0 12Z",paper,edge,1.2);
                d.Pop();break;
            case Egg.Switch:
                double offset=6*Math.Cos(t*.009);
                TinyWindow(d,lilac,offset,-5);
                TinyWindow(d,blue,-offset,5);
                break;
            case Egg.Desktop:
                Box(d,blue,-18,-14,36,25,4,cocoa,1.7);
                Box(d,paper,-14,-10,28,18,2);
                At(d,0,4*wave);
                Paw(d,0,0,.68,rose);
                d.Pop();
                Path(d,"M0 11 V16 M-9 17 H9",null,cocoa,3.5);
                break;
            case Egg.Refresh:
                d.PushTransform(new RotateTransform(420*Ease(t/850)));
                for(int n=0;n<3;n++){
                    d.PushTransform(new RotateTransform(n*120));
                    Path(d,"M0 -11 Q11 -11 12 -2 L8 -2 L15 6 L21 -4 L17 -3 Q15 -17 0 -16Z",
                        n==0?gold:n==1?blue:pink,cocoa,1.4);
                    d.Pop();
                }
                d.Pop();
                Paw(d,0,0,.56,edge);
                break;
            case Egg.Helmet:
                Helmet(d);
                Star(d,14,-12,.75+.25*wave,white);
                break;
            case Egg.Panic:
                At(d,0,0,1+.09*wave);
                Oval(d,vanilla,0,0,15,15,cocoa,1.8);
                Path(d,"M-10 -6 L-5 -3 L-10 0 M10 -6 L5 -3 L10 0 M-6 8 Q0 1 6 8",null,cocoa,2);
                Path(d,"M14 -18 Q24 -6 16 -4 Q6 -4 14 -18Z",blue,cocoa,1.5);
                d.Pop();break;
        }
    }
    // 只让空闲的爪子参加动作，按住的键仍由键显驱动。
    Vector ExtraPaw(int side)
    {
        if(egg==Egg.SelectAll)return new Vector(side*14,-13)*EggMotion;
        if(egg==Egg.Panic)return new Vector(-side*17,-37+side*3)*Interval(EggAge,260,160,760,250);
        return new Vector();
    }
}
