using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

internal enum PetAction { Chase, Cuddle, Groom, Stretch, Snack, Nap, Soccer, TreatBall, Duck, Rope,
    Typing, Nose, Ear, Five, Surprise, Song, Chin, Sneeze, Hide, Sad,
    SideNap, Belly, Ask, Listen, Glance, Stroke, Scratch, DuckNap }

internal sealed partial class KeyView
{
    PanelView actionPet;
    DispatcherTimer actionTimer;
    PetAction chosenAction;
    int actionStart;

    void InitActionPreview()
    {
        // 预览单独创建桌宠，只推进动画，不连接键鼠、统计或养成存档。
        actionPet=new PanelView{Board=true,DeckScale=1,Eco=false,Light=0};
        actionPet.SetLayout(3,panel.Buddy.Finish);
        actionPet.Width=actionPet.BoardWidth;
        actionPet.Height=actionPet.BoardHeight;
        var stage=Field<Viewbox>("actionStage");
        stage.Child=actionPet;
        actionTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(33)};
        actionTimer.Tick+=StepAction;
        stage.IsVisibleChanged+=delegate{
            if(actionTimer==null)return;
            if(stage.IsVisible){PlayAction(chosenAction);actionTimer.Start();}
            else actionTimer.Stop();
        };
        Field<Button>("openActions").Click+=delegate{SelectPage(5);};
        Field<Button>("backToPet").Click+=delegate{SelectPage(1);};
        Field<CheckBox>("sweater").Click+=delegate{
            prefs.Sweater=Field<CheckBox>("sweater").IsChecked==true;
            Change();
        };
        Field<CheckBox>("playToys").Click+=delegate{
            prefs.PlayToys=Field<CheckBox>("playToys").IsChecked==true;
            Change();
        };
        var buttons=Field<UniformGrid>("actions").Children;
        for(int i=0;i<buttons.Count;i++){
            var action=(PetAction)i;
            ((Button)buttons[i]).Click+=delegate{PlayAction(action);};
        }
    }
    void RefreshToys()
    {
        var toggle=Field<CheckBox>("playToys");
        toggle.IsChecked=prefs.PlayToys;
        bool collie=prefs.Skin==PanelView.BorderCollie;
        toggle.Visibility=collie?Visibility.Visible:Visibility.Collapsed;
        var grid=Field<UniformGrid>("actions");
        var shirt=Field<CheckBox>("sweater");
        shirt.IsChecked=prefs.Sweater;
        shirt.Visibility=toggle.Visibility;
        grid.Columns=collie?4:3;
        // 边牧有七行按钮，给下方的触发说明留出两行空间。
        foreach(Button button in grid.Children)
            button.Padding=collie?new Thickness(2,2,2,2):new Thickness(3,7,3,7);
        var nap=(Button)grid.Children[(int)PetAction.Nap];
        nap.Content=collie?"做梦":"睡醒";
        nap.ToolTip=collie?"开启粒子特效后，空闲约一分钟就会做梦":null;
        var stretch=(Button)grid.Children[(int)PetAction.Stretch];
        stretch.ToolTip=collie?"在迷你键盘上轻点熟睡的边牧，打字会直接回到按键动作":null;
        Field<Viewbox>("actionStage").Height=collie?118:190;
        for(int i=(int)PetAction.Soccer;i<grid.Children.Count;i++)
            grid.Children[i].Visibility=toggle.Visibility;
        if(!collie && chosenAction>=PetAction.Soccer)chosenAction=PetAction.Chase;
    }
    void PlayAction(PetAction action)
    {
        chosenAction=action;
        var buttons=Field<UniformGrid>("actions").Children;
        for(int i=0;i<buttons.Count;i++){
            var button=(Button)buttons[i];
            bool active=i==(int)action;
            button.Background=PanelView.Ink(active?"BEEFE3":"F8E6D6");
            if(active){
                Field<TextBlock>("actionTitle").Text=button.Content.ToString();
                Field<TextBlock>("actionHint").Text=button.ToolTip==null?
                    "循环试播，点击可重播。预览不消耗小鱼干，不计入养成和统计。":
                    "回到桌面试试，"+button.ToolTip+"。";
            }
        }
        actionPet.Skin=prefs.Skin;actionPet.Hat=prefs.Hat;actionPet.Sweater=prefs.Sweater;
        actionPet.SetLayout(3,panel.Buddy.Finish);
        actionPet.Effects=prefs.Effects;
        actionStart=Environment.TickCount;
        actionPet.BeginAction(action,actionStart);
    }
    void StepAction(object sender,EventArgs e)
    {
        int now=Environment.TickCount;
        if(!actionPet.PreviewFrame(chosenAction,now,unchecked(now-actionStart))){
            actionStart=now;
            actionPet.BeginAction(chosenAction,now);
        }
    }
    void StopActionPreview()
    {
        actionTimer.Stop();
        actionTimer.Tick-=StepAction;
        actionTimer=null;actionPet=null;
        if(tabIndex==5)tabIndex=1;
    }
}

internal sealed partial class PanelView
{
    Point? previewPointer;
    int previewStep;
    PetAction? previewToy;
    internal void BeginAction(PetAction action,int now)
    {
        Clear();
        actionDemo=true;
        scratchAt=0;
        bool toy=action>=PetAction.Soccer && action<=PetAction.Rope;
        previewToy=toy?(PetAction?)action:null;
        Width=toy?PlaySpace.SceneWidth:BoardWidth;
        Height=toy?PlaySpace.SceneHeight:BoardHeight;
        previewStep=0;
        previewPointer=null;
        started=true;Now=lastInput=now;
        nextAction=int.MaxValue;
        switch(action){
            case PetAction.Chase:lastInput=unchecked(now-1000);break;
            case PetAction.Groom:
            case PetAction.Stretch:
                if(action==PetAction.Stretch && Skin==BorderCollie){
                    lastInput=unchecked(now-64800);
                    break;
                }
                pose=action==PetAction.Groom?1:2;
                poseLength=pose==1?1940:2260;poseStart=now;
                break;
            case PetAction.Snack:Snack(now);break;
            case PetAction.Nap:lastInput=unchecked(now-(Skin==BorderCollie?59500:57800));break;
            case PetAction.Chin:lastInput=unchecked(now-21600);break;
            case PetAction.SideNap:lastInput=unchecked(now-60000);break;
            case PetAction.Belly:lastInput=unchecked(now-71000);break;
            case PetAction.Ask:lastInput=unchecked(now-1200);break;
            case PetAction.Listen:lastInput=unchecked(now-3400);break;
            case PetAction.Glance:lastInput=unchecked(now-23200);break;
            case PetAction.Stroke:lastInput=unchecked(now-1200);break;
            case PetAction.Scratch:scratchAt=6000;lastInput=unchecked(now-5690);break;
            case PetAction.DuckNap:duckBed=true;lastInput=unchecked(now-60000);break;
            case PetAction.Sneeze:StartTrick(Trick.Sneeze,1,now);break;
            case PetAction.Hide:StartTrick(Trick.Hide,1,now);break;
            case PetAction.Surprise:StartTrick(Trick.Surprise,1,now);break;
            case PetAction.Song:StartTrick(Trick.Song,-1,now);break;
        }
        PreviewFrame(action,now,0);
    }
    internal bool PreviewFrame(PetAction action,int now,int age)
    {
        int duration=previewToy.HasValue?PlaySpace.PlayMs:action==PetAction.Chase?3200:2700;
        if(action==PetAction.Nap)duration=Skin==BorderCollie?6100:4700;
        if(action==PetAction.Belly)duration=6200;
        if(action==PetAction.Glance || action==PetAction.SideNap || action==PetAction.DuckNap)duration=4400;
        if(action==PetAction.Stroke)duration=3600;
        if(action==PetAction.Ask || action==PetAction.Stretch)duration=3400;
        if(age>=duration)return false;
        switch(action){
            case PetAction.Stroke:
                double stroke=age<2650?-30*Math.Cos(age*.0065):115;
                previewPointer=age<2650?(Point?)new Point(BoardCenter+stroke,31):null;
                AimAt(stroke,-30,ClampTo(unchecked(now-Now)*.001,0,.05));
                break;
            case PetAction.Ask:
                double dx=age<2620?32:114;
                previewPointer=age<2620?(Point?)new Point(BoardCenter+dx,85):null;
                AimAt(dx,24,ClampTo(unchecked(now-Now)*.001,0,.05));
                break;
            case PetAction.Stretch:
                if(Skin==BorderCollie && previewStep==0 && age>=520){Pat(now);previewStep++;}
                break;
            case PetAction.Sad:
                if(previewStep<2 && age>=previewStep*215){
                    CollieKey(8,now);PerformStrike(8,now);previewStep++;
                }
                break;
            case PetAction.Typing:
                // 直接驱动预览键帽，不发按键事件，也不接入统计。
                if(previewStep<14 && age>=previewStep*115){
                    PerformStrike(previewStep%2==0?65:68,now);
                    previewStep++;
                }
                break;
            case PetAction.Nose:
            case PetAction.Ear:
            case PetAction.Five:
                if(previewStep<2 && age>=previewStep*1300){
                    int side=previewStep==0?1:-1;
                    if(action==PetAction.Nose)StartTrick(Trick.Nose,side,now);
                    if(action==PetAction.Ear)StartTrick(Trick.Ear,-side,now);
                    if(action==PetAction.Five)StartTrick(Trick.Five,side,now);
                    previewStep++;
                }
                break;
            case PetAction.Chase:
                // 第一回靠近后停留，第二回迅速移开，展示扑空时的表情。
                double x=-116+81*Ease(age/580.0)-80*Ease((age-790)/340.0);
                double y=8-31*Ease((age-380)/275.0);
                if(age>=1350){
                    x=116-84*Ease((age-1350)/440.0)+88*Ease((age-1630)/135.0);
                    y=-12+27*Ease((age-1350)/390.0);
                }
                previewPointer=age>1990 || age>1110 && age<1350?(Point?)null:new Point(BoardCenter+x,61+y);
                AimAt(x,y,Math.Min(.05,Math.Max(0,unchecked(now-Now))*.001));
                break;
            case PetAction.Cuddle:
                if(previewStep<3 && age>=previewStep*470){Pat(now);previewStep++;}
                break;
            case PetAction.Nap:
                if(previewStep==0 && age>=3460){Pat(now);previewStep++;}
                break;
        }
        Animate(now,false);
        InvalidateVisual();
        return true;
    }
    void DrawPreviewPointer(DrawingContext d)
    {
        if(!previewPointer.HasValue)return;
        var p=previewPointer.Value;
        At(d,p.X,p.Y);
        Path(d,"M0 0 L1 22 7 16 11 25 16 23 11 14 20 14Z",white,cocoa,1.8);
        d.Pop();
    }
}
