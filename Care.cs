using System;
using System.IO;
using System.Windows.Media;

internal enum Interaction { Pat=1, Five=2, Duck=4 }

// Time comes from the existing daily companion timer. No per-input history.
internal sealed class Care
{
    internal static readonly string FileName=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"MeowKeys.care");
    internal string Name="团子";
    internal int Fish=8, Meals, Full=60, Finish, Owned=1;
    internal int Album;
    internal bool WriteError;
    int day,paid;
    int bonus,todayMask;
    internal int Bond {get{return Math.Min(100,Meals*5+bonus);}}
    internal bool Done(Interaction kind){return (todayMask & (int)kind)!=0;}
    internal bool Reward(Interaction kind)
    {
        if(Done(kind))return false;
        todayMask|=(int)kind;
        bonus=Math.Min(100,bonus+2);
        return true;
    }
    internal string Mood {get{return Full<30?"想吃鱼":Full>=80?"超开心":Bond>=35?"黏人":"悠闲";}}
    internal string Stage {get{return Bond>=80?"形影不离":Bond>=35?"好朋友":Bond>0?"渐渐熟悉":"初次见面";}}
    internal bool Has(int n){return (Owned&(1<<n))!=0;}
    internal static readonly int[] Price={0,3,5,7,10};
    internal bool Choose(int n)
    {
        if(n<0 || n>=Price.Length)return false;
        if(!Has(n)){
            if(Fish<Price[n])return false;
            Fish-=Price[n];Owned|=1<<n;
        }
        if(n<4) Finish=n;
        return true;
    }
    internal bool Feed()
    {
        if(Fish==0 || Full>=100)return false;
        Fish--;Meals++;Full=Math.Min(100,Full+25);return true;
    }
    internal bool Sync(int date,int ms)
    {
        bool changed=day!=date;
        if(changed){day=date;paid=todayMask=0;}
        int cycles=Math.Min(144,ms/600000);
        if(cycles<=paid)return changed;
        Fish+=cycles-paid;
        Full=Math.Max(10,Full-4*(cycles-paid));
        paid=cycles;return true;
    }
    internal void Load(string file)
    {
        if(!File.Exists(file))return;
        try{
            var s=File.ReadAllLines(file);
            // 兼容八行和十行存档，图鉴仅追加一个解锁位图。
            if((s.Length!=8 && s.Length!=10 && s.Length!=11) || s[0].Length<1 || s[0].Length>8)return;
            int[] v=new int[s.Length-1];
            for(int i=0;i<v.Length;i++)
                if(!int.TryParse(s[i+1],out v[i]) || v[i]<0 || v[i]>99999999)return;
            if(v[1]>144 || v[4]>100 || v[5]>3 || v[6]>31 || (v[6]&1)==0 || (v[6]&(1<<v[5]))==0)return;
            if(s.Length>=10 && (v[7]>100 || v[8]>7))return;
            Name=s[0];day=v[0];paid=v[1];Fish=v[2];Meals=v[3];Full=v[4];Finish=v[5];Owned=v[6];
            bonus=s.Length>=10?v[7]:0;todayMask=s.Length>=10?v[8]:0;
            Album=s.Length==11?v[9]:0;
        }catch(IOException){WriteError=true;}catch(UnauthorizedAccessException){WriteError=true;}
    }
    internal void Save(string file)
    {
        try {
            string tmp=file+".tmp";
            File.WriteAllLines(tmp,new[]{Name,day.ToString(),paid.ToString(),Fish.ToString(),Meals.ToString(),Full.ToString(),Finish.ToString(),Owned.ToString(),
                bonus.ToString(),todayMask.ToString(),Album.ToString()});
            if(File.Exists(file))File.Replace(tmp,file,null);else File.Move(tmp,file);
            WriteError=false;
        }catch(IOException){WriteError=true;}catch(UnauthorizedAccessException){WriteError=true;}
    }
}
internal sealed partial class PanelView
{
    void DrawSnack(DrawingContext d,double x,double y,double bite)
    {
        double f=Unit(unchecked(Now-feeding)/1450.0);
        if(f<.75){
            At(d,x+28*(1-Unit(f*4)),y+12*(1-Unit(f*4)),Math.Min(1,(.75-f)*3));
            d.PushTransform(new RotateTransform(bite*11));
            Path(d,"M-6 0 L-17 -8 L-17 8 Z",orange,cocoa,1.8);
            Oval(d,gold,3,0,12,7,cocoa,1.9);
            Oval(d,cocoa,9,-1,1.7,1.7);
            Path(d,"M0 -3 L-2 0 L0 3",null,edge,1.2);d.Pop();d.Pop();
        }
        d.PushOpacity(Unit((1-f)*4));
        Heart(d,x+52,y-14-f*43,.68+f*.5);
        d.Pop();
    }
}
