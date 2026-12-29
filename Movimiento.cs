using System;
using System.Drawing;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

partial class Cat {
    delegate bool Visit(IntPtr h,IntPtr data);
    [DllImport("user32.dll")] static extern bool EnumWindows(Visit visit,IntPtr data);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,[Out] int[] r);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h,int attr,[Out] int[] r,int size);

    List<Rectangle> Surfaces() {
        var covered=new List<Rectangle>();
        var surfaces=new List<Rectangle>();
        EnumWindows(delegate(IntPtr h,IntPtr data) {
            if(h==Handle || h==item.Handle || h==bubble.Handle || !IsWindowVisible(h) || IsIconic(h)) return true;
            int[] r=new int[4];
            if(DwmGetWindowAttribute(h,14,r,4)==0 && r[0]!=0) return true;
            if(DwmGetWindowAttribute(h,9,r,16)!=0 && !GetWindowRect(h,r)) return true;
            Rectangle rect=Rectangle.Intersect(area,Rectangle.FromLTRB(r[0],r[1],r[2],r[3]));
            if(rect.Width<Width || rect.Height<60) return true;
            if(rect.Top>=area.Top+Height) {
                var parts=new List<Rectangle>{rect};
                foreach(var cover in covered) {
                    if(cover.Top>rect.Top || cover.Bottom<=rect.Top) continue;
                    for(int i=parts.Count-1;i>=0;i--) {
                        var part=parts[i];
                        if(!part.IntersectsWith(cover)) continue;
                        parts.RemoveAt(i);
                        if(cover.Left-part.Left>=Width) parts.Add(Rectangle.FromLTRB(part.Left,part.Top,cover.Left,part.Bottom));
                        if(part.Right-cover.Right>=Width) parts.Add(Rectangle.FromLTRB(cover.Right,part.Top,part.Right,part.Bottom));
                    }
                }
                surfaces.AddRange(parts);
            }
            covered.Add(rect);
            return true;
        },IntPtr.Zero);
        return surfaces;
    }
    void Leap(double x,int y,Rectangle surface) {
        approaching=false;
        fromX=pos; fromY=ground;
        goalX=Limit(x,area.Left,area.Right-Width);
        goalY=Limit(y,area.Top+Height,area.Bottom);
        platform=surface;
        if(goalX!=pos) direction=Math.Sign(goalX-pos);
        Begin(Activity.Prepare);
    }
    void Down() {
        ResetPlay(); ResumeWalk();
        Leap(pos+direction*Width*2,area.Bottom,Rectangle.Empty);
    }
    void Explore(bool climbing) {
        ResetPlay(); ResumeWalk();
        var choices=Surfaces();
        choices.RemoveAll(r=>r.Top==ground && pos>=r.Left && pos+Width<=r.Right);
        if(choices.Count==0) {
            Begin(Activity.Sit); Say("Sin ventana libre");
            return;
        }
        Rectangle target=choices[random.Next(choices.Count)];
        if(!climbing) Leap(target.Left+(target.Width-Width)/2,target.Top,target);
        else {
            bool left=target.Left-area.Left>=Width;
            if(!left && area.Right-target.Right<Width) { Edge(); return; }
            Approach(left ? target.Left-Width : target.Right,target.Top,target,left ? 1 : -1);
        }
    }
    void Edge() {
        ResetPlay(); ResumeWalk();
        Rectangle bounds=Screen.FromRectangle(area).Bounds;
        bool right=area.Right<bounds.Right || (area.Left==bounds.Left && pos>area.Left+area.Width/2);
        Approach(right ? area.Right-Width : area.Left,area.Top+Height+30,Rectangle.Empty,right ? 1 : -1);
    }
    void Approach(int x,int y,Rectangle surface,int side) {
        goalX=x; goalY=y; wall=side; platform=surface;
        approaching=true; Begin(Activity.Walk);
    }
    void Travel(double dt,long elapsed) {
        if(approaching) {
            double delta=goalX-pos;
            direction=delta<0 ? -1 : 1;
            pos+=direction*Math.Min(Math.Abs(delta),dt*scale*90);
            if(Math.Abs(pos-goalX)<1) {
                approaching=false; direction=wall; feet=ground;
                Begin(Activity.Climb);
            }
        } else if(state==Activity.Climb) {
            feet+=Math.Sign(goalY-feet)*Math.Min(Math.Abs(goalY-feet),dt*scale*55);
            ground=(int)Math.Round(feet);
            if(ground==goalY) {
                if(platform.IsEmpty) { Say("¡Qué frío!"); Leap(pos-wall*Width*3,area.Bottom,Rectangle.Empty); }
                else Leap(pos+wall*Width,ground,platform);
            }
        } else if(state==Activity.Prepare) {
            if(elapsed>=320) {
                Begin(Activity.Jump);
                duration=Limit(430+Math.Sqrt(Math.Abs(goalY-fromY)+Math.Abs(goalX-fromX))*18,480,1450);
            }
        } else {
            double t=Math.Min(1,elapsed/(double)duration);
            pos=fromX+(goalX-fromX)*t;
            double arc=Math.Min(scale*32,Math.Min(fromY,goalY)-area.Top-Height);
            ground=(int)Math.Round(fromY+(goalY-fromY)*t-4*t*(1-t)*Math.Max(0,arc));
            if(t>=1) { Begin(Activity.Sit); nextExplore=clock.ElapsedMilliseconds+13000; }
        }
        Place();
    }
}
