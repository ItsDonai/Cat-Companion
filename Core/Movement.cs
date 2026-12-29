using System;
using System.Drawing;


sealed class Movement {
    readonly CatModel cat;
    internal Movement(CatModel cat) { this.cat = cat; }
    double goalX, goalY, feet, speed;
    Flight flight;
    internal double Speed { get { return Math.Abs(speed); } }
    internal bool Busy {
        get { return approaching || cat.state == Activity.Prepare || cat.state == Activity.Jump ||
            cat.state == Activity.Fall || cat.state == Activity.Land || cat.state == Activity.Climb; }
    }
    internal void Stop() { speed = 0; }
    internal bool approaching;
    int wall;
    Surface climbTarget;
    bool afterLanding;

    internal void Cancel() {
        approaching = afterLanding = false;
        Stop();
    }

    // Brake when the remaining distance equals the stopping distance v²/(2a).
    internal void MoveTowards(double target, double pace, double dt) {
        double delta = target-cat.pos;
        double acceleration = cat.scale*300;
        double desired = Math.Sign(delta)*Math.Min(pace*cat.scale, Math.Sqrt(2*acceleration*Math.Abs(delta)));
        double change = acceleration*dt;
        speed += Math.Max(-change,Math.Min(change,desired-speed));
        double step = speed*dt;
        if (Math.Abs(step)>=Math.Abs(delta) && step*delta>=0) {
            cat.pos = target;
            Stop();
        } else cat.pos += step;
        cat.Place();
    }

    internal void Walk(double dt) {
        Rectangle floor = cat.platform.IsEmpty ? cat.area : cat.platform.Segment;
        double edge = cat.direction > 0 ? floor.Right-cat.Width : floor.Left;
        MoveTowards(edge,17,dt);
        if (cat.pos == edge) cat.direction *= -1;
    }

    internal void Leap(double x,int y,Surface surface) {
        approaching = false;
        flight = Flight.Jump(cat,x,y,surface);
        if (flight.endX != cat.pos) cat.direction = Math.Sign(flight.endX-cat.pos);
        cat.Begin(Activity.Prepare);
    }

    internal void Replan() {
        if (flight.target.Id == cat.platform.Id)
            flight = Flight.Jump(cat,cat.pos,cat.ground,cat.platform);
        else {
            flight = Flight.Jump(cat,flight.endX,(int)flight.endY,flight.target);
            if (!flight.target.IsEmpty && !flight.Reachable(cat.scale)) cat.Begin(Activity.Sit);
        }
    }

    internal void Fall() {
        approaching = false;
        cat.platform = Surface.Empty;
        flight = Flight.Drop(cat);
        cat.Begin(Activity.Fall);
    }

    void Fly(long elapsed) {
        double seconds = elapsed/1000.0;
        flight.Apply(cat,seconds);
        if (seconds < flight.seconds) return;
        if (!flight.target.IsEmpty) {
            cat.platform = cat.Surfaces().Find(r => r.Id == flight.target.Id &&
                r.Top == cat.ground && r.Supports(cat.pos,cat.Width));
            if (cat.platform.IsEmpty) {
                Fall();
                return;
            }
        }
        cat.Begin(Activity.Land);
        cat.duration = flight.Recovery;
        cat.nextExplore = cat.Time+13000;
    }

    double LandingX(Surface r) {
        return Math.Max(r.Left, Math.Min(r.Right-cat.Width,cat.pos));
    }
    internal void Down() {
        cat.ResetPlay(); cat.ResumeWalk();
        Leap(cat.pos+cat.direction*cat.Width*2,cat.area.Bottom,Surface.Empty);
    }
    internal void Explore(bool climbing) {
        cat.ResetPlay(); cat.ResumeWalk();
        var choices=cat.Surfaces();
        choices.RemoveAll(r=>r.Top==cat.ground && cat.pos>=r.Left && cat.pos+cat.Width<=r.Right);
        if (!climbing) choices.RemoveAll(r => !Flight.Jump(cat,LandingX(r),r.Top,r).Reachable(cat.scale));
        if(choices.Count==0) {
            cat.Begin(Activity.Sit); cat.Say("Fuera de alcance");
            return;
        }
        Surface target=choices[cat.random.Next(choices.Count)];
        if(!climbing) Leap(LandingX(target),target.Top,target);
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
        Approach(right ? cat.area.Right-cat.Width : cat.area.Left,cat.area.Top+cat.Height+30,Surface.Empty,right ? 1 : -1);
    }
    internal void Approach(int x,int y,Surface surface,int side) {
        goalX=x; goalY=y; wall=side; climbTarget=surface;
        if (cat.ground != cat.area.Bottom) {
            afterLanding = true;
            Leap(cat.pos,cat.area.Bottom,Surface.Empty);
        } else StartApproach();
    }

    void StartApproach() {
        afterLanding = false;
        approaching = true;
        cat.Begin(Activity.Walk);
    }
    internal void Travel(double dt,long elapsed) {
        if(approaching) {
            double delta=goalX-cat.pos;
            cat.direction=delta<0 ? -1 : 1;
            MoveTowards(goalX,55,dt);
            if(cat.pos==goalX) {
                if (!climbTarget.IsEmpty && !cat.Surfaces().Contains(climbTarget)) {
                    Cancel();
                    cat.Begin(Activity.Sit);
                    return;
                }
                approaching=false; cat.direction=wall; feet=cat.ground;
                cat.Begin(Activity.Climb);
            }
        } else if(cat.state==Activity.Climb) {
            feet+=Math.Sign(goalY-feet)*Math.Min(Math.Abs(goalY-feet),dt*cat.scale*55);
            cat.ground=(int)Math.Round(feet);
            if(cat.ground==goalY) {
                if(climbTarget.IsEmpty) { cat.Say("¡Qué frío!"); Leap(cat.pos-wall*cat.Width*3,cat.area.Bottom,Surface.Empty); }
                else Leap(cat.pos+wall*cat.Width,cat.ground,climbTarget);
            }
        } else if(cat.state==Activity.Prepare) {
            if(elapsed>=320) {
                cat.Begin(Activity.Jump);
                cat.duration = Math.Max(1,(int)Math.Ceiling(flight.seconds*1000));
                cat.platform = Surface.Empty;
            }
        } else if(cat.state==Activity.Land) {
            if(elapsed>=cat.duration) {
                if (afterLanding) StartApproach();
                else cat.Begin(Activity.Sit);
            }
        } else Fly(elapsed);
        cat.Place();
    }
}
