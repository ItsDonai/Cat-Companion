using System;
using System.Drawing;

// Coordinates use screen pixels, positive Y down. Times are in seconds.
sealed class Flight {
    readonly double x, y, gravity, launch;
    internal readonly double endX, endY, seconds;
    internal readonly Surface target;

    Flight(CatModel cat, double toX, int toY, Surface surface, bool falling, double startX, int startY) {
        x = startX;
        y = startY;
        endX = toX;
        endY = toY;
        target = surface;
        gravity = 540 * cat.scale;
        double clearance = Math.Min(y, endY) - (cat.area.Top + cat.Height);
        double rise = falling ? 0 : Math.Max(0, y-endY) + Math.Min(26*cat.scale, Math.Max(0,clearance));
        launch = Math.Sqrt(2 * gravity * rise);
        seconds = (launch + Math.Sqrt(2 * gravity * Math.Max(0,rise + endY-y))) / gravity;
    }

    internal static Flight Jump(CatModel cat, double x, int y, Surface surface) {
        return new Flight(cat, Math.Max(cat.area.Left,Math.Min(cat.area.Right-cat.Width,x)),
            cat.Limit(y,cat.area.Top+cat.Height,cat.area.Bottom),surface,false,cat.pos,cat.ground);
    }

    internal static bool CanJump(CatModel cat, double x, int y, double toX, Surface target) {
        return new Flight(cat,toX,target.Top,target,false,x,y).Reachable(cat.scale);
    }

    internal static Flight Drop(CatModel cat) {
        Surface support = Surface.Empty;
        int floor = cat.area.Bottom;
        foreach (var r in cat.Surfaces()) {
            if (r.Top >= cat.ground && r.Top < floor && cat.pos >= r.Left && cat.pos+cat.Width <= r.Right) {
                support = r;
                floor = r.Top;
            }
        }
        return new Flight(cat,cat.pos,floor,support,true,cat.pos,cat.ground);
    }

    internal bool Reachable(int scale) {
        return y-endY <= 65*scale && Math.Abs(endX-x) <= seconds*scale*145;
    }

    internal void Apply(CatModel cat, double elapsed) {
        double t = Math.Min(elapsed,seconds);
        cat.pos = seconds == 0 ? endX : x+(endX-x)*t/seconds;
        cat.ground = (int)Math.Round(y-launch*t+gravity*t*t/2);
    }

    internal int Recovery {
        get { return (int)Math.Min(360,90+Math.Max(0,endY-y)/gravity*580); }
    }
}
