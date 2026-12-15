using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

// UI Automation is isolated on one MTA thread. Subscribe only on the focused
// non-password editor. No document, Value or clipboard requests.
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
internal sealed class ImeBubbles : IFocusSink
{
    const int Composition=2, Finalized=3, Element=1;
    const int ControlType=30003, HasFocus=30008, IsPassword=30019, HasTextEdit=30149;
    readonly Dispatcher dispatcher;
    readonly Action<bool,string> display;
    readonly Action<string> status;
    readonly AutoResetEvent changed=new AutoResetEvent(true);
    volatile bool stopped;
    int revision;

    internal ImeBubbles(Dispatcher dispatcher,Action<bool,string> display,Action<string> status=null)
    {
        this.dispatcher=dispatcher;
        this.display=display;
        this.status=status;
        var worker=new Thread(Watch){IsBackground=true,Name="MeowKeys IME"};
        worker.SetApartmentState(ApartmentState.MTA);
        worker.Start();
    }

    public void FocusChanged(IntPtr sender)
    {
        lock(changed){
            if(stopped)return;
            Interlocked.Increment(ref revision);
            changed.Set();
        }
    }
    internal void Stop()
    {
        lock(changed){
            if(stopped)return;
            stopped=true;
            changed.Set();
        }
    }
    void Publish(int version,bool composing,string value)
    {
        if(stopped || version!=Volatile.Read(ref revision))return;
        dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(delegate {
            if(!stopped && version==Volatile.Read(ref revision))display(composing,value);
        }));
    }
    void Report(string message)
    {
        if(status!=null && !stopped)dispatcher.BeginInvoke(new Action(delegate{
            if(!stopped)status(message);
        }));
    }
    static bool Eligible(IEditor editor)
    {
        if(editor==null || !false.Equals(editor.Property(IsPassword,true)))return false;
        object kind=editor.Property(ControlType,true);
        return Equals(kind,50004) || Equals(kind,50030) || true.Equals(editor.Property(HasTextEdit,true)) ||
            (Equals(kind,50020) && Equals(editor.Property(30024,true),"Chrome"));
    }
    void Watch()
    {
        IAutomation3 ui=null;
        TextSink sink=null;
        IEditor editor=null;
        try {
            var cls=Type.GetTypeFromCLSID(new Guid("E22AD333-B25F-460C-83D0-0581107395C9"));
            ui=(IAutomation3)Activator.CreateInstance(cls);
            ui.AddFocus(IntPtr.Zero,this);
            int version=-1, wait=Timeout.Infinite;
            while(!stopped){
                changed.WaitOne(wait);
                if(stopped)break;
                wait=Timeout.Infinite;
                if(version==Volatile.Read(ref revision)){
                    if(sink!=null && sink.CheckCommit(editor))wait=sink.NextCheck;
                    continue;
                }
                version=Volatile.Read(ref revision);
                Publish(version,false,null);
                if(sink!=null){
                    try { ui.RemoveText(editor,sink); } catch(COMException) {}
                    sink=null;
                }
                try {
                    editor=ui.Focused();
                    if(!Eligible(editor) || stopped || version!=Volatile.Read(ref revision))continue;
                    sink=new TextSink(this,version);
                    sink.Prepare(editor);
                    ui.AddText(editor,Element,Finalized,IntPtr.Zero,sink);
                    ui.AddText(editor,Element,Composition,IntPtr.Zero,sink);
                }
                catch(COMException) { Report("输入框已切换或无法订阅选词通知"); }
            }
        }
        catch(COMException) { /* UI Automation 3 is optional. */ }
        catch(InvalidCastException) { /* Older Windows. */ }
        finally {
            lock(changed){ stopped=true;changed.Dispose(); }
            if(ui!=null){
                try { if(sink!=null)ui.RemoveText(editor,sink); } catch(COMException) {}
                try { ui.RemoveFocus(this); } catch(COMException) {}
            }
        }
    }

    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    sealed class TextSink : ITextSink
    {
        readonly ImeBubbles owner;
        readonly int version;
        ITextEdit edit;
        ITextSelection selections;
        bool chromium;
        IImeRange anchor;
        int update, checkedUpdate, lastInput, candidateUpdate;
        string preedit, candidate;
        volatile bool tracking;
        // Give the user time to choose a candidate without polling rapidly
        // while they are reading the list. Key display recovers separately.
        internal int NextCheck
        {
            get { return candidate!=null || unchecked(Environment.TickCount-lastInput)<1200?55:200; }
        }
        internal TextSink(ImeBubbles owner,int version){this.owner=owner;this.version=version;}
        internal void Prepare(IEditor editor)
        {
            chromium=Equals(editor.Property(30024,true),"Chrome");
            if(!chromium)return;
            try {
                edit=editor.Pattern(10032) as ITextEdit;
                // Chromium can reject GetSelection on the TextEdit interface.
                selections=editor.Pattern(10014) as ITextSelection;
            }
            catch(COMException) { /* Keep standard notifications available. */ }
        }

        public void TextChanged(IEditor sender,int kind,string[] strings)
        {
            if(owner.stopped || version!=Volatile.Read(ref owner.revision))return;
            try {
                if(sender==null || !true.Equals(sender.Property(HasFocus,true)) ||
                    !false.Equals(sender.Property(IsPassword,true)))return;
                if(kind==Composition){
                    if(chromium && edit==null){
                        owner.Report("输入框未提供选词范围，保留按键显示");
                        return;
                    }
                    owner.Report("正在选词，等待输入法确认");
                    owner.Publish(version,true,null);
                    if(edit==null)return;
                    lock(owner.changed){
                        if(owner.stopped || version!=owner.revision)return;
                        preedit=strings!=null && strings.Length>0?strings[0]:null;
                        lastInput=Environment.TickCount;
                        tracking=true;
                        Interlocked.Increment(ref update);
                        owner.changed.Set();
                    }
                }
                else if(kind==Finalized){
                    lock(owner.changed){
                        preedit=null;
                        tracking=false;
                        Interlocked.Increment(ref update);
                        if(!owner.stopped)owner.changed.Set();
                    }
                    var result=Chinese(strings!=null && strings.Length>0?strings[0]:null);
                    owner.Report(result==null?"选词已取消或未收到汉字":"已收到输入法确认的汉字");
                    owner.Publish(version,false,result);
                }
            }
            catch(COMException) { /* Ignore stale notifications. */ }
        }

        // Chromium can replace the phonetic spelling with the committed word
        // in the same range, without ever sending CompositionFinalized.
        internal bool CheckCommit(IEditor editor)
        {
            int ticket=Volatile.Read(ref update);
            if(!tracking){anchor=null;candidate=null;return false;}
            int age=unchecked(Environment.TickCount-lastInput);
            try {
                if(age>15000){
                    End(ticket,null,"等待选词超时");
                    return false;
                }
                if(!true.Equals(editor.Property(HasFocus,true)) ||
                    !false.Equals(editor.Property(IsPassword,true))){
                    End(ticket,null,"焦点已切换或输入框受保护");
                    return false;
                }
                var range=edit.ActiveComposition();
                if(range!=null){
                    string value=range.Text(61);
                    if(value!=null && value.Length<=60 && value!=preedit && Chinese(value)!=null){
                        // Wait for two matching samples in this composition. A
                        // new syllable, focus change or native commit invalidates it.
                        if(candidateUpdate==ticket && candidate==value && age>=65){
                            End(ticket,value);
                            return false;
                        }
                        candidate=value;
                        candidateUpdate=ticket;
                        return true;
                    }
                    candidate=null;
                    if(anchor==null || ticket!=checkedUpdate){
                        // Keep the original range intact. Only its start is
                        // needed when a provider clears the range on commit.
                        anchor=range;
                        checkedUpdate=ticket;
                    }
                    return true;
                }
                // Composition notifications may precede the accessibility tree update.
                if(age<110)return true;
                string result=null;
                if(anchor!=null){
                    var selection=selections!=null?selections.Selection():edit.Selection();
                    if(selection!=null && selection.Count()==1){
                        var caret=selection.At(0);
                        if(caret!=null && caret.CompareEndpoints(0,caret,1)==0 &&
                            anchor.CompareEndpoints(0,caret,0)<0 && tracking &&
                            version==Volatile.Read(ref owner.revision) && !owner.stopped){
                            anchor.SetEndpoint(1,caret,0);
                            string value=anchor.Text(61);
                            if(value!=null && value.Length<=60)result=Chinese(value);
                        }
                    }
                }
                if(result==null && age<350)return true;
                End(ticket,result,anchor==null?"输入框未返回组词范围":"组词结束，未检测到汉字");
            }
            catch(COMException e){
                if(age<350)return true;
                End(ticket,null,"输入框接口不可用（"+e.ErrorCode.ToString("X8")+"）");
            }
            catch(InvalidCastException){End(ticket,null,"输入框不支持选词范围");}
            return false;
        }
        void End(int ticket,string value,string reason=null)
        {
            anchor=null;
            candidate=null;
            lock(owner.changed){
                if(ticket!=update || !tracking)return;
                tracking=false;
                preedit=null;
                owner.Report(value==null?reason:"已通过兼容模式显示汉字");
                owner.Publish(version,false,value);
            }
        }
    }

    internal static string Chinese(string text)
    {
        if(String.IsNullOrWhiteSpace(text))return null;
        bool han=false;
        for(int i=0;i<text.Length;i++){
            if(char.IsControl(text[i]) || char.IsLowSurrogate(text[i]))return null;
            if(char.IsHighSurrogate(text[i]) && !char.IsSurrogatePair(text,i))return null;
            int c=char.ConvertToUtf32(text,i);
            if(c>=0x3400 && c<=0x4dbf || c>=0x4e00 && c<=0x9fff ||
               c>=0xf900 && c<=0xfaff || c>=0x20000 && c<=0x323af)han=true;
            if(c>0xffff)i++;
        }
        return han?text:null;
    }
}

// Minimal UIAutomationCore.dll interfaces for .NET Framework 4.8.
// Keep unused vtable slots in SDK order (IUIAutomation, IUIAutomation2, IUIAutomation3).
[ComImport, Guid("73D768DA-9B51-4B89-936E-C209290973E7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAutomation3
{
    void Slot3(); void Slot4(); void Slot5(); void Slot6(); void Slot7();
    IEditor Focused();
    void Slot9(); void Slot10(); void Slot11(); void Slot12(); void Slot13(); void Slot14();
    void Slot15(); void Slot16(); void Slot17(); void Slot18(); void Slot19(); void Slot20();
    void Slot21(); void Slot22(); void Slot23(); void Slot24(); void Slot25(); void Slot26();
    void Slot27(); void Slot28(); void Slot29(); void Slot30(); void Slot31(); void Slot32();
    void Slot33(); void Slot34(); void Slot35(); void Slot36(); void Slot37(); void Slot38();
    void AddFocus(IntPtr cache,IFocusSink sink);
    void RemoveFocus(IFocusSink sink);
    void Slot41(); void Slot42(); void Slot43(); void Slot44(); void Slot45(); void Slot46();
    void Slot47(); void Slot48(); void Slot49(); void Slot50(); void Slot51(); void Slot52();
    void Slot53(); void Slot54(); void Slot55(); void Slot56(); void Slot57(); void Slot58();
    void Slot59(); void Slot60(); void Slot61(); void Slot62(); void Slot63();
    void AddText(IEditor editor,int scope,int changeType,IntPtr cache,ITextSink sink);
    void RemoveText(IEditor editor,ITextSink sink);
}
[ComImport, Guid("D22108AA-8AC5-49A5-837B-37BBB3D7591E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IEditor
{
    void Slot3(); void Slot4(); void Slot5(); void Slot6(); void Slot7(); void Slot8();
    void Slot9(); void Slot10();
    [return:MarshalAs(UnmanagedType.Struct)]
    object Property(int id,[MarshalAs(UnmanagedType.Bool)]bool ignoreDefault);
    void Slot12(); void Slot13(); void Slot14(); void Slot15();
    [return:MarshalAs(UnmanagedType.IUnknown)] object Pattern(int id);
}
[ComImport, Guid("17E21576-996C-4870-99D9-BFF323380C06"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ITextEdit
{
    void Slot3(); void Slot4();
    IImeSelection Selection();
    void Slot6(); void Slot7(); void Slot8();
    IImeRange ActiveComposition();
}
[ComImport, Guid("32EBA289-3583-42C9-9C59-3B6D9A1E9B6A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface ITextSelection
{
    void Slot3(); void Slot4();
    IImeSelection Selection();
}
[ComImport, Guid("CE4AE76A-E717-4C98-81EA-47371D028EB6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IImeSelection
{
    int Count();
    IImeRange At(int index);
}
[ComImport, Guid("A543CC6A-F4AE-494B-8239-C814481187A8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IImeRange
{
    void Slot3(); void Slot4();
    int CompareEndpoints(int endpoint,IImeRange other,int otherEndpoint);
    void Slot6(); void Slot7(); void Slot8(); void Slot9(); void Slot10(); void Slot11();
    [return:MarshalAs(UnmanagedType.BStr)] string Text(int maxLength);
    void Slot13(); void Slot14();
    void SetEndpoint(int endpoint,IImeRange other,int otherEndpoint);
}
[ComVisible(true), Guid("C270F6B5-5C69-4290-9745-7A7F97169468"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IFocusSink
{
    void FocusChanged(IntPtr sender);
}
[ComVisible(true), Guid("92FAA680-E704-4156-931A-E32D5BB38F3F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITextSink
{
    void TextChanged(IEditor sender,int kind,[MarshalAs(UnmanagedType.SafeArray,SafeArraySubType=VarEnum.VT_BSTR)]string[] strings);
}
