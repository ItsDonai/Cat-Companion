using System;
using System.Drawing;
using System.Collections.Generic;

static class Checks {
    sealed class TestDesktop : IDesktop {
        internal readonly Rectangle area = new Rectangle(0,0,3392,1440);
        internal readonly List<Rectangle> windows = new List<Rectangle>();
        public Point Pointer { get; set; }
        public Rectangle WorkArea(Rectangle r) { return area; }
        public Rectangle MonitorBounds(Rectangle r) { return new Rectangle(0,0,3440,1440); }
        internal readonly List<Surface> overlays = new List<Surface>();
        public IList<Surface> Windows() {
            var result = new List<Surface>(overlays);
            for (int i=0; i<windows.Count; i++) result.Add(new Surface(new IntPtr(i+1),windows[i]));
            return result;
        }
    }

    static void Check(bool ok, string name) {
        if (!ok) throw new InvalidOperationException(name);
    }

    static void Routes() {
        var desk = new TestDesktop();
        var cat = new CatModel(desk,desk.area,5);
        cat.explore = false;
        desk.windows.Add(new Rectangle(1100,1200,300,180));
        desk.windows.Add(new Rectangle(1500,950,300,180));
        desk.windows.Add(new Rectangle(1900,700,300,180));
        cat.navigation.Start(true);
        int stops = 0, looks = cat.state==Activity.Peek ? 1 : 0;
        for (int i=0;i<650 && cat.motion.Busy;i++) {
            Activity previous = cat.state;
            cat.Advance(25);
            if (cat.state==Activity.Peek && previous!=Activity.Peek) {
                looks++;
                if (!cat.platform.IsEmpty) Check(cat.pos==cat.platform.Right-cat.Width,"Peek at edge");
            }
            if (cat.state==Activity.Land && previous!=Activity.Land) {
                stops++;
                Check(cat.platform.Id.ToInt32()==stops,"Visit in order");
            }
            Check(cat.state!=Activity.Climb,"Prefer reachable jumps");
        }
        Check(stops==3 && looks==3 && cat.ground==700 && !cat.navigation.Active,"Three-step route");

        cat = new CatModel(desk,desk.area,6);
        cat.navigation.Start(true);
        for(int i=0;i<250 && !(cat.state==Activity.Peek && cat.ground==1200);i++) cat.Advance(25);
        Check(cat.state==Activity.Peek && cat.ground==1200,"Inspect next leg");
        desk.windows[1] = new Rectangle(1500,300,300,180);
        for(int i=0;i<30;i++) cat.Advance(25);
        for(int i=0;i<500 && cat.motion.Busy;i++) {
            cat.Advance(25);
            Check(cat.platform.Id!=new IntPtr(2),"Avoid missing intermediate step");
        }
        Check(cat.ground==700 && cat.platform.Id==new IntPtr(3),"Replan via climb");
        cat = new CatModel(desk,desk.area,8);
        desk.windows[1] = new Rectangle(1500,950,300,180);
        cat.navigation.Start(true);
        desk.windows.RemoveAt(2);
        for(int i=0;i<30;i++) cat.Advance(25);
        Check(!cat.motion.Busy && cat.ground==1440,"Lost destination");

        desk.windows.Clear();
        desk.windows.Add(new Rectangle(1300,500,400,400));
        cat = new CatModel(desk,desk.area,7);
        cat.navigation.Start(true);
        bool peeked=false, climbed=false;
        for(int i=0;i<600 && cat.motion.Busy;i++) {
            cat.Advance(25);
            if(cat.state==Activity.Peek) peeked=true;
            if(cat.state==Activity.Climb) {
                Check(peeked,"Look before climbing");
                climbed=true;
            }
        }
        Check(climbed && cat.ground==500 && !cat.motion.Busy,"Climbing fallback");
        cat.explore=true;
        cat.direction=1;
        cat.pos=cat.platform.Right-cat.Width;
        cat.Begin(Activity.Walk);
        cat.Advance(25);
        Check(cat.state==Activity.Peek,"Autonomous edge inspection");
        for(int i=0;i<25;i++) cat.Advance(25);
        Check(cat.direction==-1 && cat.pos<cat.platform.Right-cat.Width,"Turn away from edge");
    }

    static void MovingWindows() {
        var desk = new TestDesktop();
        var cat = new CatModel(desk,desk.area,4);
        cat.explore = false;
        desk.windows.Add(new Rectangle(200,600,1000,500));
        cat.Drag(new Point(500,250),desk.area);
        cat.motion.Fall();
        for (int i=0;i<40;i++) cat.Advance(25);
        Check(cat.platform.Id==new IntPtr(1),"Attach to window");
        cat.Pause(true);
        for (int i=1;i<=20;i++) {
            desk.windows[0] = new Rectangle(200+5*i,600-4*i,1000,500);
            cat.Advance(25);
            Check(cat.pos==500+5*i && cat.ground==600-4*i,"Follow paused window");
        }
        // Small foreground windows cannot support a cat, but still obscure its floor.
        desk.overlays.Add(new Surface(new IntPtr(10),new Rectangle(450,505,30,30)));
        desk.overlays.Add(new Surface(new IntPtr(11),new Rectangle(850,480,50,70)));
        cat.Advance(25);
        Check(cat.pos==600 && cat.platform.Left==480 && cat.platform.Right==850,"Split without drift");
        desk.windows[0] = new Rectangle(310,520,800,500);
        cat.Advance(25);
        Check(cat.pos==610 && cat.platform.Left==480,"Use full frame as origin");
        cat.Pause(false);
        cat.Advance(25);
        Check(cat.pos>610 && cat.pos<615,"Walk on moving window");
        desk.overlays.Clear();
        cat.Begin(Activity.Nap);
        double previous = cat.pos;
        desk.windows[0] = new Rectangle(360,510,800,500);
        cat.Advance(25);
        Check(cat.state==Activity.Nap && cat.pos==previous+50 && cat.ground==510,"Carry sleeping cat");
        desk.overlays.Add(new Surface(new IntPtr(12),new Rectangle(690,490,18,40)));
        cat.Advance(25);
        Check(cat.state==Activity.Fall && cat.platform.IsEmpty,"Occluded feet");
        desk.overlays.Clear();
        desk.windows.Clear();
        for (int i=0;i<50;i++) cat.Advance(25);
        Check(cat.ground==desk.area.Bottom,"No phantom ledge");

        var back = new Surface(new IntPtr(20),new Rectangle(100,600,800,500));
        var front = new Surface(new IntPtr(21),back.Frame);
        var stack = new List<Surface>{front,back};
        var edges = Surface.Visible(stack,desk.area,100,100);
        Check(edges.Count==1 && edges[0].Id==front.Id,"Respect z-order");
        stack.Reverse();
        Check(Surface.Visible(stack,desk.area,100,100)[0].Id==back.Id,"Reordered windows");
        stack.Insert(0,new Surface(new IntPtr(22),desk.area));
        Check(Surface.Visible(stack,desk.area,100,100).Count==0,"Maximized foreground");
    }

    static void Physics() {
        var desk = new TestDesktop();
        var cat = new CatModel(desk,desk.area,3);
        cat.explore = false;
        cat.Advance(25);
        double initial = cat.motion.Speed;
        cat.Advance(25);
        Check(initial > 0 && initial < cat.motion.Speed,"Acceleration");
        double stop = cat.pos+250;
        bool braking = false;
        for (int i=0;i<80;i++) {
            double previous = cat.motion.Speed;
            cat.motion.MoveTowards(stop,55,.025);
            if (cat.motion.Speed>0 && cat.motion.Speed<previous) braking=true;
            Check(cat.pos<=stop,"Overshoot");
        }
        Check(braking && cat.pos==stop && cat.motion.Speed==0,"Braking");

        cat.Drag(new Point(500,100),desk.area);
        desk.windows.Add(new Rectangle(250,1050,800,300));
        desk.windows.Add(new Rectangle(300,700,500,200));
        cat.motion.Fall();
        cat.Advance(100);
        int y = cat.ground;
        cat.Advance(100);
        Check(y>200 && cat.ground-y>y-200,"Gravity");
        for (int i=0;i<10;i++) cat.Advance(100);
        Check(cat.ground==700 && cat.platform.Frame==desk.windows[1],"First ledge below");
        desk.windows.RemoveAt(1);
        for(int i=0;i<12;i++) cat.Advance(100);
        Check(cat.ground==1050,"Fall to lower window");

        desk.windows.Add(new Rectangle(800,900,300,300));
        cat.motion.Explore(false);
        for(int i=0;i<60 && cat.state!=Activity.Prepare;i++) cat.Advance(100);
        Check(cat.state==Activity.Prepare,"Crouch");
        for(int i=0;i<5;i++) cat.Advance(100);
        Check(cat.state==Activity.Jump && cat.ground<1050,"Takeoff");
        desk.windows.Clear();
        for(int i=0;i<22;i++) cat.Advance(100);
        Check(cat.ground==desk.area.Bottom && cat.platform.IsEmpty,"Target closed during jump");

        foreach (int scale in new[]{3,5,8}) {
            cat.ResizeCat(scale);
            cat.motion.Leap(cat.pos,cat.ground,Surface.Empty);
            for(int i=0;i<60;i++) {
                cat.Advance(25);
                Check(desk.area.Contains(cat.Bounds),"Jump bounds");
            }
            Check(!cat.motion.Busy && cat.ground==desk.area.Bottom,"Scaled landing");
        }
    }

    internal static void Run() {
        Routes();
        MovingWindows();
        Physics();
        var desk = new TestDesktop();
        var first = new CatModel(desk,desk.area,1);
        var other = new CatModel(desk,desk.area,2);
        other.Pause(true);
        other.ResizeCat(3);
        Rectangle original = other.Bounds;
        first.motion.Edge();
        for(int i=0;i<800 && first.state!=Activity.Prepare;i++) {
            first.Advance(25);
            other.Advance(25);
            Check(desk.area.Contains(first.Bounds),"Screen bounds");
        }
        Check(first.Bounds.Right==3392 && first.ground==130,"Vertical taskbar");
        for(int i=0;i<80;i++) first.Advance(25);
        Check(first.ground==1440,"Landing");

        desk.windows.Add(new Rectangle(300,420,650,400));
        first.motion.Explore(false);
        Check(!first.motion.Busy,"Reject impossible jump");
        desk.windows.Add(new Rectangle(2700,1200,450,200));
        first.motion.Explore(false);
        for(int i=0;i<80;i++) first.Advance(25);
        for(int i=0;i<100 && first.motion.Busy;i++) first.Advance(25);
        Check(first.ground==1200 && first.platform.Frame==desk.windows[1],"Platform");
        desk.windows.Clear();
        for(int i=0;i<120;i++) first.Advance(25);
        Check(first.ground==1440 && first.platform.IsEmpty,"Lost platform");

        first.explore=false;
        foreach(Toy kind in new[]{Toy.Food,Toy.Yarn,Toy.Laser}) {
            desk.Pointer=new Point(first.Bounds.Left+first.Width/2,1420);
            first.game.Play(kind);
            first.Advance(25);
            Check(first.game.toy==kind,"Start toy");
            for(int i=0;i<80;i++) first.Advance(25);
            if(kind==Toy.Food) Check(first.game.toy==Toy.None,"Eat");
            if(kind==Toy.Yarn) Check(first.game.ty<1420,"Bounce");
            if(kind==Toy.Laser) Check(first.game.toy==Toy.Laser,"Laser");
            first.ResetPlay();
            Check(first.game.toy==Toy.None,"Clear");
        }
        Check(other.Bounds==original && other.paused && other.explore && other.message==null
            && other.game.toy==Toy.None && other.state==Activity.Sit,"Independent cats");
        first.game.Play(Toy.Laser);
        other.game.Play(Toy.Food);
        other.ResetPlay();
        Check(first.game.toy==Toy.Laser && other.game.toy==Toy.None,"Independent toys");

        using(var window=new CatWindow(first))
        using(var bmp=new Bitmap(first.Width,first.Height)) {
            foreach(Activity activity in Enum.GetValues(typeof(Activity))) {
                first.Begin(activity);
                window.DrawToBitmap(bmp,window.ClientRectangle);
                bool visible=false;
                for(int x=0;x<bmp.Width;x++) for(int y=0;y<bmp.Height;y++)
                    visible |= bmp.GetPixel(x,y).ToArgb()!=Color.Magenta.ToArgb();
                Check(visible,"Sprite "+activity);
            }
        }
        using (var session = new CatSession()) {
            var second = session.AddCat();
            second.Tick(25);
            second.Close();
            Check(System.Windows.Forms.Application.OpenForms.Count == 1, "Close one cat");
            new Desktop().Windows();
        }
        Check(System.Windows.Forms.Application.OpenForms.Count == 0, "Session cleanup");
    }
}
