using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

internal sealed partial class KeyView
{
    // 造型编号会写入旧版配置，新增造型只追加到末尾。
    internal static readonly string[] Animals={"三花","橘猫","黑猫","柴犬","白兔","黑白边牧"};
    static readonly string[] Accessories={"无饰品","蝴蝶结","绒帽","墨镜","皇冠"};
    static readonly string[] Modes={"mini","standard","roam","game","board"};
    static readonly string[] Choices={"keyboard","mouse","effects","keysSound","voice"};
    void InitStudio()
    {
        foreach(string id in Modes)
        {
            Field<Button>(id).Click+=delegate{
                prefs.Board=id=="board";prefs.Game=id=="game";prefs.Roam=id=="roam";prefs.Mini=id=="mini" || prefs.Roam;
                Change();
            };
        }
        for(int n=0;n<Animals.Length;n++)
        {
            int i=n;
            var row=new StackPanel();
            row.Children.Add(new Image{Source=PanelView.Portrait(i,0),Height=36,Width=50});
            row.Children.Add(new TextBlock{Text=Animals[i],TextAlignment=TextAlignment.Center,Margin=new Thickness(0,4,0,0),FontSize=12});
            var b=new Button{Content=row,Margin=new Thickness(2,0,2,0),Padding=new Thickness(0,6,0,5)};
            b.Click+=delegate{prefs.Skin=i;Change();};
            Field<UniformGrid>("skins").Children.Add(b);
        }
        for(int n=0;n<Accessories.Length;n++)
        {
            int i=n;
            var b=new Button{Content=Accessories[i],Margin=new Thickness(2,0,2,0),FontSize=12,Padding=new Thickness(0,4,0,4)};
            b.Click+=delegate {prefs.Hat=i;Change();};
            Field<UniformGrid>("hats").Children.Add(b);
        }
        foreach(string id in Choices)
        {
            Field<CheckBox>(id).Click+=delegate{
                prefs.Keyboard=Field<CheckBox>("keyboard").IsChecked==true;
                prefs.Mouse=Field<CheckBox>("mouse").IsChecked==true;
                prefs.Effects=Field<CheckBox>("effects").IsChecked==true;
                prefs.Voice=Field<CheckBox>("voice").IsChecked==true;
                prefs.KeysSound=Field<CheckBox>("keysSound").IsChecked==true;
                if(id=="voice" && prefs.Voice)Tone(Environment.TickCount,true);
                if(id=="keysSound" && prefs.KeysSound)Tone(Environment.TickCount,false);
                Change();
            };
        }
    }
    void RefreshStudio(Brush on,Brush off)
    {
        var a=panel.Stats;
        Field<TextBlock>("modeHint").Text=prefs.Board?"迷你键盘 · 按下时键帽亮起，爪子跟着你的指尖移动":prefs.Game?"绿色灯表示刚收到输入，灰色表示关闭，红色表示滚轮不可用":
            prefs.Roam?"闲时在桌面底部散步，拖起后松开会落地，锁定后停在原位":
            prefs.Mini?"轻点摸头，按住拖动。按键会从宠物头顶飘起来":"保留当前按键和暂停按钮，右键打开设置";
        bool[] values={prefs.Keyboard,prefs.Mouse,prefs.Effects,prefs.KeysSound,prefs.Voice};
        for(int i=0;i<Choices.Length;i++)Field<CheckBox>(Choices[i]).IsChecked=values[i];
        for(int i=0;i<Animals.Length;i++)((Button)Field<UniformGrid>("skins").Children[i]).Background=i==prefs.Skin?on:Brushes.Transparent;
        for(int i=0;i<Accessories.Length;i++){
            var b=(Button)Field<UniformGrid>("hats").Children[i];
            b.Background=i==prefs.Hat?on:off;
            b.IsEnabled=i==4?panel.Buddy.Has(4):i<=a.Level;
            b.Content=b.IsEnabled?Accessories[i]:i==4?"小铺解锁":"Lv."+i+" "+Accessories[i];
        }
        Field<TextBlock>("unlock").Text=a.Level<3?"再获得 "+(500-a.Xp%500)+" 点经验解锁"+Accessories[a.Level+1]:"等级饰品已全部解锁";
        Field<TextBlock>("level").Text="Lv. "+a.Level+"   "+Animals[prefs.Skin];
        Field<TextBlock>("xp").Text=(a.Xp%500)+" / 500 XP     ·     今日陪伴 "+a.MinutesMs/60000+" 分钟";
        Field<Border>("progress").Width=(a.Xp%500)/500.0*346;
        var grid=Field<UniformGrid>("numbers");
        grid.Children.Clear();
        foreach(string line in new[]{"键盘  "+a.Keyboard,"点击  "+a.Clicks,"最高连击  "+a.Best})
            grid.Children.Add(new TextBlock{Text=line,FontSize=13,TextAlignment=TextAlignment.Center});
    }
}
