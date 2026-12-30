using System;
using System.Drawing;

// A climb needs a real corner and a continuous, unobstructed strip along the wall.
static class ClimbPath {
    internal static bool Clear(CatModel cat, Surface edge, int side, int feet) {
        Rectangle frame = edge.Frame;
        int x = side > 0 ? frame.Left-cat.Width : frame.Right;
        if (side>0 ? edge.Left!=frame.Left : edge.Right!=frame.Right) return false;
        if (x<cat.area.Left || x+cat.Width>cat.area.Right) return false;
        int bottom = Math.Min(feet,frame.Bottom);
        if (feet-bottom>65*cat.scale) return false;
        var strip = Rectangle.FromLTRB(x-(side<0 ? 1 : 0),frame.Top-cat.Height,
            x+cat.Width+(side>0 ? 1 : 0),bottom);
        foreach (var window in cat.desktop.Windows()) {
            if (window.Id==edge.Id) return true;
            if (window.Frame.IntersectsWith(strip)) return false;
        }
        return false;
    }

    internal static int DesktopSide(Rectangle monitor, Rectangle work, double center) {
        int left = work.Left-monitor.Left;
        int right = monitor.Right-work.Right;
        if (left!=right) return right>left ? 1 : -1;
        return center >= work.Left+work.Width/2 ? 1 : -1;
    }
}
