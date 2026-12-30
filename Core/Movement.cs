using System;
using System.Drawing;


sealed class Movement {
    readonly CatModel cat;
    internal Movement(CatModel cat) { this.cat = cat; }
    double goalX, goalY, feet, speed;
    Flight flight;
    internal double Speed { get { return Math.Abs(speed); } }
    internal bool Busy {
        get { return cat.navigation.Looking || approaching || cat.state == Activity.Prepare || cat.state == Activity.Jump ||
            cat.state == Activity.Grip || cat.state == Activity.Fall || cat.state == Activity.Land || cat.state == Activity.Climb; }
    }
    internal void Stop() { speed = 0; }
    internal bool approaching;
    int wall;
    Surface climbTarget;
    bool afterLanding;

    internal void Cancel() {
        cat.navigation.Cancel();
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
        MoveTowards(edge,cat.habits.Retreating ? 70 : cat.profile.WalkSpeed,dt);
        if (cat.pos == edge) {
            if (cat.explore && cat.habits.stress<40 && !cat.platform.IsEmpty)
                cat.navigation.InspectEdge();
            else cat.direction *= -1;
        }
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
            if (!flight.target.IsEmpty && !flight.Reachable(cat.scale)) {
                if (cat.navigation.Active) cat.navigation.Plan(false);
                else cat.Begin(Activity.Sit);
            }
        }
    }

    internal void Fall() {
        Cancel();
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


    internal void Down() {
        cat.ResetPlay(); cat.ResumeWalk();
        Leap(cat.pos+cat.direction*cat.Width*2,cat.area.Bottom,Surface.Empty);
    }
    internal void Explore(bool climbing) {
        if (!climbing) { cat.navigation.Start(false); return; }
        cat.ResetPlay();
        cat.ResumeWalk();
        var choices = cat.Surfaces();
        choices.RemoveAll(r => r.Id == cat.platform.Id ||
            (!ClimbPath.Clear(cat,r,1,cat.area.Bottom) && !ClimbPath.Clear(cat,r,-1,cat.area.Bottom)));
        if (choices.Count == 0) { cat.Begin(Activity.Sit); return; }
        ClimbWindow(choices[cat.random.Next(choices.Count)]);
    }

    internal void ClimbWindow(Surface target) {
        bool left = ClimbPath.Clear(cat,target,1,cat.area.Bottom);
        bool right = ClimbPath.Clear(cat,target,-1,cat.area.Bottom);
        if (!left && !right) { cat.Begin(Activity.Sit); return; }
        if (right && (!left || Math.Abs(cat.pos-target.Right)<Math.Abs(cat.pos-target.Left+cat.Width)))
            Approach(target.Right,target.Top,target,-1);
        else Approach(target.Left-cat.Width,target.Top,target,1);
    }
    internal void Edge() {
        cat.ResetPlay(); cat.ResumeWalk();
        Rectangle bounds=cat.desktop.MonitorBounds(cat.area);
        bool right = ClimbPath.DesktopSide(bounds,cat.area,cat.pos+cat.Width/2)>0;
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
    bool TrackWall() {
        if (climbTarget.IsEmpty) return true;
        foreach (var edge in cat.Surfaces()) {
            if (edge.Id != climbTarget.Id) continue;
            int dy = edge.Top-climbTarget.Top;
            int y = cat.state==Activity.Climb ? cat.ground+dy : cat.area.Bottom;
            if (!ClimbPath.Clear(cat,edge,wall,y) || y>cat.area.Bottom) continue;
            goalX = wall>0 ? edge.Frame.Left-cat.Width : edge.Frame.Right;
            goalY = edge.Top;
            if (!approaching) cat.pos = goalX;
            if (cat.state==Activity.Climb) {
                if (y>edge.Frame.Bottom) return false;
                feet += dy;
                cat.ground = y;
            }
            climbTarget = edge;
            return true;
        }
        return false;
    }

    void Grab(long elapsed) {
        int bottom = climbTarget.IsEmpty ? cat.area.Bottom : Math.Min(cat.area.Bottom,climbTarget.Frame.Bottom);
        int gap = cat.area.Bottom-bottom;
        double t = Math.Min(1,Math.Max(0,elapsed-140)/(1000*Math.Sqrt(2.0*gap/(540*cat.scale))+1));
        cat.ground = bottom+(int)Math.Round(gap*(1-t)*(1-t));
        if (t>=1) {
            feet = cat.ground;
            cat.Begin(Activity.Climb);
        }
    }

    internal void Travel(double dt,long elapsed) {
        if ((approaching || cat.state==Activity.Grip || cat.state==Activity.Climb) && !TrackWall()) {
            if (cat.ground<cat.area.Bottom) Fall();
            else { Cancel(); cat.Begin(Activity.Sit); }
            return;
        }
        if (cat.navigation.Looking) {
            cat.navigation.Tick(dt,elapsed);
        } else if(approaching) {
            double delta=goalX-cat.pos;
            cat.direction=delta<0 ? -1 : 1;
            MoveTowards(goalX,55,dt);
            if(cat.pos==goalX) {
                approaching=false;
                cat.direction=wall;
                cat.Begin(Activity.Grip);
            }
        } else if(cat.state==Activity.Grip) {
            Grab(elapsed);
        } else if(cat.state==Activity.Climb) {
            // Alternate short pulls and holds, easing off near the top.
            double rhythm = 1 - 0.48*Math.Cos(elapsed*Math.PI/160);
            double pace = Math.Min(55*cat.scale,Math.Sqrt(2*300*cat.scale*Math.Max(0,feet-goalY)));
            feet = Math.Max(goalY,feet-dt*pace*rhythm);
            cat.ground=(int)Math.Round(feet);
            if(cat.ground==goalY) {
                if(climbTarget.IsEmpty) { Leap(cat.pos-wall*cat.Width*3,cat.area.Bottom,Surface.Empty); }
                else Leap(cat.pos+wall*cat.Width,cat.ground,climbTarget);
            }
        } else if(cat.state==Activity.Prepare) {
            if(elapsed>=320) {
                if (cat.navigation.Active && !cat.Surfaces().Exists(r => r.Id==flight.target.Id &&
                    r.Top==flight.endY && r.Supports(flight.endX,cat.Width))) {
                    cat.navigation.Plan(false);
                    return;
                }
                cat.Begin(Activity.Jump);
                cat.duration = Math.Max(1,(int)Math.Ceiling(flight.seconds*1000));
                cat.platform = Surface.Empty;
            }
        } else if(cat.state==Activity.Land) {
            if(elapsed>=cat.duration) {
                if (afterLanding) StartApproach();
                else if (cat.navigation.Active) cat.navigation.Plan(false);
                else cat.Begin(Activity.Sit);
            }
        } else Fly(elapsed);
        cat.Place();
    }
}
