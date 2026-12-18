using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

// 通过桌面 Shell 视图只读查询图标，不枚举文件、不截屏、不操作桌面项目。
internal sealed class DesktopIcon
{
    internal Point Center;
    internal BitmapSource Image;
    internal double Diameter=32;
    internal NativePoint Pixel;
    internal IntPtr List;
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativePoint {public int X,Y;}
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct FileInfo {
        public IntPtr Icon;
        public int Index;
        public uint Attributes;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string Type;
    }
    [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(IntPtr pidl,uint flags,out FileInfo info,uint size,uint options);
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string name,string text);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr window,ref NativePoint point);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPhysicalPoint(NativePoint p);

    // 以下接口的占位方法只用于保持 COM 虚表的顺序。
    [ComImport,Guid("85CB6900-4D95-11CF-960C-0080C7F4EE85"),InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IShellWindows {
        void Count();void Item();void NewEnum();void Register();void RegisterPending();
        void Revoke();void OnNavigate();void OnActivated();
        [PreserveSig] int FindWindowSW([In,MarshalAs(UnmanagedType.Struct)] ref object location,
            [In,MarshalAs(UnmanagedType.Struct)] ref object root,int category,out int hwnd,int options,
            [MarshalAs(UnmanagedType.IDispatch)]out object dispatch);
    }
    [ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IProvider {
        [PreserveSig] int QueryService(ref Guid service,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IBrowser browser);
    }
    [ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IBrowser {
        void GetWindow();void Help();void InsertMenus();void SetMenu();void RemoveMenus();
        void SetStatusText();void EnableModeless();void TranslateAccelerator();void Browse();
        void GetStream();void GetControlWindow();void SendControlMsg();
        [PreserveSig] int QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)]out object view);
    }
    [ComImport,Guid("000214E3-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellView {
        [PreserveSig] int GetWindow(out IntPtr window);
    }
    [ComImport,Guid("1AF3A467-214F-4298-908E-06B03E0B39F9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFolderView2 {
        void GetMode();void SetMode();void GetFolder();
        [PreserveSig] int Item(int index,out IntPtr pidl);
        [PreserveSig] int ItemCount(uint flags,out int count);
        void Items();void GetSelectionMarkedItem();void GetFocusedItem();
        [PreserveSig] int GetItemPosition(IntPtr pidl,out NativePoint point);
        void GetSpacing();void GetDefaultSpacing();void GetAutoArrange();void SelectItem();void SelectAndPositionItems();
        void SetGroupBy();void GetGroupBy();void SetViewProperty();void GetViewProperty();
        void SetTileViewProperties();void SetExtendedTileViewProperties();void SetText();
        void SetCurrentFolderFlags();void GetCurrentFolderFlags();void GetSortColumnCount();
        void SetSortColumns();void GetSortColumns();void GetItem();void GetVisibleItem();void GetSelectedItem();
        void GetSelection();void GetSelectionState();void InvokeVerbOnSelection();void SetViewModeAndIconSize();
        [PreserveSig] int GetViewModeAndIconSize(out int mode,out int size);
    }
    // 图标左上角和边长均来自同一桌面视图，避开混合 DPI 的辅助功能矩形和文件名高度。
    static bool IconCenter(IFolderView2 view,IntPtr list,IntPtr pidl,int size,out NativePoint pt)
    {
        if(view.GetItemPosition(pidl,out pt)!=0)return false;
        pt.X+=size/2;
        pt.Y+=size/2;
        return ClientToScreen(list,ref pt);
    }
    internal bool Visible(IntPtr overlay)
    {
        if(List==IntPtr.Zero)return true; // 手动试玩的示范文件夹
        IntPtr hit=WindowFromPhysicalPoint(Pixel);
        return IsWindowVisible(List) && (hit==List || (overlay!=IntPtr.Zero && hit==overlay));
    }
    static BitmapSource GetIcon(IntPtr pidl)
    {
        FileInfo info;
        // SHGFI_PIDL | SHGFI_ICON，只取图标句柄。
        if(SHGetFileInfo(pidl,0,out info,(uint)Marshal.SizeOf(typeof(FileInfo)),0x108)==IntPtr.Zero || info.Icon==IntPtr.Zero)return null;
        try{
            var source=Imaging.CreateBitmapSourceFromHIcon(info.Icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();return source;
        }finally{DestroyIcon(info.Icon);}
    }
    static void Release(object o){if(o!=null && Marshal.IsComObject(o))Marshal.ReleaseComObject(o);}
    internal static DesktopIcon Find(Rect area,Rect board,double zoom,double dpiX,double dpiY)
    {
        object windows=null,desktop=null,shellView=null;
        IBrowser browser=null;
        try{
            windows=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
            object location=0,root=null;
            int handle;
            if(((IShellWindows)windows).FindWindowSW(ref location,ref root,8,out handle,1,out desktop)!=0)return null;
            var service=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
            var iid=typeof(IBrowser).GUID;
            if(((IProvider)desktop).QueryService(ref service,ref iid,out browser)!=0 ||
               browser.QueryActiveShellView(out shellView)!=0)return null;
            IntPtr parent;
            if(((IShellView)shellView).GetWindow(out parent)!=0)return null;
            IntPtr list=FindWindowEx(parent,IntPtr.Zero,"SysListView32",null);
            if(list==IntPtr.Zero || !IsWindowVisible(list))return null;
            var view=(IFolderView2)shellView;
            int count,mode,size;
            if(view.ItemCount(2,out count)!=0 || count<1 || count>2048 ||
               view.GetViewModeAndIconSize(out mode,out size)!=0 || size<8 || size>512)return null;
            // 保留附近的几个候选，避免每次都找同一个图标。
            var distances=new double[]{double.MaxValue,double.MaxValue,double.MaxValue};
            var choices=new DesktopIcon[3];
            var indices=new int[3];
            int candidates=0;
            for(int i=0;i<count;i++){
                IntPtr pidl;
                if(view.Item(i,out pidl)!=0 || pidl==IntPtr.Zero)continue;
                NativePoint pt;
                try{if(!IconCenter(view,list,pidl,size,out pt))continue;}
                finally{Marshal.FreeCoTaskMem(pidl);}
                var pos=new Point(pt.X/dpiX,pt.Y/dpiY);
                if(!Fits(pos,area,board,zoom))continue;
                double distance=(pos-new Point(board.Left+board.Width/2,board.Top)).Length;
                if(distance>=distances[2] || WindowFromPhysicalPoint(pt)!=list)continue;
                int slot=2;
                while(slot>0 && distance<distances[slot-1]){
                    distances[slot]=distances[slot-1];indices[slot]=indices[slot-1];choices[slot]=choices[slot-1];
                    slot--;
                }
                distances[slot]=distance;indices[slot]=i;
                choices[slot]=new DesktopIcon{List=list,Center=pos,Pixel=pt,Diameter=size/(dpiX*zoom)};
                candidates=Math.Min(3,candidates+1);
            }
            IntPtr chosen;
            if(candidates==0)return null;
            int pick=new Random().Next(candidates);
            DesktopIcon found=choices[pick];
            if(view.Item(indices[pick],out chosen)!=0 || chosen==IntPtr.Zero)return null;
            try{
                // 列表刷新时索引可能已经变化，不能把新项目的图形叼到旧位置。
                NativePoint check;
                if(!IconCenter(view,list,chosen,size,out check) || check.X!=found.Pixel.X || check.Y!=found.Pixel.Y)return null;
                found.Image=GetIcon(chosen);
                return found.Image==null?null:found;
            }
            finally{Marshal.FreeCoTaskMem(chosen);}
        }finally{Release(shellView);Release(browser);Release(desktop);Release(windows);}
    }
    internal static bool Fits(Point p,Rect area,Rect board,double zoom)
    {
        var reach=new Rect(p.X-32*zoom,p.Y-117*zoom,64*zoom,150*zoom);
        if(!area.Contains(reach))return false;
        return Side(p,area,board,zoom)!=0;
    }
    internal static int Side(Point p,Rect area,Rect board,double zoom)
    {
        foreach(int side in new[]{p.X<board.Left+board.Width/2?-1:1,p.X<board.Left+board.Width/2?1:-1}){
            var stage=new Rect(p.X-(side>0?174:32)*zoom,p.Y-117*zoom,206*zoom,150*zoom);
            if(area.Contains(stage) && !board.IntersectsWith(stage))return side;
        }
        return 0;
    }
}
