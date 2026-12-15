using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

internal sealed partial class KeyView
{
    static readonly string[] Finishes={"蜜桃奶油","薄荷汽水","香芋牛奶","晴空蓝"};
    static readonly string[] ShellSwatches={"FFCCBB","B7EFE0","DCD0FF","D8E6FF"};
    int tabIndex;
    void SelectPage(int page)
    {
        tabIndex=page;
        for(int i=0;i<4;i++){
            Field<StackPanel>("section"+i).Visibility=i==page?Visibility.Visible:Visibility.Collapsed;
            var b=Field<Button>("page"+i);
            b.Background=i==page?PanelView.Ink("69433F"):Brushes.Transparent;
            b.Foreground=i==page?Brushes.White:PanelView.Ink("603C37");
            b.FontWeight=i==page?FontWeights.Bold:FontWeights.Normal;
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
            if(i==4)continue;
            Field<Button>("page"+i).Click+=delegate{SelectPage(i);};
            Field<Button>("layout"+i).Click+=delegate{prefs.Layout=i;ShowBoard();};
            var b=new Button{Background=PanelView.Ink(ShellSwatches[i]),FontSize=13,Margin=new Thickness(3),Padding=new Thickness(0,10,0,10)};
            b.Click+=delegate{Buy(i);};Field<UniformGrid>("goods").Children.Add(b);
        }
        Field<Button>("crown").Click+=delegate{Buy(4);};
        Field<CheckBox>("eco").Click+=delegate{prefs.Eco=Field<CheckBox>("eco").IsChecked==true;Change();};
        Field<CheckBox>("autoFade").Click+=delegate{prefs.AutoFade=Field<CheckBox>("autoFade").IsChecked==true;Change();};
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
        RefreshLights();
        var pet=panel.Buddy;var a=panel.Stats;
        Field<TextBlock>("petName").Text=pet.Name;
        Field<TextBlock>("feelings").Text=pet.Mood+"   ·   饱食 "+pet.Full+"%   ·   亲密 "+pet.Bond+"%   ·   "+pet.Stage;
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
