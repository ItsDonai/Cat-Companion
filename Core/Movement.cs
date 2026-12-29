using System;
using System.Drawing;
using System.Collections.Generic;

sealed class Movement {
    readonly CatModel cat;
    internal Movement(CatModel cat) { this.cat = cat; }
    double fromX, fromY, goalX, goalY, feet;
    internal bool approaching;
    int wall;

    internal void Walk(double dt) {
        int min=cat.platform.IsEmpty ? cat.area.Left : cat.platform.Left;
        int max=(cat.platform.IsEmpty ? cat.area.Right : cat.platform.Right)-cat.Width;
        cat.pos+=cat.direction*cat.scale*17*dt;
        if(cat.pos<=min || cat.pos>=max) cat.direction*=-1;
        cat.pos=Math.Max(min,Math.Min(max,cat.pos));
        cat.Place();
    }

    internal void Leap(double x,int y,Rectangle surface) {
        approaching=false;
        fromX=cat.pos; fromY=cat.ground;
        goalX=cat.Limit(x,cat.area.Left,cat.area.Right-cat.Width);
        goalY=cat.Limit(y,cat.area.Top+cat.Height,cat.area.Bottom);
        cat.platform=surface;
        if(goalX!=cat.pos) cat.direction=Math.Sign(goalX-cat.pos);
        cat.Begin(Activity.Prepare);
    }
    internal void Down() {
        cat.ResetPlay(); cat.ResumeWalk();
        Leap(cat.pos+cat.direction*cat.Width*2,cat.area.Bottom,Rectangle.Empty);
    }
    internal void Explore(bool climbing) {
        cat.ResetPlay(); cat.ResumeWalk();
        var choices=cat.Surfaces();
        choices.RemoveAll(r=>r.Top==cat.ground && cat.pos>=r.Left && cat.pos+cat.Width<=r.Right);
        if(choices.Count==0) {
            cat.Begin(Activity.Sit); cat.Say("Sin ventana libre");
            return;
        }
        Rectangle target=choices[cat.random.Next(choices.Count)];
        if(!climbing) Leap(target.Left+(target.Width-cat.Width)/2,target.Top,target);
        else {
            bool left=target.Left-cat.area.Left>=cat.Width;
            if(!left && cat.area.Right-target.Right<cat.Width) { Edge(); return; }
            Approach(left ? target.Left-cat.Width : target.Right,target.Top,target,left ? 1 : -1);
        }
    }
    internal void Edge() {
        cat.ResetPlay(); cat.ResumeWalk();
        Rectangle bounds=cat.desktop.MonitorBounds(cat.area);
        bool right=cat.area.Right<bounds.Right || (cat.area.Left==bounds.Left && cat.pos>cat.area.Left+cat.area.Width/2);
        Approach(right ? cat.area.Right-cat.Width : cat.area.Left,cat.area.Top+cat.Height+30,Rectangle.Empty,right ? 1 : -1);
    }
    internal void Approach(int x,int y,Rectangle surface,int side) {
        goalX=x; goalY=y; wall=side; cat.platform=surface;
        approaching=true; cat.Begin(Activity.Walk);
    }
    internal void Travel(double dt,long elapsed) {
        if(approaching) {
            double delta=goalX-cat.pos;
            cat.direction=delta<0 ? -1 : 1;
            cat.pos+=cat.direction*Math.Min(Math.Abs(delta),dt*cat.scale*90);
            if(Math.Abs(cat.pos-goalX)<1) {
                approaching=false; cat.direction=wall; feet=cat.ground;
                cat.Begin(Activity.Climb);
            }
        } else if(cat.state==Activity.Climb) {
            feet+=Math.Sign(goalY-feet)*Math.Min(Math.Abs(goalY-feet),dt*cat.scale*55);
            cat.ground=(int)Math.Round(feet);
            if(cat.ground==goalY) {
                if(cat.platform.IsEmpty) { cat.Say("¡Qué frío!"); Leap(cat.pos-wall*cat.Width*3,cat.area.Bottom,Rectangle.Empty); }
                else Leap(cat.pos+wall*cat.Width,cat.ground,cat.platform);
            }
        } else if(cat.state==Activity.Prepare) {
            if(elapsed>=320) {
                cat.Begin(Activity.Jump);
                cat.duration=cat.Limit(430+Math.Sqrt(Math.Abs(goalY-fromY)+Math.Abs(goalX-fromX))*18,480,1450);
            }
        } else {
            double t=Math.Min(1,elapsed/(double)cat.duration);
            cat.pos=fromX+(goalX-fromX)*t;
            double arc=Math.Min(cat.scale*32,Math.Min(fromY,goalY)-cat.area.Top-cat.Height);
            cat.ground=(int)Math.Round(fromY+(goalY-fromY)*t-4*t*(1-t)*Math.Max(0,arc));
            if(t>=1) { cat.Begin(Activity.Sit); cat.nextExplore=cat.Time+13000; }
        }
        cat.Place();
    }
}
