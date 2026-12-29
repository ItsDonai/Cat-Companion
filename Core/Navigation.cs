using System;
using System.Collections.Generic;

// Each visible segment is a node. Walking along one costs no additional jumps.
sealed class Navigation {
    readonly CatModel cat;
    IntPtr destination;
    bool allowClimb, walking;
    double takeoff;
    int remaining;
    internal bool Active { get { return destination != IntPtr.Zero; } }
    internal bool Looking { get { return walking || cat.state == Activity.Peek; } }
    internal Navigation(CatModel cat) { this.cat = cat; }

    internal void Cancel() {
        destination = IntPtr.Zero;
        walking = false;
    }

    double Closest(Surface s, double x) {
        return Math.Max(s.Left,Math.Min(s.Right-cat.Width,x));
    }

    double Departure(Surface from, Surface to) {
        if (from.IsEmpty) return Closest(to,cat.pos);
        double left = from.Left, right = from.Right-cat.Width;
        return Math.Abs(Closest(to,left)-left) < Math.Abs(Closest(to,right)-right) ? left : right;
    }

    // Breadth first search returns the first leg of a shortest jump route.
    Surface Next(List<Surface> edges) {
        var queue = new Queue<Surface>();
        var first = new Dictionary<Surface,Surface>();
        queue.Enqueue(cat.platform);
        first.Add(cat.platform,Surface.Empty);
        while (queue.Count > 0) {
            Surface from = queue.Dequeue();
            int y = from.IsEmpty ? cat.ground : from.Top;
            foreach (Surface to in edges) {
                if (first.ContainsKey(to)) continue;
                double x = Departure(from,to);
                if (!Flight.CanJump(cat,x,y,Closest(to,x),to)) continue;
                first[to] = from.Equals(cat.platform) ? to : first[from];
                if (to.Id == destination) return first[to];
                queue.Enqueue(to);
            }
        }
        return Surface.Empty;
    }

    internal void InspectEdge() {
        Cancel();
        cat.Begin(Activity.Peek);
    }

    internal void Start(bool highest) {
        cat.ResetPlay();
        cat.ResumeWalk();
        var edges = cat.Surfaces();
        edges.RemoveAll(s => s.Id == cat.platform.Id || (highest && s.Top >= cat.ground));
        if (edges.Count == 0) { Turn(); return; }
        edges.Sort((a,b) => a.Top.CompareTo(b.Top));
        allowClimb = highest;
        remaining = 2*edges.Count+6;
        int start = highest ? 0 : cat.random.Next(edges.Count);
        for (int i=0;i<edges.Count;i++) {
            destination = edges[(start+i)%edges.Count].Id;
            if (highest || !Next(edges).IsEmpty) {
                Plan(false);
                return;
            }
        }
        Turn();
    }

    void Turn() {
        Cancel();
        cat.direction *= -1;
        cat.Begin(Activity.Sit);
        cat.nextExplore = cat.Time+13000;
    }

    internal void Plan(bool inspected) {
        if (cat.platform.Id == destination || --remaining < 0) { Turn(); return; }
        var edges = cat.Surfaces();
        Surface target = edges.Find(s => s.Id == destination);
        if (target.IsEmpty) { Turn(); return; }
        Surface step = Next(edges);
        if (step.IsEmpty && !allowClimb) { Turn(); return; }
        Surface aim = step.IsEmpty ? target : step;
        takeoff = Departure(cat.platform,aim);
        if (Math.Abs(cat.pos-takeoff)>0.5) {
            walking = true;
            cat.Begin(Activity.Walk);
            return;
        }
        if (!inspected) { Peek(aim); return; }
        if (step.IsEmpty) {
            Cancel();
            cat.motion.ClimbWindow(target);
        } else {
            cat.motion.Leap(Closest(step,cat.pos),step.Top,step);
        }
    }

    void Peek(Surface aim) {
        walking = false;
        if (!cat.platform.IsEmpty)
            cat.direction = cat.pos-cat.platform.Left < cat.platform.Right-cat.Width-cat.pos ? -1 : 1;
        else cat.direction = aim.Left+aim.Right >= 2*cat.pos+cat.Width ? 1 : -1;
        cat.Begin(Activity.Peek);
    }

    internal void Tick(double dt,long elapsed) {
        if (walking) {
            if (!cat.platform.IsEmpty && !cat.platform.Supports(takeoff,cat.Width)) {
                Plan(false);
                return;
            }
            cat.direction = takeoff < cat.pos ? -1 : 1;
            cat.motion.MoveTowards(takeoff,55,dt);
            if (cat.pos == takeoff) Plan(false);
        } else if (elapsed>=550) {
            if (Active) Plan(true);
            else if (cat.Time>=cat.nextExplore-5000) Start(true);
            else {
                cat.direction *= -1;
                cat.Begin(Activity.Walk);
            }
        }
    }
}
