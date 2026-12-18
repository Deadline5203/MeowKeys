using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;

internal sealed partial class KeyView
{
    PanelView samplePet;
    DispatcherTimer sampleTimer;
    int sampleIndex,sampleStart;
    bool sampleSecond;
    static readonly string[] Examples={"我爱你","哈哈哈","摸摸"};
    void ApplyBubbles(PanelView pet)
    {
        pet.WordEffects=prefs.WordEffects;
        pet.ShortcutEggs=prefs.ShortcutEggs;
        pet.Bindings=prefs.Bindings;
        pet.FollowPointer=prefs.FollowPointer;
        pet.PlayWithPointer=prefs.PlayWithPointer;
        pet.Trail.JoinChinese=prefs.JoinChinese;
        pet.Trail.MotionStyle=prefs.BubbleMotion;
        pet.Trail.Lifetime=prefs.Life*100;
        pet.Trail.Theme=prefs.Theme;
        pet.Trail.FaceIndex=prefs.TypefaceId;
        pet.Trail.TextSize=prefs.PointSize;
    }
    void InitBubbleStudio()
    {
        Field<Button>("goInput").Click+=delegate{SelectPage(2);};
        var stage=Field<Grid>("stage");
        samplePet=new PanelView{Mini=true,Width=148,Height=122,VerticalAlignment=VerticalAlignment.Bottom,
            HorizontalAlignment=HorizontalAlignment.Center,LayoutTransform=new ScaleTransform(.78,.78),IsHitTestVisible=false};
        samplePet.Trail.Preview=true;
        samplePet.Trail.IsHitTestVisible=false;
        stage.Children.Add(samplePet);
        stage.Children.Add(samplePet.Trail);
        sampleTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(33)};
        sampleTimer.Tick+=StepExample;
        stage.IsVisibleChanged+=delegate{
            if(sampleTimer==null)return;
            if(stage.IsVisible){ ReplayExample();sampleTimer.Start(); }
            else sampleTimer.Stop();
        };
        for(int n=0;n<5;n++){
            int i=n;
            Field<Button>("motion"+i).Click+=delegate{prefs.BubbleMotion=i;Change();};
            if(i<3)Field<Button>("sample"+i).Click+=delegate{
                sampleIndex=i;RefreshForm();
            };
        }
        foreach(string id in new[]{"joinChinese","wordEffects","followPointer","playPointer","shortcutEggs"}){
            Field<CheckBox>(id).Click+=delegate{
                prefs.JoinChinese=Field<CheckBox>("joinChinese").IsChecked==true;
                prefs.WordEffects=Field<CheckBox>("wordEffects").IsChecked==true;
                prefs.ShortcutEggs=Field<CheckBox>("shortcutEggs").IsChecked==true;
                prefs.FollowPointer=Field<CheckBox>("followPointer").IsChecked==true;
                prefs.PlayWithPointer=Field<CheckBox>("playPointer").IsChecked==true;
                Change();
            };
        }
    }
    void StopBubbleStudio()
    {
        sampleTimer.Stop();
        sampleTimer.Tick-=StepExample;
        sampleTimer=null;samplePet=null;
    }
    void RefreshBubbleStudio(Brush on,Brush off)
    {
        for(int i=0;i<5;i++){
            Field<Button>("motion"+i).Background=i==prefs.BubbleMotion?on:off;
            if(i<3)Field<Button>("sample"+i).Background=i==sampleIndex?PanelView.Ink("BEEFE3"):off;
        }
        Field<CheckBox>("joinChinese").IsChecked=prefs.JoinChinese;
        Field<CheckBox>("wordEffects").IsChecked=prefs.WordEffects;
        Field<CheckBox>("shortcutEggs").IsChecked=prefs.ShortcutEggs;
        Field<CheckBox>("followPointer").IsChecked=prefs.FollowPointer;
        Field<CheckBox>("playPointer").IsChecked=prefs.PlayWithPointer;
        Field<CheckBox>("playPointer").IsEnabled=!prefs.Game && !prefs.Roam;
        Field<CheckBox>("joinChinese").IsEnabled=Field<CheckBox>("wordEffects").IsEnabled=
            prefs.ChineseBubbles && prefs.Keyboard && !prefs.Game;
        Field<CheckBox>("followPointer").IsEnabled=!prefs.Game;
        Field<TextBlock>("bubbleHint").Text=prefs.BubbleMotion==3 && !prefs.Effects?"开启粒子特效即可显示烟花":
            prefs.BubbleMotion==4 && !prefs.Effects?"开启粒子特效即可显示爪印":
            prefs.Game?"游戏模式不显示中文":!prefs.Keyboard || !prefs.ChineseBubbles?"中文上屏未开启，仅播放示例":
            (prefs.JoinChinese?"连续合并":"分词显示")+"  ·  "+(prefs.WordEffects?"表情已开启":"表情已关闭");
        if(samplePet!=null && samplePet.IsVisible)ReplayExample();
    }
    void ReplayExample()
    {
        samplePet.Clear();
        ApplyBubbles(samplePet);
        samplePet.Skin=prefs.Skin; samplePet.Hat=prefs.Hat;samplePet.Sweater=prefs.Sweater;
        samplePet.Effects=samplePet.Trail.Effects=prefs.Effects;
        sampleStart=Environment.TickCount;
        sampleSecond=sampleIndex!=0;
        samplePet.Animate(sampleStart,false);
        samplePet.Composition(false,sampleSecond?Examples[sampleIndex]:"我",sampleStart);
    }
    void StepExample(object sender,EventArgs e)
    {
        if(samplePet==null)return;
        int now=Environment.TickCount, age=unchecked(now-sampleStart);
        if(age>samplePet.Trail.Lifetime+(sampleIndex==0?850:300)){ReplayExample();return;}
        if(!sampleSecond && age>=550){
            samplePet.Composition(false,"爱你",now);
            sampleSecond=true;
        }
        Point pos;
        if(samplePet.FollowPointer && TryPointer(samplePet,out pos))
            samplePet.AimAt(pos.X-74,pos.Y-53,.033);
        samplePet.Animate(now,false);
    }
    static readonly string[] Finishes={"蜜桃奶油","薄荷汽水","香芋牛奶","晴空蓝"};
    static readonly string[] ShellSwatches={"FFCCBB","B7EFE0","DCD0FF","D8E6FF"};
    int tabIndex;
    void SelectPage(int page)
    {
        tabIndex=page;
        Field<StackPanel>("section5").Visibility=page==5?Visibility.Visible:Visibility.Collapsed;
        Field<StackPanel>("section7").Visibility=page==7?Visibility.Visible:Visibility.Collapsed;
        Field<StackPanel>("section8").Visibility=page==8?Visibility.Visible:Visibility.Collapsed;
        Field<StackPanel>("section9").Visibility=page==9?Visibility.Visible:Visibility.Collapsed;
        if(page==9)RefreshReport();
        int selected=page==9?6:page==8?editorBack==7?1:2:page==5 || page==7?1:page;
        for(int i=0;i<=6;i++){
            if(i==5)continue;
            Field<StackPanel>("section"+i).Visibility=i==page?Visibility.Visible:Visibility.Collapsed;
            var b=Field<Button>("page"+i);
            b.Background=i==selected?PanelView.Ink("69433F"):Brushes.Transparent;
            b.Foreground=i==selected?Brushes.White:PanelView.Ink("603C37");
            b.FontWeight=i==selected?FontWeights.Bold:FontWeights.Normal;
        }
        Field<ScrollViewer>("pages").ScrollToTop();
    }
    void ShowBoard()
    {
        prefs.Board=true;prefs.Roam=prefs.Game=prefs.Mini=false;
        Change();
    }
    void Buy(int n)
    {
        var pet=panel.Buddy;
        if(!pet.Choose(n))return;
        if(n==4)prefs.Hat=4;
        pet.Save(Care.FileName);
        if(n<4)ShowBoard();else Change();
    }
    void InitTabs()
    {
        var pet=panel.Buddy;
        for(int n=0;n<5;n++){
            int i=n;
            Field<Button>("light"+i).Click+=delegate{prefs.Light=i;ShowBoard();};
            Field<Button>("page"+i).Click+=delegate{SelectPage(i);};
            if(i==4)continue;
            Field<Button>("layout"+i).Click+=delegate{prefs.Layout=i;ShowBoard();};
            var b=new Button{Background=PanelView.Ink(ShellSwatches[i]),FontSize=13,Margin=new Thickness(3),Padding=new Thickness(0,10,0,10)};
            b.Click+=delegate{Buy(i);};Field<UniformGrid>("goods").Children.Add(b);
        }
        Field<Button>("crown").Click+=delegate{Buy(4);};
        Field<CheckBox>("eco").Click+=delegate{prefs.Eco=Field<CheckBox>("eco").IsChecked==true;Change();};
        Field<CheckBox>("autoFade").Click+=delegate{prefs.AutoFade=Field<CheckBox>("autoFade").IsChecked==true;Change();};
        Field<CheckBox>("hideFullScreen").Click+=delegate{SetHideFullScreen(Field<CheckBox>("hideFullScreen").IsChecked==true);};
        foreach(string id in new[]{"bright","tempo"}){
            Field<Slider>(id).ValueChanged+=delegate{
                if(updating)return;
                prefs.Bright=(int)Field<Slider>("bright").Value;
                prefs.Tempo=(int)Field<Slider>("tempo").Value;
                panel.Bright=prefs.Bright;panel.Tempo=prefs.Tempo;
                RefreshLights();panel.InvalidateVisual();
            };
        }
        var input=Field<TextBox>("petInput");
        input.Text=pet.Name;
        Action rename=delegate{
            string s=input.Text.Trim();
            if(s.Length>0 && s.Length<=8 && !char.IsHighSurrogate(s[s.Length-1]) && s.IndexOfAny(new[]{'\r','\n','\t'})<0){
                pet.Name=s;pet.Save(Care.FileName);RefreshForm();
            }
            input.Text=pet.Name;
        };
        Field<Button>("rename").Click+=delegate{rename();};
        input.KeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
            if(e.Key==System.Windows.Input.Key.Enter){rename();e.Handled=true;}
        };
        Field<Button>("feed").Click+=delegate{
            if(panel.Paused || !pet.Feed())return;
            pet.Save(Care.FileName);
            if(pet.WriteError){RefreshForm();return;}
            options.Close();panel.Snack(Environment.TickCount);
        };
        SelectPage(tabIndex);
    }
    void RefreshLights()
    {
        Field<TextBlock>("brightValue").Text=prefs.Bright+"%";
        Field<TextBlock>("tempoValue").Text=prefs.Tempo+"%";
        Field<Slider>("bright").IsEnabled=prefs.Light!=0;
        Field<Slider>("tempo").IsEnabled=prefs.Light!=0 && prefs.Bright>0;
    }
    static string Badge(bool won,string title,string goal)
    {
        return (won?"★   ":"☆   ")+title+"      "+(won?"已达成":goal);
    }
    void RefreshTabs(Brush on,Brush off)
    {
        for(int i=0;i<5;i++){
            if(i<4)Field<Button>("layout"+i).Background=prefs.Layout==i?on:off;
            Field<Button>("light"+i).Background=prefs.Light==i?PanelView.Ink("BEEFE3"):off;
        }
        Field<TextBlock>("footprint").Text=prefs.Board?Math.Round(Width)+" × "+Math.Round(Height)+"  ·  含鼠标":"选择布局或灯效切到迷你键盘";
        Field<Slider>("bright").Value=prefs.Bright;
        Field<Slider>("tempo").Value=prefs.Tempo;
        Field<CheckBox>("eco").IsChecked=prefs.Eco;
        Field<CheckBox>("autoFade").IsChecked=prefs.AutoFade;
        Field<CheckBox>("hideFullScreen").IsChecked=prefs.HideFullScreen;
        RefreshLights();
        var pet=panel.Buddy;var a=panel.Stats;
        Field<TextBlock>("petName").Text=pet.Name;
        Field<TextBlock>("feelings").Text=panel.Feeling+"   ·   饱食 "+pet.Full+"%   ·   亲密 "+pet.Bond+"%   ·   "+pet.Stage;
        var daily=Field<TextBlock>("dailyBond");
        daily.Visibility=prefs.Skin==PanelView.BorderCollie?Visibility.Visible:Visibility.Collapsed;
        daily.Text="今日互动   "+(pet.Done(Interaction.Pat)?"✓":"○")+" 摸头    "+
            (pet.Done(Interaction.Five)?"✓":"○")+" 击掌    "+(pet.Done(Interaction.Duck)?"✓":"○")+
            " 陪玩小鸭    "+(pet.Bond==100?"亲密已满":"每项 +2");
        Field<TextBlock>("fish").Text=Field<TextBlock>("wallet").Text="小鱼干 × "+pet.Fish;
        var feed=Field<Button>("feed");
        feed.Content=panel.Paused?"暂停中":pet.Full>=100?"吃饱啦":pet.Fish==0?"等待小鱼干":"喂一条  ·  饱食 +25";
        feed.IsEnabled=pet.Fish>0 && pet.Full<100 && !panel.Paused;
        Field<TextBlock>("income").Text="每陪伴 10 分钟获得 1 条，还需 "+(10-a.MinutesMs/60000%10)+" 分钟。点击兑换并使用。";
        for(int i=0;i<5;i++){
            var b=i==4?Field<Button>("crown"):(Button)Field<UniformGrid>("goods").Children[i];
            bool selected=i==4?prefs.Hat==4:pet.Finish==i;
            b.Content=(i==4?"金色小皇冠":Finishes[i])+"   ·   "+(selected?"使用中":pet.Has(i)?"换上":Care.Price[i]+" 条");
            b.IsEnabled=pet.Has(i) || pet.Fish>=Care.Price[i];
        }
        Field<TextBlock>("badges").Text=Badge(a.Xp>=1000,"千次击掌","累计 1000 次按键或点击")+"\n"+
            Badge(a.Best>=10,"连击高手","连续敲击同一键 10 次")+"\n"+
            Badge(pet.Meals>=1,"第一口鱼干","喂食 1 次")+"\n"+
            Badge(pet.Bond>=80,"形影不离","亲密达到 80%")+"\n"+
            Badge((pet.Owned&15)==15,"收藏家","集齐 4 种键盘配色");
    }
}
