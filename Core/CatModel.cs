using System;
using System.Drawing;
using System.Collections.Generic;

interface IDesktop {
    Rectangle WorkArea(Rectangle bounds);
    Rectangle MonitorBounds(Rectangle area);
    int Dpi(Rectangle work);
    Point Pointer { get; }
    IList<Surface> Windows();
}

enum Activity { Walk, Sit, Nap, Jump, Fall, Land, Peek, Prepare, Grip, Climb }

sealed class CatModel {
    internal readonly IDesktop desktop;
    internal readonly Random random;
    internal readonly Habits habits;
    internal SocialGroup.Encounter social;
    internal long nextSocial=2500;
    internal bool dishOccupied;
    internal CatProfile profile { get; private set; }
    internal void SetProfile(CatProfile value) {
        social=null;
        profile=value;
        habits.Reset();
        nextExplore=Time+ExploreDelay();
    }
    int ExploreDelay() {
        return profile.Kind==Personality.Rebel ? random.Next(9000,16000) :
            profile.Kind==Personality.Calm ? random.Next(28000,45000) : random.Next(18000,33000);
    }
    internal readonly Navigation navigation;
    internal readonly Movement motion;
    internal readonly ToyGame game;
    internal Activity state;
    int baseScale = 5;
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
        habits = new Habits(this);
        SetProfile(new CatProfile());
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

    // Keep the window-relative anchor while the sprite straddles two work areas.
    double seamOffset;
    void FollowWindow() {
        var windows = desktop.Windows();
        foreach (var window in windows) {
            if (window.Id != platform.Id) continue;
            double x = pos + seamOffset + window.Frame.Left - platform.Frame.Left;
            int y = window.Frame.Top;
            Rectangle work = area;
            var proposed = new Rectangle((int)Math.Round(x),y-Height,Width,Height);
            if (!area.Contains(proposed)) work = desktop.WorkArea(proposed);
            int nextScale = work == area ? scale : ScaleFor(work);
            int size = nextScale*20;
            if (x+size<=work.Left || x>=work.Right) break;
            double inside = Math.Max(work.Left, Math.Min(work.Right-size,x));
            foreach (var edge in Surface.Visible(windows,work,size,size)) {
                if (edge.Id != platform.Id || !edge.Supports(inside,size)) continue;
                bool moved = inside != pos || ground != y;
                seamOffset = x-inside;
                if (work != area) {
                    ResetPlay();
                    Begin(Activity.Sit);
                    scale = nextScale;
                }
                area = work;
                platform = edge;
                pos = inside;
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
        social=null;
        game.Clear();
        motion.Cancel();
        nextExplore = Time + ExploreDelay();
    }
    internal void Say(string text) {
        message = text;
        until = Time + 2400;
    }
    internal void Drag(Point location, Rectangle work) {
        if(social!=null || game.toy!=Toy.None || state!=Activity.Sit || motion.approaching) {
            ResetPlay();
            Begin(Activity.Sit);
        }
        platform = Surface.Empty;
        if (area != work) scale = ScaleFor(work);
        area = work;
        pos = location.X;
        ground = location.Y + Height;
        Place();
    }
    internal int Limit(double v,int low,int high) {
        return Math.Max(low,Math.Min(high,(int)Math.Round(v)));
    }
    internal int ScaleFor(Rectangle work) {
        int pixels = (baseScale*desktop.Dpi(work)+48)/96;
        return Math.Max(1,Math.Min(pixels,Math.Min(work.Width,work.Height)/20));
    }

    internal void ResizeCat(int size) {
        ResetPlay(); Begin(Activity.Sit); baseScale = size; scale = ScaleFor(area);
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
            case Activity.Walk: duration = profile.Kind==Personality.Calm ? random.Next(9000,16000) : random.Next(4000,11000); break;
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
            int nextScale = ScaleFor(work);
            if(work!=area || nextScale!=scale) {
                bool onFloor = ground == area.Bottom;
                area=work; scale=nextScale; ResetPlay();
                if (onFloor) ground=area.Bottom;
                Place(); Begin(Activity.Sit);
            }
        }
        if (!platform.IsEmpty) FollowWindow();
        else seamOffset = 0;
        if(!paused && !motion.Busy && platform.IsEmpty && ground<area.Bottom) motion.Fall();
        habits.Update(dt);
        if(social!=null) return;
        if(game.toy!=Toy.None) game.Chase(now,dt);
        if(motion.Busy)
            motion.Travel(dt,now-started);
        else if(game.toy==Toy.None && !paused) {
            if(explore && now>=nextExplore && state!=Activity.Nap && habits.stress<40 && (habits.curiosity>=40 || habits.Boredom>=75)) {
                habits.Investigate();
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
