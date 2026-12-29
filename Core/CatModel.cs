using System;
using System.Drawing;
using System.Collections.Generic;

interface IDesktop {
    Rectangle WorkArea(Rectangle bounds);
    Rectangle MonitorBounds(Rectangle area);
    Point Pointer { get; }
    IList<Surface> Windows();
}

enum Activity { Walk, Sit, Nap, Jump, Fall, Land, Peek, Prepare, Climb }

sealed class CatModel {
    internal readonly IDesktop desktop;
    internal readonly Random random;
    internal readonly Navigation navigation;
    internal readonly Movement motion;
    internal readonly ToyGame game;
    internal Activity state;
    internal int scale = 5, direction = 1, duration, ground;
    internal long started, nextExplore, until;
    internal long Time { get; private set; }
    internal double pos;
    internal Rectangle area;
    internal Surface platform;
    internal string message;
    internal bool paused, explore = true;
    internal int Width { get { return 20 * scale; } }
    internal int Height { get { return Width; } }
    internal Rectangle Bounds {
        get { return new Rectangle((int)Math.Round(pos), ground - Height, Width, Height); }
    }

    internal CatModel(IDesktop desktop, Rectangle area, int seed) {
        this.desktop = desktop;
        random = new Random(seed);
        navigation = new Navigation(this);
        motion = new Movement(this);
        game = new ToyGame(this);
        this.area = area;
        pos = area.Left + area.Width / 3;
        ground = area.Bottom;
        ResizeCat(scale);
        Begin(Activity.Walk);
    }

    internal List<Surface> Surfaces() {
        return Surface.Visible(desktop.Windows(),area,Width,Height);
    }

    void FollowWindow() {
        var windows = desktop.Windows();
        foreach (var window in windows) {
            if (window.Id != platform.Id) continue;
            double x = pos + window.Frame.Left - platform.Frame.Left;
            int y = window.Frame.Top;
            Rectangle work = area;
            var proposed = new Rectangle((int)Math.Round(x),y-Height,Width,Height);
            if (!area.Contains(proposed)) work = desktop.WorkArea(proposed);
            foreach (var edge in Surface.Visible(windows,work,Width,Height)) {
                if (edge.Id != platform.Id || !edge.Supports(x,Width)) continue;
                bool moved = x != pos || ground != y;
                area = work;
                platform = edge;
                pos = x;
                ground = y;
                if (moved && state == Activity.Prepare) motion.Replan();
                return;
            }
            break;
        }
        motion.Fall();
    }
    internal void ResumeWalk() { paused = false; }
    internal void Pause(bool value) {
        if (paused == value) return;
        ResetPlay();
        paused = value;
        Begin(paused ? Activity.Sit : Activity.Walk);
    }
    internal void ResetPlay() {
        game.Clear();
        motion.Cancel();
        nextExplore = Time + random.Next(18000,33000);
    }
    internal void Say(string text) {
        message = text;
        until = Time + 2400;
    }
    internal void Drag(Point location, Rectangle work) {
        if(game.toy!=Toy.None || state!=Activity.Sit || motion.approaching) {
            ResetPlay();
            Begin(Activity.Sit);
        }
        platform = Surface.Empty;
        area = work;
        pos = location.X;
        ground = location.Y + Height;
        Place();
    }
    internal int Limit(double v,int low,int high) {
        return Math.Max(low,Math.Min(high,(int)Math.Round(v)));
    }
    internal void ResizeCat(int size) {
        ResetPlay(); Begin(Activity.Sit); scale = size;
        Place();
    }

    internal void Place() {
        pos = Math.Max(area.Left, Math.Min(area.Right - Width, pos));
        ground = Math.Max(area.Top + Height, Math.Min(area.Bottom, ground));
    }

    internal void Begin(Activity next) {
        if (next != Activity.Walk) motion.Stop();
        state = next;
        started = Time;
        switch (state) {
            case Activity.Walk: duration = random.Next(4000,11000); break;
            case Activity.Nap: duration = random.Next(6000,12000); break;
            case Activity.Jump: duration = 630; break;
            default: duration = random.Next(2000,5000); break;
        }
    }

    long check;
    internal void Advance(int milliseconds) {
        Time += milliseconds;
        long now = Time;
        double dt = Math.Min(milliseconds,100)/1000.0;
        if(now>check) {
            check=now+250;
            Rectangle work=desktop.WorkArea(Bounds);
            if(work!=area) {
                area=work; ResetPlay(); platform=Surface.Empty; ground=area.Bottom;
                Place(); Begin(Activity.Sit);
            }
        }
        if (!platform.IsEmpty) FollowWindow();
        if(!paused && !motion.Busy && platform.IsEmpty && ground<area.Bottom) motion.Fall();
        if(game.toy!=Toy.None) game.Chase(now,dt);
        if(motion.Busy)
            motion.Travel(dt,now-started);
        else if(game.toy==Toy.None && !paused) {
            if(explore && now>=nextExplore) {
                if(ground!=area.Bottom && random.Next(2)==0) motion.Down();
                else if(random.Next(3)==0) motion.Edge();
                else navigation.Start(true);
            } else if(now-started>=duration) {
                if(state==Activity.Walk) Begin(random.Next(3)==0 ? Activity.Nap : Activity.Sit);
                else {
                    if(random.Next(2)==0) direction*=-1;
                    Begin(Activity.Walk);
                }
            } else if(state==Activity.Walk) {
                motion.Walk(dt);
            }
        }
    }
}
