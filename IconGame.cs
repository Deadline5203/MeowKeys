using System;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

internal sealed partial class KeyView
{
    DesktopIcon readyIcon;
    bool scanningIcon,attemptedIcon,manualScan;
    int? lastIconVisit;
    int iconRequest,scanStarted;

    void InitIconGame()
    {
        Field<CheckBox>("iconPlay").Click+=delegate{
            prefs.IconPlay=Field<CheckBox>("iconPlay").IsChecked==true;
            Remember();RefreshIdleToys();
        };
        Field<Button>("tryIcon").Click+=delegate{
            if(!CanStartPlay() || prefs.Game)return;
            options.Close();
            if(running && appMode==AppMode.Normal)ScanIcon(true);
        };
    }
    void CancelIcon()
    {
        if(!attemptedIcon && !manualScan && readyIcon==null)return;
        iconRequest++;
        attemptedIcon=manualScan=false;
        readyIcon=null;
    }
    void PrepareIcon()
    {
        if(panel.PlayingAway || panel.ManualOuting)return;
        if(manualScan){
            // 图标扩展超时也不能让人一直等。过期回调不能在稍后再次触发。
            if(unchecked(Environment.TickCount-scanStarted)>=1400){
                CancelIcon();
                readyIcon=new DesktopIcon();
                panel.StartOuting();
            }
            return;
        }
        if(!panel.IconTime){
            CancelIcon();
            return;
        }
        if(!attemptedIcon && !scanningIcon && prefs.IconPlay && prefs.PlayToys && appMode==AppMode.Normal &&
           (!lastIconVisit.HasValue || unchecked((uint)(Environment.TickCount-lastIconVisit.Value))>=60000))
            ScanIcon(false);
    }
    void ScanIcon(bool manual)
    {
        if(scanningIcon){
            if(manual)ShowIconDemo(null);
            return;
        }
        var board=new Rect(Left,Top,Width,Height);
        var area=ScreenArea(Left+Width/2,Top+Height/2);
        var dpi=VisualTreeHelper.GetDpi(this);
        double zoom=Zoom;
        int request=++iconRequest;
        scanStarted=Environment.TickCount;
        scanningIcon=attemptedIcon=true;
        manualScan=manual;
        // Explorer 或图标扩展响应慢时，按键采样和正常玩具照常运行。
        var thread=new Thread(new ThreadStart(delegate{
            DesktopIcon icon=null;
            try{icon=DesktopIcon.Find(area,board,zoom,dpi.DpiScaleX,dpi.DpiScaleY);}
            catch(Exception){ /* 桌面重启、禁用辅助功能等情况按无可用图标处理。 */ }
            if(Dispatcher.HasShutdownStarted)return;
            Dispatcher.BeginInvoke(new Action(delegate{
                scanningIcon=false;
                if(request!=iconRequest || !running || dragging || appMode!=AppMode.Normal || panel.PlayingAway)return;
                manualScan=false;
                if(manual)ShowIconDemo(icon);
                else if(panel.IconTime)readyIcon=icon;
            }));
        }));
        thread.IsBackground=true;
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }
    void ShowIconDemo(DesktopIcon icon)
    {
        readyIcon=icon ?? new DesktopIcon();
        panel.StartOuting();
        StepPlay();
    }
}

internal sealed partial class PanelView
{
    // 每段空闲只在第一次出门前找一次，第二次仍留给玩具。
    internal bool IconTime {get{
        return Board && Skin==BorderCollie && !Game && !Locked && !Paused && !Picked && !Petting &&
            !QuietHours && !actionDemo && !Trail.Preview && !PlayingTogether && !Keys.StillHeld &&
            !composing && Idle>=firstOuting-2400 && Idle<=firstOuting+250;
    }}

    // 与外出路线使用同一组落点。低头到底时，嘴中心在四爪中心前方约 46 像素。
    internal const double IconReach=46,IconHeight=17;
    internal void DrawIconGame(DrawingContext d,Point ground,int direction,DesktopIcon icon,double t)
    {
        At(d,ground.X,ground.Y);
        double diameter=icon.Diameter;
        double turn=Ease(t/.48)*(1-Ease((t-3.52)/.48));
        double hold=Ease((t-1.13)/.46)*(1-Ease((t-2.78)/.46));
        double dip=Ease((t-.45)/.68)*(1-Ease((t-3.24)/.68))*(1-hold);
        double shake=hold*Math.Sin((t-1.15)*15);
        double face=Ease(t/.38)*(1-Ease((t-3.44)/.48));
        if(Effects && icon.Image!=null && hold>.02){
            // 小爪印在原地占位，松口后缩回。整个图层始终鼠标穿透。
            At(d,0,-IconHeight,Ease(hold*1.8)*Math.Max(1,diameter/40));
            Oval(d,cream,0,0,22,22,orange,1.5);
            Paw(d,0,0,1.2,rose);
            d.Pop();
        }
        RunCollie(d,new Point(-IconReach,0),turn,0,0,0,dip,shake,face:face,mirrored:direction<0);
        // 嘴先贴住图标，再随抬头缩小到能叼住的大小，松口时反向还原。
        double tx=hold*(17+4*shake),ty=-IconHeight+hold*(-22+Breath*.45+shake*4);
        if(icon.Image==null || hold>0){
            At(d,tx,ty);
            d.PushTransform(new RotateTransform(hold*(-8+14*Math.Sin((t-1.26)*15))));
            d.PushTransform(new ScaleTransform(direction*(1+.06*shake),1-.09*shake));
            if(icon.Image==null){
                Box(d,gold,-16,-13,16,12,3,edge,1.5);
                Box(d,vanilla,-17,-9,34,23,4,edge,1.5);
                Paw(d,0,3,.78,edge);
            }else{
                d.PushOpacity(Ease(hold*4));
                double size=diameter+(32-diameter)*hold;
                d.DrawImage(icon.Image,new Rect(-size/2,-size/2,size,size));
                d.Pop();
            }
            d.Pop();d.Pop();d.Pop();
        }
        if(Effects && hold>.1){
            Star(d,tx+18,ty-21,hold*.72,gold);
            At(d,tx+21,ty,hold);
            Path(d,"M0 -10 Q8 -2 3 8 M8 -8 Q13 -2 10 4",null,orange,2.3);
            d.Pop();
        }
        d.Pop();
    }
}
