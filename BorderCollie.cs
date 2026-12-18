using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal sealed partial class PanelView
{
    internal const int BorderCollie=5;
    // 与图集的黑毛、白毛和冷灰阴影一致，独立于键盘的暖色主题。
    static readonly Brush collieCoat=Ink("232427"),collieLight=Ink("43454B"),
        collieWhite=Ink("F8F9FA"),collieShade=Ink("D8DCE2"),collieLine=Ink("18191C");

    // 四张插画共用一份透明图集，切片仍按照原稿的像素坐标标注。
    static class CollieArt
    {
        static BitmapSource Load(string name)
        {
            using(var stream=typeof(PanelView).Assembly.GetManifestResourceStream(name)){
                var bmp=new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption=BitmapCacheOption.OnLoad;
                bmp.StreamSource=stream;
                bmp.DecodePixelWidth=627;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
        }
        static BitmapSource Part(int x,int y,int w,int h,BitmapSource source=null)
        {
            var bmp=new CroppedBitmap(source??sheet,new Int32Rect(x/2,y/2,w/2,h/2));
            bmp.Freeze();
            return bmp;
        }
        static readonly BitmapSource sheet=Load("CollieStory.png");
        internal static readonly BitmapSource Head=Part(76,24,522,524);
        internal static readonly BitmapSource Rest=Part(672,24,522,524);
        internal static readonly BitmapSource Full=Part(80,572,510,678);
        internal static readonly BitmapSource Nap=Part(616,832,624,394);
        internal static readonly Rect Face=new Rect(0,0,100,96);
        // 转头图集按从左到右、从上到下的顺序，由微侧脸过渡到完整侧脸。
        internal static class Turn
        {
            static readonly BitmapSource sheet=Load("CollieTurn.png");
            internal static readonly BitmapSource[] Faces={
                Part(0,0,626,626,sheet),Part(626,0,626,626,sheet),
                Part(0,626,626,626,sheet),Part(626,626,626,626,sheet)
            };
        }
    }

    static void CollieEye(DrawingContext d,bool left,double gaze,double gazeY,bool surprised,
        bool happy,double blink,int expression)
    {
        double x=left?38:62.6,y=left?38:43.5;
        if(expression==6){Heart(d,x,y,.83);return;}
        if(expression==3){Star(d,x,y,1.06,gold);return;}
        if(happy || expression==7 || blink>.02){
            // 眨眼时仅揭开闭眼图对应的眼窝，鼻子和嘴保持原来的位置。
            double close=happy || expression==7?1:Ease(blink*1.45);
            d.PushOpacity(close);
            d.PushClip(new EllipseGeometry(new Point(x,y+1),7.6,7.6));
            d.DrawImage(CollieArt.Rest,CollieArt.Face);
            d.Pop();d.Pop();
            if(expression==7){
                At(d,x,y);
                Path(d,left?"M-5 -4 L4 1 L-5 4":"M5 -4 L-4 1 L5 4",null,collieWhite,2.1);
                d.Pop();
            }
            return;
        }
        if(surprised || Math.Abs(gaze)+Math.Abs(gazeY)>.05){
            double scale=surprised?1.28:1.06;
            d.PushClip(new EllipseGeometry(new Point(x,y),4.25,4.15));
            d.PushTransform(new TranslateTransform(gaze*.29,gazeY*.29));
            d.PushTransform(new ScaleTransform(scale,scale,x,y));
            d.DrawImage(CollieArt.Head,CollieArt.Face);
            d.Pop();d.Pop();d.Pop();
        }
        At(d,x,y);
        if(expression==2){
            Oval(d,blue,0,3,3.5,1.4);
            Oval(d,iceKey,left?-3:3,7,2.1,3.5,collieLine,.65);
        }
        d.Pop();
    }
    static void CollieHat(DrawingContext d,int hat)
    {
        if(hat==0)return;
        At(d,50,40);
        d.PushTransform(new RotateTransform(13));
        double size=hat==3?.78:.86;
        At(d,-50*size,-44*size,size);
        Dress(d,hat);
        d.Pop();d.Pop();d.Pop();
    }
    // 两边的耳根位置随原画倾斜。耳尖绕各自的耳根旋转。
    static void FoldedEar(DrawingContext d,BitmapSource face,bool left,double bend)
    {
        d.PushTransform(new RotateTransform(bend*(left?-14:14),left?32:78,left?12:25));
        d.PushClip(Shape(left?"M0 0 H34 L29 12 L10 24 H0Z":"M78 11 H100 V48 L84 39 L74 25Z"));
        d.DrawImage(face,CollieArt.Face);
        d.Pop();d.Pop();
    }
    static void CollieHead(DrawingContext d,bool sleepy,bool happy,double gaze,double gazeY,
        bool surprised,int hat,bool yawn,int expression,double blink,double left,double right,double wink=0)
    {
        BitmapSource face=sleepy?CollieArt.Rest:CollieArt.Head;
        bool twitch=left!=0 || right!=0;
        if(twitch)d.PushClip(Shape("M0 0 H100 V96 H0Z M0 0 H29 L24 11 L9 22 H0Z M81 13 H100 V47 L86 38 L78 24Z"));
        d.DrawImage(face,CollieArt.Face);
        if(twitch){
            d.Pop();
            FoldedEar(d,face,true,left);
            FoldedEar(d,face,false,right);
        }
        if(sleepy){
            if(yawn)Oval(d,rose,46,67,5,6,collieLine,1.6);
        }else{
            CollieEye(d,true,gaze,gazeY,surprised,happy,Math.Max(blink,-wink),expression);
            CollieEye(d,false,gaze,gazeY,surprised,happy,Math.Max(blink,wink),expression);
        }
        CollieHat(d,hat);
    }

    static void CollieArm(DrawingContext d,Point shoulder,Vector span,int side,bool dressed=false,double flex=1)
    {
        // 以肩为原点，局部 Y 轴指向按键。两段共用弯曲方向，爪心始终对准原来的触点。
        double length=span.Length;
        double bend=side*Math.Min(36,length*.32)*flex;
        At(d,shoulder.X,shoulder.Y);
        d.PushTransform(new RotateTransform(Math.Atan2(-span.X,span.Y)*180/Math.PI));
        var arm=new StreamGeometry();
        using(var g=arm.Open()){
            g.BeginFigure(new Point(0,0),false,false);
            g.QuadraticBezierTo(new Point(bend,length*.36),new Point(0,length),true,true);
        }
        arm.Freeze();
        d.DrawGeometry(null,Outline(collieLine,20),arm);
        d.DrawGeometry(null,Outline(collieShade,16),arm);
        d.PushTransform(new TranslateTransform(-side*1.25,0));
        d.DrawGeometry(null,Outline(collieWhite,13.5),arm);
        d.Pop();
        // 在同一条二次曲线上取前段，形成深色肩毛和白爪的分界。
        double t=dressed?.72*Ease((length-10)/26):.4*Ease((length-30)/42);
        if(t>.01){
            var sleeve=new StreamGeometry();
            using(var g=sleeve.Open()){
                g.BeginFigure(new Point(0,0),false,false);
                g.QuadraticBezierTo(new Point(bend*t,length*.36*t),
                    new Point(2*t*(1-t)*bend,length*t*(.72+.28*t)),true,true);
            }
            sleeve.Freeze();
            if(dressed){
                d.DrawGeometry(null,Outline(Wool.Navy,23),sleeve);
                d.DrawGeometry(null,Outline(Wool.Stripes,20),sleeve);
                At(d,2*t*(1-t)*bend,length*t*(.72+.28*t));
                d.PushTransform(new RotateTransform(Math.Atan2(-2*bend*(1-2*t),length*(.72+.56*t))*180/Math.PI));
                Box(d,Wool.Denim,-11,-1,22,7,3,Wool.Navy,1.6);
                for(int i=-8;i<=8;i+=4) d.DrawLine(Outline(Wool.Sky,1),new Point(i,1),new Point(i,4));
                d.Pop();d.Pop();
            }else{
                d.DrawGeometry(null,Outline(collieCoat,16),sleeve);
                d.PushTransform(new TranslateTransform(-side*3,0));
                d.DrawGeometry(null,Outline(collieLight,4),sleeve);
                d.Pop();
            }
        }
        d.Pop();d.Pop();
    }
    static void ColliePaw(DrawingContext d)
    {
        Path(d,"M-12 3 C-12 -6 -7 -10 0 -10 C8 -10 12 -5 12 3 Q12 10 5 9 Q1 12 -4 9 Q-12 10 -12 3Z",collieWhite,collieLine,2.3);
        Path(d,"M-10 4 Q0 9 10 3 Q9 9 5 8 Q1 11 -4 8 Q-9 9 -10 4Z",collieShade);
        Path(d,"M-4 9 Q-6 6 -4 3 M5 9 Q6 6 5 3",null,collieLight,1.45);
        Path(d,"M-7 -3 Q-5 -6 -2 -6",null,white,1.8);
    }
    static void CollieTail(DrawingContext d,double root,double mid,double tip)
    {
        d.PushTransform(new RotateTransform(root*.55+mid*.4+tip*.4,2,2));
        const string outline="M-5 -2 Q16 2 25 -11 C35 -28 45 -33 60 -32 L56 -28 L65 -29 Q69 -12 56 -2 L61 -3 Q54 9 37 10 L40 12 Q20 17 -5 9Z";
        Path(d,outline,collieCoat,collieLine,2.6);
        d.PushClip(Shape(outline));
        Path(d,"M12 1 Q26 -2 33 -16 L48 -21 Q36 -14 32 -6 L34 -6 Q26 1 12 1Z",collieLight);
        Path(d,"M25 -30 Q39 -20 38 -13 L44 -17 L43 -9 Q52 -12 54 -7 L53 3 L71 -2 V-39 H25Z",collieWhite);
        Path(d,"M39 -6 Q55 -12 67 -26 L63 -4 L45 4Z",collieShade);
        d.Pop();d.Pop();
    }
    void CollieBody(DrawingContext d)
    {
        if(Sleeping && !Picked){
            d.DrawImage(CollieArt.Nap,new Rect(6,35+Breath*.5,120,76));
            if(!Dream(d,45,132)){
                Label(d,this,"Z",37,31+Breath,15,edge,20);
                Label(d,this,"Z",48,17+Breath,11,edge,16);
            }
            return;
        }
        if(!Walking && !Picked && !Falling){
            // 原画的坐姿、搭爪和尾巴保持完整，眼神与饰品按坐姿眼线定位。
            At(d,26,1+Breath*.4);
            d.DrawImage(CollieArt.Full,new Rect(0,0,84,111));
            At(d,.45,3.9,.67);
            CollieEye(d,true,LookX,LookY,false,Petting,Blink,MoodFace);
            CollieEye(d,false,LookX,LookY,false,Petting,Blink,MoodFace);
            CollieHat(d,Hat);
            d.Pop();d.Pop();
            return;
        }
        double step=Walking?Math.Sin(Stride):0;
        double swing=Picked?Math.Sin(Now*.009)*6:0;
        double lift=Picked?4:Math.Abs(step)*2;
        At(d,0,1-lift+Squash*4);
        d.PushTransform(new RotateTransform(swing+step*2,60,32));
        At(d,78,89,.69);
        Tail(d,Walking?.8:0);
        d.Pop();
        Oval(d,collieCoat,60,75,27,24,collieLine,2.5);
        for(int side=-1;side<=1;side+=2){
            At(d,60+side*19,91-side*step*3,.68);
            ColliePaw(d);
            d.Pop();
        }
        for(int side=-1;side<=1;side+=2){
            At(d,60+side*11,68);
            d.PushTransform(new RotateTransform(side*step*9-swing-side*(Picked?19:4)));
            double length=29+side*step*5;
            Box(d,collieWhite,-7,-4,14,length+5,7,collieLine,2.2);
            At(d,0,length,.8);
            ColliePaw(d);
            d.Pop();d.Pop();d.Pop();
        }
        At(d,19+LookX*.4,3+LookY*.3+Breath*.35,.82);
        d.PushTransform(new RotateTransform(LookX+MoodTilt+Cuddle*10,50,63));
        Cat(d,Yawn,MoodHappy || Petting,LookX,Picked,Skin,Hat,LookY,Yawn,MoodFace,Blink,Ear(-1),Ear(1));
        d.Pop();d.Pop();d.Pop();d.Pop();
    }
}
