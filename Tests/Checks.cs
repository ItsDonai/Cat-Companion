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
        public List<Rectangle> Surfaces(Rectangle r,int width,int height) {
            return new List<Rectangle>(windows);
        }
    }

    static void Check(bool ok, string name) {
        if (!ok) throw new InvalidOperationException(name);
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
        Check(cat.ground==700 && cat.platform==desk.windows[1],"First ledge below");
        desk.windows.RemoveAt(1);
        for(int i=0;i<12;i++) cat.Advance(100);
        Check(cat.ground==1050,"Fall to lower window");

        desk.windows.Add(new Rectangle(800,900,300,300));
        cat.motion.Explore(false);
        Check(cat.state==Activity.Prepare,"Crouch");
        for(int i=0;i<5;i++) cat.Advance(100);
        Check(cat.state==Activity.Jump && cat.ground<1050,"Takeoff");
        desk.windows.Clear();
        for(int i=0;i<22;i++) cat.Advance(100);
        Check(cat.ground==desk.area.Bottom && cat.platform.IsEmpty,"Target closed during jump");

        foreach (int scale in new[]{3,5,8}) {
            cat.ResizeCat(scale);
            cat.motion.Leap(cat.pos,cat.ground,Rectangle.Empty);
            for(int i=0;i<60;i++) {
                cat.Advance(25);
                Check(desk.area.Contains(cat.Bounds),"Jump bounds");
            }
            Check(!cat.motion.Busy && cat.ground==desk.area.Bottom,"Scaled landing");
        }
    }

    internal static void Run() {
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
        Check(first.ground==1200 && first.platform==desk.windows[1],"Platform");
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
            new Desktop().Surfaces(desk.area,100,100);
        }
        Check(System.Windows.Forms.Application.OpenForms.Count == 0, "Session cleanup");
    }
}
