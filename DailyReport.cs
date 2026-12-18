using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

// 每行只有日期、按键数、点击数、陪伴与专注毫秒数。缺少记录的日期与记录为零分开显示。
internal sealed class DailyHistory
{
    readonly string file;
    readonly SortedDictionary<int,int[]> days=new SortedDictionary<int,int[]>();
    internal bool WriteError;
    internal static int DateKey(DateTime d){return d.Year*10000+d.Month*100+d.Day;}
    internal int[] Get(DateTime date)
    {
        int[] result;
        return days.TryGetValue(DateKey(date),out result)?result:null;
    }
    internal DailyHistory(string path)
    {
        file=path;
        try{
            if(!File.Exists(file))return;
            foreach(string line in File.ReadLines(file)){
                var parts=line.Split(',');
                DateTime day;
                if(parts.Length!=5 || !DateTime.TryParseExact(parts[0],"yyyyMMdd",CultureInfo.InvariantCulture,
                    DateTimeStyles.None,out day) || day<DateTime.Today.AddDays(-6) || day>DateTime.Today)continue;
                var row=new int[4];
                int i=0;
                for(;i<4;i++)
                    if(!int.TryParse(parts[i+1],out row[i]) || row[i]<0 || (i>=2 && row[i]>90000000))break;
                if(i==4)days[DateKey(day)]=row;
            }
        }catch(IOException){WriteError=true;}catch(UnauthorizedAccessException){WriteError=true;}
    }
    internal void Record(DateTime today,int day,Activity a,int focus)
    {
        int first=DateKey(today.AddDays(-6)),last=DateKey(today);
        if(day<first || day>last)return;
        int[] old;
        if(!WriteError && days.TryGetValue(day,out old) && old[0]==a.Keyboard && old[1]==a.Clicks &&
           old[2]==a.MinutesMs && old[3]==focus)return;
        foreach(int key in new List<int>(days.Keys))if(key<first || key>last)days.Remove(key);
        days[day]=new[]{a.Keyboard,a.Clicks,a.MinutesMs,focus};
        var lines=new List<string>();
        foreach(var pair in days)lines.Add(pair.Key+","+string.Join(",",pair.Value));
        try{
            string tmp=file+".tmp";
            File.WriteAllLines(tmp,lines);
            if(File.Exists(file))File.Replace(tmp,file,null);
            else File.Move(tmp,file);
            WriteError=false;
        }catch(IOException){WriteError=true;}catch(UnauthorizedAccessException){WriteError=true;}
    }
}

internal sealed partial class KeyView
{
    readonly DailyHistory history=new DailyHistory(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MeowKeys.history"));
    int reportTick;
    BitmapSource reportImage;
    void SaveReport()
    {
        var a=panel.Stats;
        if(a.Day==workday.Day)history.Record(DateTime.Today,a.Day,a,workday.TodayMs);
        reportTick=Environment.TickCount;
    }
    void InitReport()
    {
        Field<Button>("openReport").Click+=delegate{SelectPage(9);};
        Field<Button>("reportBack").Click+=delegate{SelectPage(6);};
        var metric=Field<ComboBox>("reportMetric");
        metric.ItemsSource=PanelView.ReportTitles;
        metric.SelectedIndex=0;
        metric.SelectionChanged+=delegate{if(tabIndex==9)RefreshReport();};
        Field<Button>("saveReport").Click+=delegate{
            var dialog=new SaveFileDialog{Filter="PNG 图片|*.png",DefaultExt=".png",
                FileName="陪伴日报-"+DateTime.Today.ToString("yyyy-MM-dd")+".png"};
            if(dialog.ShowDialog(options)!=true)return;
            var message=Field<TextBlock>("reportHint");
            try{
                var encoder=new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(reportImage));
                using(var stream=File.Create(dialog.FileName))encoder.Save(stream);
                message.Text="已保存日报图片";
            }catch(IOException){message.Text="保存失败，请换个位置重试";}
            catch(UnauthorizedAccessException){message.Text="没有写入权限，请换个位置重试";}
        };
    }
    void RefreshReport()
    {
        panel.Stats.ResetDay(Activity.Today);
        SaveReport();
        int metric=Math.Max(0,Field<ComboBox>("reportMetric").SelectedIndex);
        reportImage=panel.Report(history,DateTime.Today,metric);
        Field<Image>("reportCard").Source=reportImage;
        Field<TextBlock>("reportHint").Text=history.WriteError?"历史未能保存，请检查目录权限":"只在本机保留最近七天的汇总，横线表示当天没有记录。";
    }
}

internal sealed partial class PanelView
{
    internal static readonly string[] ReportTitles={"键盘按键","鼠标点击","陪伴时长","专注时长"};
    static string ReportValue(int n,int index)
    {
        if(index<2)return n.ToString("N0")+" 次";
        int minutes=n/60000;
        return minutes>=60?minutes/60+" 时 "+minutes%60+" 分":n>0 && minutes==0?"不足 1 分":minutes+" 分";
    }
    internal BitmapSource Report(DailyHistory history,DateTime today,int metric)
    {
        var visual=new DrawingVisual();
        var mint=Ink("22685D");
        var muted=Ink("86635B");
        int[] values=history.Get(today) ?? new int[4];
        using(var d=visual.RenderOpen()){
            Box(d,Ink("FFF8EE"),0,0,440,436,18);
            Box(d,Ink("FFE3CA"),12,12,416,103,14);
            Label(d,this,"陪伴日报",100,46,26,cocoa,155);
            Label(d,this,today.ToString("yyyy  /  MM  /  dd"),100,81,15,muted,150,false);
            Star(d,244,45,1.05,gold);
            Star(d,394,78,.76,pink);
            At(d,284,27,.86);
            Cat(d,false,true,skin:Skin,accessory:Hat);
            d.Pop();
            for(int i=0;i<4;i++){
                double x=12+(i%2)*212,y=124+(i/2)*70;
                bool selected=i==metric;
                Box(d,Ink(selected?"D8F4E9":"FFFFFF"),x,y,204,63,10);
                Label(d,this,ReportTitles[i],x+102,y+16,13,selected?mint:muted,170,false);
                Label(d,this,ReportValue(values[i],i),x+102,y+42,20,selected?mint:cocoa,183);
            }
            Box(d,Brushes.White,12,264,416,139,12);
            Label(d,this,"近七天 · "+ReportTitles[metric],102,283,14,cocoa,165);
            Label(d,this,metric<2?"单位  次":"单位  分钟",377,283,12,muted,80,false);
            int peak=1;
            for(int i=0;i<7;i++){
                var row=history.Get(today.AddDays(i-6));
                if(row!=null)peak=Math.Max(peak,row[metric]);
            }
            Box(d,Ink("EDE7DA"),28,369,384,1,0);
            for(int i=0;i<7;i++){
                DateTime date=today.AddDays(i-6);
                var row=history.Get(date);
                int n=row==null?0:row[metric];
                double x=55+55*i,h=53.0*n/peak;
                string value=row==null?"—":metric<2?n.ToString():n>0 && n<60000?"<1":(n/60000).ToString();
                if(n>0)Box(d,i==6?rose:Ink("85D5C3"),x-12,369-Math.Max(h,3),24,Math.Max(h,3),4);
                Label(d,this,value,x,357-h,12,i==6?cocoa:mint,50);
                Label(d,this,i==6?"今天":date.ToString("M/d"),x,386,12,i==6?rose:muted,50,i==6);
            }
            Paw(d,158,419,.69,rose);
            Label(d,this,"喵爪键显  ·  MeowKeys",236,419,12,muted,137,false);
        }
        var result=new RenderTargetBitmap(1100,1090,240,240,PixelFormats.Pbgra32);
        result.Render(visual);
        result.Freeze();
        return result;
    }
}
