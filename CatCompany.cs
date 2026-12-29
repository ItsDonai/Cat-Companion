using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Diagnostics;

partial class Cat : Form {
    enum Activity { Walk, Sit, Nap, Jump, Prepare, Climb }
    readonly Random random = new Random();
    readonly Timer timer = new Timer { Interval = 25 };
    readonly Stopwatch clock = Stopwatch.StartNew();
    readonly Bitmap sheet;
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    Activity state;
    int scale = 5, direction = 1, duration, ground;
    long started, last;
    double pos;
    Point grab, origin;
    bool dragging, moved, paused;
    Rectangle area;

    protected override bool ShowWithoutActivation { get { return true; } }

    Cat() {
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("cat.png"))
        using (var source = new Bitmap(stream)) sheet = new Bitmap(source);
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = DoubleBuffered = true;
        BackColor = TransparencyKey = Color.Magenta;
        Text = "CatCompany";
        area = Screen.PrimaryScreen.WorkingArea;
        pos = area.Left + area.Width / 3;
        ground = area.Bottom;
        ResizeCat(scale);
        Begin(Activity.Walk);
        Setup();
        menu.Items.Add("Saltar", null, delegate { ResetPlay(); Leap(pos,ground,platform); });
        pause = new ToolStripMenuItem("Pausar paseo") { CheckOnClick = true };
        pause.CheckedChanged += delegate {
            ResetPlay(); paused = pause.Checked;
            Begin(paused ? Activity.Sit : Activity.Walk);
        };
        menu.Items.Add(pause);
        var sizes = new ToolStripMenuItem("Tama\u00f1o");
        foreach (int size in new [] {3,5,8}) {
            int value = size;
            sizes.DropDownItems.Add(size + "x", null, delegate { ResizeCat(value); });
        }
        menu.Items.Add(sizes);
        menu.Items.Add("Salir", null, delegate { Close(); });
        ContextMenuStrip = menu;
        timer.Tick += delegate { Advance(); };
        timer.Start();
    }

    void ResizeCat(int size) {
        ResetPlay(); Begin(Activity.Sit); scale = size;
        ClientSize = new Size(20*scale, 20*scale);
        Place();
        Invalidate();
    }

    void Place() {
        pos = Math.Max(area.Left, Math.Min(area.Right - Width, pos));
        ground = Math.Max(area.Top + Height, Math.Min(area.Bottom, ground));
        Location = new Point((int)Math.Round(pos), ground - Height);
    }

    void Begin(Activity next) {
        state = next;
        started = clock.ElapsedMilliseconds;
        switch (state) {
            case Activity.Walk: duration = random.Next(4000,11000); break;
            case Activity.Nap: duration = random.Next(6000,12000); break;
            case Activity.Jump: duration = 630; break;
            default: duration = random.Next(2000,5000); break;
        }
        Invalidate();
    }

    ToolStripMenuItem pause;
    void ResumeWalk() { pause.Checked=false; }
    long check;
    void Advance() {
        long now=clock.ElapsedMilliseconds;
        double dt=Math.Min(now-last,100)/1000.0;
        last=now;
        UpdateBubble();
        if (dragging || menu.Visible) return;
        if(now>check) {
            check=now+850;
            Rectangle work=Screen.FromRectangle(Bounds).WorkingArea;
            if(work!=area) {
                area=work; ResetPlay(); platform=Rectangle.Empty; ground=area.Bottom;
                Place(); Begin(Activity.Sit);
            }
            if(!platform.IsEmpty && !approaching && (state==Activity.Sit || state==Activity.Walk || state==Activity.Nap)
               && !Surfaces().Contains(platform)) Leap(pos,area.Bottom,Rectangle.Empty);
        }
        if(toy!=Toy.None) Chase(now,dt);
        if(approaching || state==Activity.Prepare || state==Activity.Jump || state==Activity.Climb)
            Travel(dt,now-started);
        else if(toy==Toy.None && !paused) {
            if(explore && now>=nextExplore) {
                if(ground!=area.Bottom && random.Next(2)==0) Down();
                else if(random.Next(3)==0) Edge();
                else Explore(random.Next(2)==0);
            } else if(now-started>=duration) {
                if(state==Activity.Walk) Begin(random.Next(3)==0 ? Activity.Nap : Activity.Sit);
                else {
                    if(random.Next(2)==0) direction*=-1;
                    Begin(Activity.Walk);
                }
            } else if(state==Activity.Walk) {
                int min=platform.IsEmpty ? area.Left : platform.Left;
                int max=(platform.IsEmpty ? area.Right : platform.Right)-Width;
                pos+=direction*scale*17*dt;
                if(pos<=min || pos>=max) direction*=-1;
                pos=Math.Max(min,Math.Min(max,pos));
                Place();
            }
        }
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e) {
        int elapsed = (int)((clock.ElapsedMilliseconds-started) % 1000000);
        int row, frame;
        switch (state) {
            case Activity.Climb:
            case Activity.Walk: row=4; frame=elapsed/(toy==Toy.None && !approaching ? 100 : 60)%8; break;
            case Activity.Nap: row=6; frame=elapsed/350%4; break;
            case Activity.Prepare: row=9; frame=Math.Min(3,elapsed/80); break;
            case Activity.Jump: row=8; frame=1+Math.Min(5,elapsed*6/duration); break;
            default: row=0; frame=elapsed/260%4; break;
        }
        var g=e.Graphics;
        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
        if (direction < 0) { g.TranslateTransform(Width,0); g.ScaleTransform(-1,1); }
        if(state==Activity.Climb) { g.TranslateTransform(0,Height); g.RotateTransform(-90); }
        g.DrawImage(sheet,ClientRectangle,frame*32+6,row*32+12,20,20,GraphicsUnit.Pixel);
    }

    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        grab = e.Location;
        origin = Cursor.Position;
        dragging = Capture = true;
        moved = false;
    }

    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        if (!dragging) return;
        Point p = Cursor.Position;
        moved |= Math.Abs(p.X-origin.X)+Math.Abs(p.Y-origin.Y)>4;
        if (!moved) return;
        if(toy!=Toy.None || state!=Activity.Sit || approaching) { ResetPlay(); Begin(Activity.Sit); }
        platform=Rectangle.Empty;
        area = Screen.FromPoint(p).WorkingArea;
        pos = p.X-grab.X;
        ground = p.Y-grab.Y+Height;
        Place();
    }

    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !dragging) return;
        dragging = Capture = false;
        if (!moved) {
            ResetPlay();
            Say(state==Activity.Nap ? "¡Estaba durmiendo!" : "¡Qué felicidad! ♥");
            Leap(pos,ground,platform);
        } else if(!paused) Leap(pos,area.Bottom,Rectangle.Empty);
    }

    void TestMovement() {
        area=new Rectangle(0,0,3392,1440);
        ground=area.Bottom;
        pos=100;
        Place();
        Approach(area.Right-Width,150,Rectangle.Empty,1);
        for(int n=0;n<800 && state!=Activity.Prepare;n++) {
            Travel(.025,0);
            if(!area.Contains(Bounds)) throw new Exception("Out of bounds");
        }
        if(ground!=150 || Right!=area.Right) throw new Exception("Climb");
        Travel(.025,350);
        Travel(.025,duration);
        if(ground!=area.Bottom) throw new Exception("Landing");
        var ledge=new Rectangle(300,420,650,400);
        Leap(500,ledge.Top,ledge);
        Travel(.025,350);
        Travel(.025,duration);
        if(ground!=420 || Left!=500) throw new Exception("Window");
        ground=area.Bottom;
        Place();
        foreach(Toy kind in new[]{Toy.Food,Toy.Yarn,Toy.Laser}) {
            Play(kind);
            Chase(release,.025);
            if(!item.Visible) throw new Exception("Missing toy");
            if(kind!=Toy.Laser) {
                tx=pos+Width/2; ty=area.Bottom-20;
                Chase(release+25,.025);
                if(kind==Toy.Food && toy!=Toy.None) throw new Exception("Food");
                if(kind==Toy.Yarn && vy>=0) throw new Exception("Bounce");
            }
            ResetPlay();
            if(item.Visible) throw new Exception("Cleanup");
        }
        Surfaces();
    }

    [STAThread]
    static void Main(string[] args) {
        Application.EnableVisualStyles();
        using (var cat = new Cat()) {
            if (Array.IndexOf(args,"--test") >= 0) {
                foreach (Activity activity in Enum.GetValues(typeof(Activity))) {
                    cat.Begin(activity);
                    cat.Invalidate();
                    using (var bmp = new Bitmap(cat.Width,cat.Height)) {
                        cat.DrawToBitmap(bmp,cat.ClientRectangle);
                        bool visible=false;
                        for(int x=0;x<bmp.Width;x++) for(int y=0;y<bmp.Height;y++)
                            visible |= bmp.GetPixel(x,y).ToArgb()!=Color.Magenta.ToArgb();
                        if (!visible) throw new Exception("Empty sprite");
                    }
                }
                cat.TestMovement();
                return;
            }
            Application.Run(cat);
        }
    }
}
