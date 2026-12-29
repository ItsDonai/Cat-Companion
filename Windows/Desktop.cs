using System;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;

sealed class Desktop : IDesktop {
    public Rectangle WorkArea(Rectangle bounds) { return Screen.FromRectangle(bounds).WorkingArea; }
    public Rectangle MonitorBounds(Rectangle area) { return Screen.FromRectangle(area).Bounds; }
    public Point Pointer { get { return Cursor.Position; } }

    delegate bool Visit(IntPtr h,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit,IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,[Out] int[] r);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,[Out] int[] r,int size);

    public List<Rectangle> Surfaces(Rectangle area, int width, int height) {
        var covered=new List<Rectangle>();
        var surfaces=new List<Rectangle>();
        EnumWindows(delegate(IntPtr h,IntPtr data) {
            if(Control.FromHandle(h)!=null || !IsWindowVisible(h) || IsIconic(h)) return true;
            int[] r=new int[4];
            if(DwmGetWindowAttribute(h,14,r,4)==0 && r[0]!=0) return true;
            if(DwmGetWindowAttribute(h,9,r,16)!=0 && !GetWindowRect(h,r)) return true;
            Rectangle rect=Rectangle.Intersect(area,Rectangle.FromLTRB(r[0],r[1],r[2],r[3]));
            if(rect.Width<width || rect.Height<60) return true;
            if(rect.Top>=area.Top+height) {
                var parts=new List<Rectangle>{rect};
                foreach(var cover in covered) {
                    if(cover.Top>rect.Top || cover.Bottom<=rect.Top) continue;
                    for(int i=parts.Count-1;i>=0;i--) {
                        var part=parts[i];
                        if(!part.IntersectsWith(cover)) continue;
                        parts.RemoveAt(i);
                        if(cover.Left-part.Left>=width) parts.Add(Rectangle.FromLTRB(part.Left,part.Top,cover.Left,part.Bottom));
                        if(part.Right-cover.Right>=width) parts.Add(Rectangle.FromLTRB(cover.Right,part.Top,part.Right,part.Bottom));
                    }
                }
                surfaces.AddRange(parts);
            }
            covered.Add(rect);
            return true;
        },IntPtr.Zero);
        return surfaces;
    }
}
