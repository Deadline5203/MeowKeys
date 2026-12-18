using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

internal sealed partial class PanelView
{
    internal Action OnDiscovery;
    internal static DrawingImage ToyPicture(PetAction toy)
    {
        var drawing=toy==PetAction.Soccer?ToyArt.Football:toy==PetAction.TreatBall?ToyArt.Feeder:
            toy==PetAction.Duck?ToyArt.Plush:ToyArt.Tug;
        return new DrawingImage(drawing);
    }
    // 0～3 是陪玩，4～10、15～23 是快捷键，11～14 是隐藏动作。存档只记首次发现。
    void Discover(int id)
    {
        int bit=1<<id;
        if(OnDiscovery==null || actionDemo || Trail.Preview || (Buddy.Album&bit)!=0)return;
        Buddy.Album|=bit;
        OnDiscovery();
    }
    internal static DrawingImage Stamp(int id,bool found)
    {
        var art=new DrawingGroup();
        using(var d=art.Open()){
            Box(d,Brushes.Transparent,-26,-25,52,50,0);
            if(id>=4 && id<=10)DrawBadge(d,(Egg)(id-3),600);
            else if(id>=15)DrawBadge(d,(Egg)(id-7),600);
            else if(id==0 || id==1 || id==2 || id==11){
                if(id==2)At(d,4,0,.43);else At(d,0,0,.86);
                d.DrawDrawing(id==0?ToyArt.Football:id==2?ToyArt.Tug:ToyArt.Plush);
                d.Pop();
                if(id==11)Heart(d,15,-13,.84);
            }else if(id==3){
                At(d,0,4,1.42);ColliePaw(d);Pads(d,1);d.Pop();
                Heart(d,14,-13,.7);
            }else if(id==12){
                Path(d,"M-10 11 V-10 L14 -16 V5",null,cocoa,5);
                Oval(d,rose,-16,12,7,6,cocoa,2);
                Oval(d,mint,8,7,7,6,cocoa,2);
            }else if(id==13){
                Oval(d,blue,0,2,13,12,cocoa,2);
                Oval(d,white,11,8,8,7,cocoa,2);
                Star(d,-12,-12,.9,gold);
            }else{
                Heart(d,0,0,1.8);
                At(d,-11,5,.87);ColliePaw(d);d.Pop();
                At(d,11,5,.87);ColliePaw(d);d.Pop();
            }
        }
        art.Freeze();
        if(!found){
            var silhouette=new DrawingGroup();
            using(var d=silhouette.Open()){
                d.PushOpacityMask(new DrawingBrush(art));
                Box(d,Ink("D7BAA5"),-26,-25,52,50,0);
                d.Pop();
                Label(d,new FrameworkElement(),"?",0,0,19,edge,18);
            }
            silhouette.Freeze();art=silhouette;
        }
        var image=new DrawingImage(art);image.Freeze();return image;
    }
}

internal sealed partial class KeyView
{
    static readonly string[] StampNames={"接足球","护小鸭","拔河","摸肚皮","双份爪印","盖个章","送小鸭","金爪勋章","倒带","重做","小侦探","抱小鸭","听我唱","喷嚏","捂脸",
        "小剪刀","抱个满怀","小票机","新本子","探探头","躲猫猫","小风车","安全第一","撤过头啦"};
    static readonly string[] Clues={
        "等边牧叼起足球，点击足球，把球弹给它。","靠近小鸭，看它护住玩具，再点一下小鸭。","按住绳子末端的圆环，向左或向右拉一段再松手。","翻肚皮时，轻点前后爪之间的白肚皮。",
        "按 Ctrl + C 复制一张爪印卡。","单独按 Ctrl + V 盖章，复制后要先等 3 秒。","按 Ctrl + C，松开后在 3 秒内按 Ctrl + V。","按 Ctrl + S，看看它给你颁什么奖。","按 Ctrl + Z 让时间倒流。","按 Ctrl + Y 或 Ctrl + Shift + Z。","按 Ctrl + F，和边牧一起找线索。",
        "连点三次鼻尖，叫它抱来小鸭。","交替摸左右耳朵，连续三次。","按住鼻尖至少 0.6 秒再松手。","连续轻点额头五次。",
        "Ctrl + X，试试剪一小段纸。","Ctrl + A，张开双爪抱住爱心。","Ctrl + P，打印一张爪印小票。","Ctrl + N，翻开新的笔记本。",
        "Alt + Tab，在两个窗口间探探头。","Win + D，回到桌面藏一藏。","F5，转动彩色小风车。","快速连按三次 Ctrl + S，别忘了安全帽。","快速连按三次 Ctrl + Z，看它慌忙捂脸。"
    };
    int selectedStamp=-1,drawnAlbum=-1;
    const string ToyBoxHint="中键或左键点虚拟鼠标的爪印打开玩具箱，右键设置";
    bool CanOpenToyBox {get{return panel.Board && panel.Skin==PanelView.BorderCollie &&
        IsVisible && !hiddenForFullScreen && !dragging && !heldToy;}}
    void OpenToyBox()
    {
        if(!CanOpenToyBox)return;
        OpenOptions();
        SelectPage(7);
    }
    void InitAlbum()
    {
        InitEggEditor();
        InitIconGame();
        InitReport();
        selectedStamp=drawnAlbum=-1;
        Field<Button>("openAlbum").Click+=delegate{SelectPage(7);};
        Field<Button>("albumBack").Click+=delegate{SelectPage(1);};
        AddOuting(PetAction.Soccer,"足球","追足球","跑过去拍出爪印足球，再追着球跑。","D9EEFA");
        AddOuting(PetAction.TreatBall,"漏食球","拨漏食球","用前爪拨动绿球，找掉出来的小零食。","E2F2CC");
        AddOuting(PetAction.Duck,"小鸭","抱小鸭","跑到空地上，侧躺着抱住小黄鸭蹭一蹭。","FFE9B7");
        AddOuting(PetAction.Rope,"绳结","甩绳结","叼起棕色绳结，左右甩头。","FFDEDA");
        Field<CheckBox>("autoOuting").Click+=delegate{
            prefs.PlayToys=Field<CheckBox>("autoOuting").IsChecked==true;
            Remember();RefreshForm();
        };
        Field<Button>("allIdleToys").Click+=delegate{
            prefs.IdleToys=Preferences.AllToys;
            Remember();RefreshIdleToys();
        };
        Field<CheckBox>("autoInvite").Click+=delegate{
            panel.AutoInvite=prefs.AutoInvite=Field<CheckBox>("autoInvite").IsChecked==true;
            Remember();RefreshForm();
        };
        for(int i=0;i<4;i++){
            int id=i;
            var b=StampButton(id,true);
            b.Click+=delegate{
                if(!CanStartPlay())return;
                options.Close();
                if(running && panel.Board)panel.BeginTogether((PlayKind)(id+1),Environment.TickCount,true);
            };
            Field<UniformGrid>("playChoices").Children.Add(b);
        }
    }
    void AddOuting(PetAction toy,string name,string title,string hint,string color)
    {
        var b=PlayButton(PanelView.ToyPicture(toy),title,hint,color,true);
        b.Click+=delegate{PlaySelectedToy(toy);};
        Field<UniformGrid>("outingChoices").Children.Add(b);
        int bit=1<<Array.IndexOf(PanelView.OutingToys,toy);
        var choice=new CheckBox{Content=name,Tag=bit,ToolTip="待机外出时可以选"+name};
        choice.Click+=delegate{
            int mask=choice.IsChecked==true?prefs.IdleToys|bit:prefs.IdleToys & ~bit;
            if(mask==0){
                choice.IsChecked=true;
                Field<TextBlock>("idleSummary").Text="至少保留一件。想让它留在键盘旁，可关闭「待机外出」。";
                return;
            }
            prefs.IdleToys=mask;
            Remember();RefreshIdleToys();
        };
        Field<UniformGrid>("idleChoices").Children.Add(choice);
    }
    void RefreshIdleToys()
    {
        Field<CheckBox>("autoOuting").IsChecked=prefs.PlayToys;
        Field<CheckBox>("iconPlay").IsChecked=prefs.IconPlay;
        Field<CheckBox>("iconPlay").IsEnabled=prefs.PlayToys;
        Field<Button>("allIdleToys").IsEnabled=prefs.IdleToys!=Preferences.AllToys;
        int count=0;
        string selected="";
        foreach(CheckBox choice in Field<UniformGrid>("idleChoices").Children){
            bool included=(prefs.IdleToys & (int)choice.Tag)!=0;
            choice.IsChecked=included;
            if(included){count++;selected=(string)choice.Content;}
        }
        string text=count==1?"只玩"+selected:"随机轮换 "+count+" 件玩具，每轮各玩一次";
        if(prefs.IconPlay)text+="，偶尔也叼图标";
        Field<TextBlock>("idleSummary").Text=prefs.PlayToys?text+"。":"待机外出已关闭，保留选择，仍可点上方玩具手动出发。";
    }
    bool CanStartPlay()
    {
        return prefs.Board && prefs.Skin==PanelView.BorderCollie && !panel.Paused && !locked && !panel.PetOnly;
    }
    Button StampButton(int id,bool play)
    {
        bool found=(panel.Buddy.Album&(1<<id))!=0;
        string color=play?(id%2==0?"D8F3EB":"FFE4B3"):found?"C7F1E5":"F8EEE6";
        return PlayButton(PanelView.Stamp(id,play || found),play || found?StampNames[id]:"未发现",Clues[id],color,play,play || found);
    }
    static Button PlayButton(DrawingImage image,string title,string hint,string color,bool play,bool known=true)
    {
        var body=new StackPanel();
        body.Children.Add(new Image{Source=image,Height=play?28:22,MaxWidth=64,Stretch=Stretch.Uniform});
        body.Children.Add(new TextBlock{Text=title,FontSize=play?13:11,
            HorizontalAlignment=HorizontalAlignment.Center,Foreground=PanelView.Ink(known?"513334":"91645F")});
        return new Button{Content=body,ToolTip=hint,Margin=new Thickness(2,1,2,1),Padding=new Thickness(0,play?4:1,0,1),
            Background=PanelView.Ink(color)};
    }
    void RefreshAlbum()
    {
        Field<CheckBox>("autoInvite").IsChecked=prefs.AutoInvite;
        RefreshIdleToys();
        Field<Button>("tryIcon").IsEnabled=CanStartPlay() && !prefs.Game;
        Field<UniformGrid>("playChoices").IsEnabled=CanStartPlay();
        Field<UniformGrid>("outingChoices").IsEnabled=CanStartPlay() && !prefs.Game;
        Field<TextBlock>("playHint").Text=prefs.Skin!=PanelView.BorderCollie || !prefs.Board?"请选择黑白边牧和迷你键盘来陪玩。":
            locked?"请先解除桌宠锁定。":panel.Paused?"请先继续显示桌宠。":panel.PetOnly?"请先切回正常显示的应用。":
            "中键点边牧，或左键点虚拟鼠标上的爪印，可打开玩具箱。";
        if(drawnAlbum!=panel.Buddy.Album){
            drawnAlbum=panel.Buddy.Album;
            int count=0;
            var stamps=Field<UniformGrid>("stamps");
            stamps.Children.Clear();
            for(int i=0;i<StampNames.Length;i++){
                int id=i;
                if((drawnAlbum&(1<<id))!=0)count++;
                var b=StampButton(id,false);
                b.Click+=delegate{selectedStamp=id;ShowClue();};
                stamps.Children.Add(b);
            }
            string score=count+" / "+StampNames.Length;
            Field<TextBlock>("albumCount").Text=count==StampNames.Length?"全部发现！":score;
            Field<Button>("openAlbum").Content="陪玩与图鉴   ·   "+score+"     ›";
        }
        ShowClue();
    }
    void ShowClue()
    {
        Field<TextBlock>("clue").Text=selectedStamp<0?"点图标看线索，试播不计入图鉴。":
            (selectedStamp>=4 && selectedStamp<=10 || selectedStamp>=15) && (!prefs.ShortcutEggs || !prefs.Keyboard || prefs.Game)?
                "快捷键彩蛋需开启键盘显示和彩蛋，并退出游戏模式。":Clues[selectedStamp];
    }
}
