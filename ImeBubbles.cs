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
    readonly bool allowWeChat;
    volatile WeChatCommit chat;
    internal bool WeChatReady { get { return chat!=null && !stopped; } }
    internal void TypingSignal(bool letter,bool confirm)
    {
        lock(changed){
            var target=chat;
            if(stopped || target==null || target.Version!=revision)return;
            target.Signal(letter,confirm,Environment.TickCount);
            changed.Set();
        }
    }
    readonly AutoResetEvent changed=new AutoResetEvent(true);
    volatile bool stopped;
    int revision;

    internal ImeBubbles(Dispatcher dispatcher,Action<bool,string> display,Action<string> status=null,bool allowWeChat=false)
    {
        this.dispatcher=dispatcher;
        this.display=display;
        this.status=status;
        this.allowWeChat=allowWeChat;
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
    static bool IsWeixin(IEditor editor)
    {
        object pid=editor.Property(30002,true);
        if(!(pid is int))return false;
        try {
            using(var process=System.Diagnostics.Process.GetProcessById((int)pid))
                return string.Equals(process.ProcessName,"Weixin",StringComparison.OrdinalIgnoreCase);
        }
        catch(ArgumentException){return false;}
        catch(InvalidOperationException){return false;}
        catch(System.ComponentModel.Win32Exception){return false;}
    }
    static bool WeChatInput(IEditor editor)
    {
        return Equals(editor.Property(ControlType,true),50004) &&
            (Equals(editor.Property(30012,true),"mmui::ChatInputField") ||
             Equals(editor.Property(30011,true),"chat_input_field"));
    }
    void AttachChat(IAutomation3 ui,IEditor editor,int version)
    {
        try {
            var selection=editor.Pattern(10014) as ITextSelection;
            if(selection==null){
                Report("微信未提供光标范围，保留按键显示");
                return;
            }
            var target=new WeChatCommit(this,version,selection);
            ui.AddEvent(WeChatCommit.Changed,editor,Element,IntPtr.Zero,target);
            chat=target;
            Report("微信聊天框已就绪，请用空格或数字选词");
        }
        catch(COMException){Report("微信未提供可用的光标或文字变更通知");}
    }
    void DetachChat(IAutomation3 ui,IEditor editor)
    {
        var prior=chat;
        chat=null;
        if(prior!=null){
            try {ui.RemoveEvent(WeChatCommit.Changed,editor,prior);} catch(COMException){}
        }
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
                    if(chat!=null){
                        wait=chat.Step(editor,Environment.TickCount);
                        continue;
                    }
                    if(sink!=null && sink.CheckCommit(editor))wait=sink.NextCheck;
                    continue;
                }
                version=Volatile.Read(ref revision);
                Publish(version,false,null);
                DetachChat(ui,editor);
                if(sink!=null){
                    try { ui.RemoveText(editor,sink); } catch(COMException) {}
                    sink=null;
                }
                try {
                    editor=ui.Focused();
                    if(editor==null || stopped || version!=Volatile.Read(ref revision))continue;
                    bool weixin=allowWeChat && IsWeixin(editor);
                    if(!Eligible(editor)){
                        if(weixin)Report("微信未提供可用的编辑框，保留按键显示");
                        continue;
                    }
                    sink=new TextSink(this,version);
                    sink.Prepare(editor);
                    // 微信的文字变更和输入法通知相互独立，任一接口失败都保留另一条路径。
                    if(weixin && !sink.HasCompositionRange){
                        if(WeChatInput(editor))AttachChat(ui,editor,version);
                        else Report("未识别到微信聊天框，等待输入法通知");
                    }
                    ui.AddText(editor,Element,Finalized,IntPtr.Zero,sink);
                    if(chat==null)ui.AddText(editor,Element,Composition,IntPtr.Zero,sink);
                }
                catch(COMException) { if(chat==null)Report("输入框已切换或无法订阅选词通知"); }
            }
        }
        catch(COMException) { /* UI Automation 3 is optional. */ }
        catch(InvalidCastException) { /* Older Windows. */ }
        finally {
            lock(changed){ stopped=true;changed.Dispose(); }
            if(ui!=null){
                DetachChat(ui,editor);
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
        internal bool HasCompositionRange {get{return edit!=null;}}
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
            // Use provider capabilities, including non-Chromium editors.
            if(!Equals(editor.Property(30024,true),"Chrome") &&
               !true.Equals(editor.Property(HasTextEdit,true)))return;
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
                    if(edit==null){
                        owner.Report("输入框未提供选词范围，保留按键显示");
                        return;
                    }
                    owner.Report("正在选词，等待输入法确认");
                    owner.Publish(version,true,null);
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
                        if(owner.chat!=null && owner.chat.Version==version)owner.chat.Cancel();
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

    // A Qt text provider may report edits but no IME finalization. Only the
    // opted-in Weixin chat editor gets this subscription. No key values are
    // retained. The worker holds a collapsed caret, never a draft snapshot.
    [ComVisible(true), ClassInterface(ClassInterfaceType.None)]
    internal sealed class WeChatCommit : IEditorEventSink
    {
        internal const int Changed=20015;
        internal readonly int Version;
        readonly ImeBubbles owner;
        readonly ITextSelection selection;
        IImeRange start;
        int generation, lastLetter, confirmAt, changedAt;
        bool typing, confirmed, edited;
        internal WeChatCommit(ImeBubbles owner,int version,ITextSelection selection)
        {
            this.owner=owner; Version=version; this.selection=selection;
        }
        // Called under owner.changed. Never call a provider while holding it.
        internal void Cancel()
        {
            generation++;
            start=null;
            typing=confirmed=edited=false;
        }
        internal void Signal(bool letter,bool confirm,int now)
        {
            if(letter){
                if(confirmed || unchecked(now-lastLetter)>5000)Cancel();
                lastLetter=now;
                typing=true;
            }
            else if(confirm && typing && start!=null && unchecked(now-lastLetter)<=5000){
                confirmed=true;
                confirmAt=now;
            }
            else Cancel();
        }
        public void HandleEvent(IEditor sender,int eventId)
        {
            if(eventId!=Changed)return;
            lock(owner.changed){
                if(owner.stopped || owner.revision!=Version || !typing)return;
                changedAt=Environment.TickCount;
                edited=true;
                if(confirmed)owner.changed.Set();
            }
        }
        IImeRange Caret()
        {
            var list=selection.Selection();
            if(list==null || list.Count()!=1)return null;
            var caret=list.At(0);
            return caret!=null && caret.CompareEndpoints(0,caret,1)==0?caret:null;
        }
        internal int Step(IEditor editor,int now)
        {
            int ticket;
            IImeRange origin;
            lock(owner.changed){
                if(!typing || owner.stopped || owner.revision!=Version)return Timeout.Infinite;
                ticket=generation;
                origin=start;
                if(!confirmed && origin!=null){
                    int remaining=5000-unchecked(now-lastLetter);
                    if(remaining>0)return remaining;
                    Cancel();
                    return Timeout.Infinite;
                }
                if(confirmed){
                    int age=unchecked(now-confirmAt);
                    if(age>450)return Finish(ticket,null,edited?"微信未返回新增文字范围":"微信未报告本次文字变更，保留按键显示");
                    if(age<45 || !edited || unchecked(changedAt-confirmAt)<-100)return 50;
                }
            }
            try {
                if(!true.Equals(editor.Property(HasFocus,true)) || !false.Equals(editor.Property(IsPassword,true)))
                    return Finish(ticket,null,null);
                var caret=Caret();
                if(caret==null)return Finish(ticket,null,"微信没有可用的单一光标");
                if(origin==null){
                    lock(owner.changed){
                        if(ticket!=generation || owner.stopped || owner.revision!=Version)return Timeout.Infinite;
                        start=caret;
                    }
                    return 5000;
                }
                if(origin.CompareEndpoints(0,caret,0)>=0)return 50;
                origin.SetEndpoint(1,caret,0);
                if(!true.Equals(editor.Property(HasFocus,true)) || !false.Equals(editor.Property(IsPassword,true)))
                    return Finish(ticket,null,null);
                lock(owner.changed){
                    if(ticket!=generation || owner.stopped || owner.revision!=Version)return Timeout.Infinite;
                }
                string text=origin.Text(13);
                if(String.IsNullOrEmpty(text))return 50;
                // Reject long edits and mixed content, including links and digits.
                if(text.Length>12 || !AllHan(text))
                    return Finish(ticket,null,"微信本次未检测到短中文词组");
                return Finish(ticket,text,"微信选词已显示");
            }
            catch(COMException){return Finish(ticket,null,"微信光标范围已失效");}
        }
        static bool AllHan(string text)
        {
            foreach(char c in text)
                if(!(c>=0x3400 && c<=0x4dbf || c>=0x4e00 && c<=0x9fff))return false;
            return true;
        }
        int Finish(int ticket,string text,string message)
        {
            lock(owner.changed){
                if(ticket!=generation || owner.stopped || owner.revision!=Version)return Timeout.Infinite;
                Cancel();
                if(message!=null)owner.Report(message);
                if(text!=null)owner.Publish(Version,false,text);
                return Timeout.Infinite;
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
    void Slot27(); void Slot28(); void Slot29(); void Slot30(); void Slot31();
    void AddEvent(int eventId,IEditor editor,int scope,IntPtr cache,IEditorEventSink sink);
    void RemoveEvent(int eventId,IEditor editor,IEditorEventSink sink);
    void Slot34(); void Slot35(); void Slot36(); void Slot37(); void Slot38();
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
[ComVisible(true), Guid("146C3C17-F12E-4E22-8C27-F894B9B79C69"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IEditorEventSink
{
    void HandleEvent(IEditor sender,int eventId);
}
[ComVisible(true), Guid("92FAA680-E704-4156-931A-E32D5BB38F3F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ITextSink
{
    void TextChanged(IEditor sender,int kind,[MarshalAs(UnmanagedType.SafeArray,SafeArraySubType=VarEnum.VT_BSTR)]string[] strings);
}
