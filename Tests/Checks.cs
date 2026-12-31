using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;

static class Checks {
    sealed class TestDesktop : IDesktop {
        internal Rectangle area = new Rectangle(0,0,3392,1440);
        internal readonly List<Rectangle> windows = new List<Rectangle>();
        public Point Pointer { get; set; }
        internal Rectangle second;
        internal int dpi = 96;
        public int Dpi(Rectangle work) { return work==second ? 144 : dpi; }
        public Rectangle WorkArea(Rectangle r) { return second.Contains(new Point(r.Left+r.Width/2,r.Top+r.Height/2)) ? second : area; }
        public Rectangle MonitorBounds(Rectangle r) { return r==second ? new Rectangle(-1920,-300,1920,1080) : new Rectangle(0,0,3440,1440); }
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

    static CatModel Companion(TestDesktop desk,Personality kind,int x) {
        var cat=new CatModel(desk,desk.area,x);
        cat.SetProfile(new CatProfile("Gato",kind));
        cat.pos=x;
        cat.explore=false;
        cat.nextSocial=0;
        cat.Begin(Activity.Sit);
        return cat;
    }

    static void Social() {
        var desk=new TestDesktop();
        var left=Companion(desk,Personality.Rebel,600);
        var right=Companion(desk,Personality.Playful,900);
        var cats=new List<CatModel>{left,right};
        var group=new SocialGroup();
        Action tick=delegate {
            group.Tick(cats,25);
            foreach(var c in cats) c.Advance(25);
        };
        bool invitation=false, chase=false;
        for(int i=0;i<200;i++) {
            tick();
            if(left.social==null) break;
            Check(left.social==right.social,"Mutual encounter");
            invitation |= left.social.Label=="Invitando a jugar";
            chase |= left.social.Label=="Persiguiendo";
        }
        Check(invitation && chase && left.social==null && right.social==null,"Brief pursuit");
        Check(left.habits.fun>65 && right.habits.affection>75,"Social rewards");
        for(int i=0;i<24;i++) tick();
        Check(left.social==null,"Respect cooldown");

        left=Companion(desk,Personality.Shy,600);
        right=Companion(desk,Personality.Rebel,750);
        cats=new List<CatModel>{left,right};
        group=new SocialGroup();
        tick();
        Check(left.social!=null,"Shy meeting");
        for(int i=0;i<60 && left.social!=null;i++) tick();
        Check(left.pos<540 && right.pos>=750 && left.social==null,"No pursuit of shy cat");

        left=Companion(desk,Personality.Calm,600);
        right=Companion(desk,Personality.Calm,720);
        cats=new List<CatModel>{left,right};
        group=new SocialGroup();
        tick(); tick();
        Check(left.social.Label=="Saludando","Quiet greeting");
        left.Pause(true);
        tick();
        Check(right.social==null && left.paused,"Pause interrupts");
        left.Pause(false);
        left.nextSocial=right.nextSocial=0;
        left.until=right.until=0;
        right.Begin(Activity.Nap);
        group.Tick(cats,500);
        Check(left.social==null && right.state==Activity.Nap,"Respect sleep");
        right.Begin(Activity.Sit);
        group.Tick(cats,500);
        Check(left.social!=null,"Resume encounters");
        cats.Remove(right);
        tick();
        Check(left.social==null && right.social==null,"Hidden or removed partner");
        cats.Add(right);
        left.nextSocial=right.nextSocial=0;
        right.ground-=200;
        group.Tick(cats,500);
        Check(left.social==null,"Separate floors");

        left=Companion(desk,Personality.Shy,600);
        right=Companion(desk,Personality.Playful,650);
        cats=new List<CatModel>{left,right};
        group=new SocialGroup();
        desk.Pointer=new Point(650,1420);
        left.game.Play(Toy.Food);
        for(int i=0;i<81;i++) tick();
        desk.Pointer=Point.Empty;
        tick();
        Check(left.social==null && left.dishOccupied && left.game.toy==Toy.Food,"No interruption at food");
        right.pos=1200;
        tick();
        Check(left.game.toy==Toy.None,"Quiet meal");
    }

    static void Needs() {
        var desk=new TestDesktop();
        var cat=new CatModel(desk,desk.area,31);
        var h=cat.habits;
        cat.explore=false;
        h.affection=10;
        h.stress=30;
        h.Pet();
        Check(h.affection==28 && h.stress==14,"Petting comfort");
        h.Pet();
        Check(h.affection==28,"Petting cooldown");
        for(int i=0;i<5;i++) h.Disturb(false);
        cat.Advance(25);
        Check(cat.state==Activity.Nap,"Recover from repeated dragging");
        double peak=h.stress;
        for(int i=0;i<30;i++) cat.Advance(100);
        Check(h.stress<peak,"Stress recovery");
        cat.Pause(true);
        double energy=h.energy, warmth=h.warmth;
        h.climate=Climate.Cold;
        for(int i=0;i<20;i++) cat.Advance(100);
        Check(h.energy==energy && h.warmth==warmth,"Paused meters");

        foreach(Climate climate in new[]{Climate.Cold,Climate.Warm}) {
            cat=new CatModel(desk,desk.area,32);
            cat.explore=false;
            h=cat.habits;
            h.climate=climate;
            cat.duration=30000;
            for(int i=0;i<200 && cat.state!=Activity.Nap;i++) cat.Advance(100);
            Check(cat.state==Activity.Nap && h.Temperature==(climate==Climate.Cold ? "Frío" : "Calor"),"Thermal response");
            double delta=Math.Abs(h.warmth-50);
            for(int i=0;i<40;i++) cat.Advance(100);
            Check(Math.Abs(h.warmth-50)<delta,"Thermal recovery");
        }

        cat=new CatModel(desk,desk.area,33);
        cat.explore=false;
        h=cat.habits;
        h.curiosity=90;
        h.fun=5;
        cat.Advance(25);
        Check(h.curiosity<60 && !cat.motion.Busy && cat.state==Activity.Walk,"Explore disabled");
        double before=h.Boredom;
        cat.game.Play(Toy.Laser);
        for(int i=0;i<30;i++) cat.Advance(100);
        Check(h.Boredom<before && h.fun+h.Boredom==100,"Play reduces boredom");
        cat.ResetPlay();
        cat.Begin(Activity.Sit);
        cat.explore=true;
        h.curiosity=100;
        h.fun=60;
        cat.nextExplore=cat.Time+60000;
        for(int i=0;i<200 && h.curiosity>90;i++) cat.Advance(100);
        Check(h.curiosity<90,"Curiosity prompts exploration");
        var other=new CatModel(desk,desk.area,34);
        Check(other.habits.fun==65 && other.habits.stress==0,"Independent needs");
    }

    static void Profiles() {
        string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".txt");
        var store=new ProfileStore(path);
        try {
            Check(store.Load().Kind==Personality.Calm,"First launch");
            foreach (Personality kind in Enum.GetValues(typeof(Personality))) {
                store.Save(new CatProfile("  Ñandú  ",kind));
                var loaded=new ProfileStore(path).Load();
                Check(loaded.Name=="Ñandú" && loaded.Kind==kind,"Reload profile");
                using (var dialog=new ProfileDialog(loaded,store.Save))
                    Check(dialog.AcceptButton!=null,"Profile editor");
            }
            System.IO.File.WriteAllText(path,"invalid");
            Check(store.Load().Name=="Michi","Invalid profile fallback");
        } finally { System.IO.File.Delete(path); }

        var desk=new TestDesktop();
        var cat=new CatModel(desk,desk.area,13);
        cat.explore=false;
        cat.SetProfile(new CatProfile("Nube",Personality.Shy));
        for(int i=0;i<12;i++) cat.Advance(100);
        desk.Pointer=new Point(cat.Bounds.Right-5,1400);
        cat.Advance(25);
        Check(cat.habits.Retreating && cat.direction==-1,"Shy retreat");
        desk.Pointer=new Point(cat.Bounds.Left+cat.Width/2,1420);
        cat.habits.hunger=80;
        cat.game.Play(Toy.Food);
        for(int i=0;i<25;i++) cat.Advance(100);
        Check(cat.game.toy==Toy.Food,"Wait near dish");
        desk.Pointer=Point.Empty;
        cat.Advance(25);
        Check(cat.game.toy==Toy.None && cat.habits.hunger==0,"Eat when alone");

        cat.SetProfile(new CatProfile("Sol",Personality.Playful));
        for(int i=0;i<450;i++) cat.Advance(100);
        // A sleeping cat waits until it wakes before asking to play.
        for(int i=0;i<125 && cat.message!="¿Jugamos?";i++) cat.Advance(100);
        Check(cat.message=="¿Jugamos?","Play invitation");
        cat.SetProfile(new CatProfile("Chispa",Personality.Rebel));
        int refusals=0;
        for(int i=0;i<50;i++) {
            cat.game.Play(Toy.Laser);
            if(cat.game.toy==Toy.None) refusals++;
        }
        Check(refusals>0 && refusals<50,"Occasional refusal");
        cat.ResetPlay();
        cat.habits.energy=10;
        cat.Advance(25);
        Check(cat.state==Activity.Nap,"Rest when tired");
    }

    static void Climbing() {
        var desk = new TestDesktop();
        var cat = new CatModel(desk,desk.area,10);
        cat.explore = false;
        desk.windows.Add(new Rectangle(1300,400,500,300));
        cat.motion.Explore(true);
        Check(!cat.motion.Busy,"Reject inaccessible lower corner");
        desk.windows[0] = new Rectangle(1300,400,500,850);
        desk.overlays.Add(new Surface(new IntPtr(9),new Rectangle(1250,720,80,180)));
        cat.motion.Explore(true);
        bool grip = false;
        for (int i=0;i<300 && cat.state!=Activity.Climb;i++) {
            cat.Advance(25);
            if (cat.state==Activity.Grip) grip=true;
        }
        Check(grip && cat.state==Activity.Climb && cat.ground==1250,"Grip lower corner");
        Check(cat.pos==1800 && cat.direction==-1,"Choose unblocked right side");
        desk.windows[0] = new Rectangle(1350,350,500,850);
        cat.Advance(25);
        Check(cat.pos==1850 && cat.ground<=1200,"Moving side");
        desk.overlays.Add(new Surface(new IntPtr(10),new Rectangle(1800,600,150,200)));
        cat.Advance(25);
        Check(cat.state==Activity.Fall,"Obstructed climb");
        for(int i=0;i<60;i++) cat.Advance(25);
        Check(cat.ground==1440,"Safe release");
    }

    static void Displays() {
        var desk = new TestDesktop();
        desk.second = new Rectangle(-1848,-300,1848,1080);
        var cat = new CatModel(desk,desk.area,11);
        cat.explore = false;
        cat.Drag(new Point(-1700,-250),desk.second);
        Check(cat.scale==8 && desk.second.Contains(cat.Bounds),"150 percent DPI and negative origin");
        cat.motion.Edge();
        for(int i=0;i<400 && !(cat.state==Activity.Prepare && cat.ground<0 && cat.pos==-1848);i++) {
            cat.Advance(25);
            Check(desk.second.Contains(cat.Bounds),"Keep left taskbar clear");
        }
        Check(cat.state==Activity.Prepare && cat.pos==-1848 && cat.direction==1,"Left taskbar climb");
        cat.Drag(new Point(800,400),desk.area);
        Check(cat.scale==5,"Back to 100 percent");
        cat.Pause(true);
        foreach (int dpi in new[]{120,144,192,96}) {
            desk.dpi = dpi;
            for (int i=0;i<12;i++) cat.Advance(25);
            Check(cat.scale==(5*dpi+48)/96 && desk.area.Contains(cat.Bounds),"Runtime DPI change");
        }
        desk.windows.Add(new Rectangle(600,700,800,600));
        cat.motion.Fall();
        for(int i=0;i<50;i++) cat.Advance(25);
        for(int i=1;i<=100;i++) {
            desk.windows[0]=new Rectangle(600-22*i,700-5*i,800,500);
            cat.Advance(25);
            Check(!cat.platform.IsEmpty && cat.area.Contains(cat.Bounds),"Cross monitor seam");
        }
        Check(cat.pos==-1400 && cat.ground==200 && cat.scale==8 && cat.area==desk.second,"Window changes monitor");
        desk.second=Rectangle.Empty;
        desk.windows.Clear();
        for(int i=0;i<20;i++) cat.Advance(25);
        Check(desk.area.Contains(cat.Bounds) && cat.scale==5,"Monitor unplugged");
        foreach (var work in new[]{new Rectangle(0,60,3440,1380), new Rectangle(0,0,3440,1380)}) {
            desk.area=work;
            cat=new CatModel(desk,work,8);
            cat.motion.Edge();
            for(int i=0;i<700;i++) {
                cat.Advance(25);
                Check(work.Contains(cat.Bounds),"Horizontal taskbar");
            }
        }
    }

    static void Routes() {
        var desk = new TestDesktop();
        var cat = new CatModel(desk,desk.area,5);
        cat.explore = false;
        desk.windows.Add(new Rectangle(1100,1200,300,180));
        desk.windows.Add(new Rectangle(1500,950,300,180));
        desk.windows.Add(new Rectangle(1900,700,300,520));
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
        desk.windows.Add(new Rectangle(1300,500,400,740));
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
        Social();
        Needs();
        Profiles();
        Climbing();
        Displays();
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
        CheckSession();
    }

    static void CheckSession() {
        string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".txt");
        var store=new ProfileStore(path);
        try {
            store.Save(new CatProfile("Nube",Personality.Shy));
            using(var session=new CatSession(store,false)) {
                var first=session.windows[0];
                Check(first.cat.profile.Name=="Nube","Import old profile");
                session.Change(null,new CatProfile("Sol",Personality.Playful));
                var second=session.windows[1];
                Check(!first.Bounds.IntersectsWith(second.Bounds),"Separate initial positions");
                session.PauseAll(true);
                Check(first.cat.paused && second.cat.paused,"Pause all");
                session.PauseAll(false);
                session.ShowAll(false);
                session.OpenPanel();
                var panel=(CatPanel)System.Windows.Forms.Application.OpenForms.Cast<System.Windows.Forms.Form>().First(f=>f is CatPanel);
                panel.SelectRow(1);
                Check(panel.Selected==second,"Select second cat");
                panel.Locate();
                Check(second.Visible && !first.Visible && !panel.Visible,"Locate hidden cat");
                session.OpenPanel();
                session.Change(second,new CatProfile("Luna",Personality.Rebel));
                panel.Close();
                Check(!panel.IsDisposed && second.Visible,"Close to tray");
                session.ShowAll(true);
                Check(first.Visible && second.Visible,"Show all");
                new Desktop().Windows();
            }
            using(var session=new CatSession(store,false)) {
                Check(session.windows.Count==2 && session.windows[1].cat.profile.Name=="Luna","Reload both");
                session.Change(session.windows[0],null);
                session.Change(session.windows[0],null);
                Check(store.LoadCats().Length==0 && store.Load().Name=="Nube","Empty roster and intact original");
                session.OpenPanel();
                session.Change(null,new CatProfile());
                Check(session.windows.Count==1,"Add after empty");
            }
            Check(System.Windows.Forms.Application.OpenForms.Count==0,"Session cleanup");
            foreach(Point point in new[]{new Point(-1920,0),new Point(-1,800),new Point(-900,-20)}) {
                var area=new Rectangle(-1850,-50,1850,1020);
                var size=new Size(850,690);
                Check(area.Contains(new Rectangle(CatPanel.PanelLocation(area,point,size),size)),"Panel bounds");
            }
        } finally {
            System.IO.File.Delete(path);
            System.IO.File.Delete(path+".cats");
        }
    }
}
