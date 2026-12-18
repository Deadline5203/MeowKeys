using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

internal sealed partial class Preferences
{
    internal readonly Dictionary<string,PanelView.Egg> Bindings=new Dictionary<string,PanelView.Egg>();
    internal static readonly string[] Modifiers={"Ctrl","Ctrl+Shift","Alt","Alt+Shift","Win","Win+Shift","单个 F 键"};
    internal static readonly List<string> MainKeys=MakeMainKeys();
    static List<string> MakeMainKeys()
    {
        var keys=new List<string>();
        for(char ch='A';ch<='Z';ch++)keys.Add(ch.ToString());
        for(int i=0;i<=9;i++)keys.Add(i.ToString());
        keys.AddRange(new[]{"Tab","Enter","空格","←","↑","→","↓"});
        for(int i=1;i<=12;i++)keys.Add("F"+i);
        return keys;
    }
    internal static bool ValidChord(string chord)
    {
        int sep=chord.LastIndexOf('+');
        if(sep<0)return chord.Length>1 && chord.StartsWith("F",StringComparison.Ordinal) && MainKeys.Contains(chord);
        int mod=Array.IndexOf(Modifiers,chord.Substring(0,sep));
        return mod>=0 && mod<Modifiers.Length-1 && MainKeys.Contains(chord.Substring(sep+1));
    }
    void LoadBinding(string chord,string name)
    {
        PanelView.Egg effect;
        if(ValidChord(chord) && Enum.TryParse(name,out effect) && effect!=PanelView.Egg.None &&
           Enum.IsDefined(typeof(PanelView.Egg),effect) && effect.ToString()==name)
            Bindings[chord]=effect;
    }
}

internal sealed partial class KeyView
{
    int editorBack=2;
    static string EggName(PanelView.Egg effect){return StampNames[PanelView.StampId(effect)];}
    void InitEggEditor()
    {
        var mod=Field<ComboBox>("eggModifier");
        var key=Field<ComboBox>("eggKey");
        var motion=Field<ComboBox>("eggMotion");
        var note=Field<TextBlock>("bindingNote");
        var stage=Field<Viewbox>("eggExample");
        var example=new PanelView{Skin=PanelView.BorderCollie,Board=true,DeckScale=1,Eco=false};
        example.SetLayout(3,panel.Buddy.Finish);
        example.Width=example.BoardWidth;example.Height=example.BoardHeight;
        example.Trail.Preview=true;
        stage.Child=example;
        var timer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(33)};
        int start=0;
        Action replay=delegate{
            if(motion.SelectedIndex<0)return;
            example.Hat=prefs.Hat;example.Sweater=prefs.Sweater;
            start=Environment.TickCount;
            example.PreviewEgg((PanelView.Egg)(motion.SelectedIndex+1),start);
        };
        timer.Tick+=delegate{
            int now=Environment.TickCount;
            if(unchecked(now-start)>1450)replay();
            else example.Animate(now,false);
        };
        stage.IsVisibleChanged+=delegate{
            if(stage.IsVisible){replay();timer.Start();}else timer.Stop();
        };
        options.Closed+=delegate{timer.Stop();};
        Field<Button>("bindFromInput").Click+=delegate{editorBack=2;SelectPage(8);};
        Field<Button>("bindFromAlbum").Click+=delegate{
            editorBack=7;
            if(selectedStamp>=4 && selectedStamp<=10 || selectedStamp>=15)
                motion.SelectedIndex=selectedStamp-(selectedStamp<=10?4:8);
            SelectPage(8);
        };
        Field<Button>("bindingBack").Click+=delegate{SelectPage(editorBack);};
        mod.ItemsSource=Preferences.Modifiers;
        mod.SelectionChanged+=delegate{
            string previous=key.SelectedItem as string;
            var keys=Preferences.MainKeys;
            bool single=mod.SelectedIndex==Preferences.Modifiers.Length-1;
            key.ItemsSource=single?keys.GetRange(keys.Count-12,12):keys;
            key.SelectedItem=previous!=null && key.Items.Contains(previous)?previous:single?"F6":"K";
        };
        mod.SelectedIndex=0;
        foreach(PanelView.Egg effect in Enum.GetValues(typeof(PanelView.Egg)))
            if(effect!=PanelView.Egg.None)motion.Items.Add(EggName(effect));
        motion.SelectionChanged+=delegate{replay();};
        motion.SelectedIndex=(int)PanelView.Egg.Helmet-1;
        Field<Button>("saveBinding").Click+=delegate{
            if(mod.SelectedIndex<0 || key.SelectedIndex<0 || motion.SelectedIndex<0)return;
            string chord=(mod.SelectedIndex==Preferences.Modifiers.Length-1?"":mod.SelectedItem+"+")+key.SelectedItem;
            if(!Preferences.ValidChord(chord))return;
            var effect=(PanelView.Egg)(motion.SelectedIndex+1);
            prefs.Bindings[chord]=effect;
            Remember();RefreshBindings();
            note.Text=saveFailed?"未能保存，请检查文件夹权限。":"已绑定  "+chord+"  →  "+EggName(effect);
        };
        RefreshBindings();
    }
    void RefreshBindings()
    {
        var rows=Field<StackPanel>("bindingList");
        rows.Children.Clear();
        Field<TextBlock>("bindEmpty").Visibility=prefs.Bindings.Count==0?Visibility.Visible:Visibility.Collapsed;
        foreach(var item in prefs.Bindings){
            string chord=item.Key;
            var row=new DockPanel{Margin=new Thickness(0,5,0,0)};
            var remove=new Button{Content="移除",Padding=new Thickness(10,4,10,4),FontSize=12};
            remove.Click+=delegate{
                prefs.Bindings.Remove(chord);Remember();RefreshBindings();
                Field<TextBlock>("bindingNote").Text=saveFailed?"设置未能保存。":chord+" 已恢复默认";
            };
            DockPanel.SetDock(remove,Dock.Right);row.Children.Add(remove);
            row.Children.Add(new TextBlock{Text=chord,Width=145,FontSize=13,FontWeight=FontWeights.Bold});
            row.Children.Add(new TextBlock{Text=EggName(item.Value),Foreground=PanelView.Ink("24655B"),FontSize=13});
            rows.Children.Add(row);
        }
    }
}
