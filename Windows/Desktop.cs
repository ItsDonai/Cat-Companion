using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;

sealed class Desktop : IDesktop {
    public Rectangle WorkArea(Rectangle bounds) { return Screen.FromRectangle(bounds).WorkingArea; }
    public Rectangle MonitorBounds(Rectangle area) { return Screen.FromRectangle(area).Bounds; }
    public Point Pointer { get { return Cursor.Position; } }

    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point point, uint flags);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    public int Dpi(Rectangle area) {
        var center = new Point(area.Left+area.Width/2,area.Top+area.Height/2);
        uint x,y;
        try {
            if (GetDpiForMonitor(MonitorFromPoint(center,2),0,out x,out y)==0 && x>0) return (int)x;
        } catch (DllNotFoundException) { }
          catch (EntryPointNotFoundException) { }
        return 96;
    }

    delegate bool Visit(IntPtr h,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit,IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,[Out] int[] r);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,[Out] int[] r,int size);

    List<Surface> snapshot;
    internal void BeginFrame() { snapshot = null; }

    public IList<Surface> Windows() {
        if (snapshot != null) return snapshot;
        snapshot = new List<Surface>();
        int[] r = new int[4];
        EnumWindows(delegate(IntPtr h,IntPtr data) {
            if (!IsWindowVisible(h) || IsIconic(h) || Control.FromHandle(h)!=null) return true;
            if (DwmGetWindowAttribute(h,14,r,4)==0 && r[0]!=0) return true;
            if (DwmGetWindowAttribute(h,9,r,16)!=0 && !GetWindowRect(h,r)) return true;
            snapshot.Add(new Surface(h,Rectangle.FromLTRB(r[0],r[1],r[2],r[3])));
            return true;
        },IntPtr.Zero);
        return snapshot;
    }
}
