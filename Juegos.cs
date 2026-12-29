using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;

class FloatLayer : Form {
    public Action<Graphics> draw;
    public FloatLayer() {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = DoubleBuffered = true;
        BackColor = TransparencyKey = Color.Magenta;
    }
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override CreateParams CreateParams {
        get { var p = base.CreateParams; p.ExStyle |= 0x08080020; return p; }
    }
    protected override void OnPaint(PaintEventArgs e) { draw(e.Graphics); }
    public void At(int x, int y) {
        Location = new Point(x,y);
        if (!Visible) Show();
        Invalidate();
    }
}

partial class Cat {
    enum Toy { None, Laser, Yarn, Food }
    Toy toy;
    readonly FloatLayer item = new FloatLayer(), bubble = new FloatLayer();
    string message;
    long until, release, nextExplore = 15000;
    double tx, ty, vx, vy;
    int hits;
    bool following, explore = true;
    Rectangle platform;
    double fromX, fromY, goalX, goalY, feet;
    bool approaching;
    int wall;
    static int Limit(double v,int low,int high) {
        return Math.Max(low,Math.Min(high,(int)Math.Round(v)));
    }
    void Setup() {
        item.Size = new Size(40,40);
        item.draw = DrawItem;
        bubble.Size = new Size(144,42);
        bubble.draw = delegate(Graphics g) {
            g.FillRectangle(Brushes.MidnightBlue,2,2,140,32);
            g.FillRectangle(Brushes.Ivory,4,4,136,28);
            g.FillPolygon(Brushes.MidnightBlue,new[]{new Point(63,33),new Point(81,33),new Point(72,42)});
            TextRenderer.DrawText(g,message,SystemFonts.MessageBoxFont,new Rectangle(4,4,136,28),
                Color.MidnightBlue,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        };
        menu.Items.Add("Láser (15 s)",null,delegate{ Play(Toy.Laser); });
        menu.Items.Add("Soltar ovillo en 2 s",null,delegate{ Play(Toy.Yarn); });
        menu.Items.Add("Dejar comida en 2 s",null,delegate{ Play(Toy.Food); });
        menu.Items.Add("Terminar juego",null,delegate{ ResetPlay(); Begin(Activity.Sit); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Saltar a otra ventana",null,delegate{ Explore(false); });
        menu.Items.Add("Trepar por una ventana",null,delegate{ Explore(true); });
        menu.Items.Add("Trepar por el escritorio",null,delegate{ Edge(); });
        menu.Items.Add("Saltar al suelo",null,delegate{ Down(); });
        var auto = new ToolStripMenuItem("Explorar automáticamente"){Checked=true,CheckOnClick=true};
        auto.CheckedChanged += delegate{explore=auto.Checked;};
        menu.Items.Add(auto);
        menu.Items.Add(new ToolStripSeparator());
        FormClosed += delegate { timer.Stop(); item.Dispose(); bubble.Dispose(); sheet.Dispose(); };
    }
    void Say(string s) {
        message=s;
        until=clock.ElapsedMilliseconds+2400;
        UpdateBubble();
    }
    void UpdateBubble() {
        if (clock.ElapsedMilliseconds>=until) { bubble.Hide(); return; }
        int y=ground-scale*15-44;
        bubble.At(Limit(Left+Width/2-72,area.Left,area.Right-144),y<area.Top ? ground : y);
    }
    void DrawItem(Graphics g) {
        if(toy==Toy.Laser) {
            g.FillEllipse(Brushes.Crimson,13,13,14,14);
            g.FillEllipse(Brushes.Red,15,15,10,10);
            g.FillEllipse(Brushes.White,18,18,4,4);
        } else if(toy==Toy.Yarn) {
            g.FillEllipse(Brushes.Indigo,3,6,34,34);
            g.FillEllipse(Brushes.MediumPurple,5,8,30,30);
            g.TranslateTransform(20,23); g.RotateTransform((float)(tx*3));
            for(int i=-8;i<=8;i+=4) g.DrawEllipse(Pens.Lavender,i-5,-11,10,22);
            g.DrawLine(Pens.Indigo,-13,-3,13,4);
        } else {
            for(int i=0;i<5;i++) g.FillEllipse(Brushes.SaddleBrown,4+6*i,16-i%2*5,9,10);
            g.FillRectangle(Brushes.Teal,2,22,36,5);
            g.FillRectangle(Brushes.Turquoise,5,27,30,11);
            g.FillRectangle(Brushes.Teal,4,38,32,2);
            g.FillEllipse(Brushes.White,17,29,6,6);
        }
    }
    void ResetPlay() {
        item.Hide(); toy=Toy.None; following=false; approaching=false;
        nextExplore=clock.ElapsedMilliseconds+random.Next(18000,33000);
    }
    void Play(Toy kind) {
        ResetPlay(); ResumeWalk();
        toy=kind; hits=0; vx=vy=0;
        release=clock.ElapsedMilliseconds+(kind==Toy.Laser ? 0 : 2000);
        following=true;
        Begin(Activity.Sit);
        Say(kind==Toy.Laser ? "¡A cazar!" : "Mueve el cursor…");
    }
    void Chase(long now,double dt) {
        if (following) {
            Point p=Cursor.Position;
            tx=Limit(p.X,area.Left+20,area.Right-20);
            ty=Limit(p.Y,area.Top+20,area.Bottom-20);
            if(toy!=Toy.Laser && now>=release) following=false;
        } else {
            vy+=1450*dt; ty+=vy*dt; tx+=vx*dt;
            if(tx<area.Left+20 || tx>area.Right-20) {
                vx*=-0.8; tx=Limit(tx,area.Left+20,area.Right-20);
            }
            if(ty>=area.Bottom-20) {
                ty=area.Bottom-20;
                vy=toy==Toy.Yarn && vy>90 ? -vy*0.44 : 0;
                vx*=Math.Exp(-2*dt);
            }
        }
        item.At((int)tx-20,(int)ty-20);
        if(state==Activity.Jump || state==Activity.Prepare) return;
        if(now-release> (toy==Toy.Laser ? 15000 : 45000)) {
            ResetPlay(); Begin(Activity.Sit); Say("¿Ya se acabó? :("); return;
        }
        if(toy!=Toy.Laser && following) return;
        if(ground!=area.Bottom) { Leap(pos,area.Bottom,Rectangle.Empty); return; }
        double dx=tx-pos-Width/2;
        if(Math.Abs(dx)>scale*6) {
            direction=Math.Sign(dx);
            if(state!=Activity.Walk) Begin(Activity.Walk);
            pos+=direction*Math.Min(Math.Abs(dx),dt*scale*95);
            Place();
        } else if(toy==Toy.Laser) {
            if(now-started>420 || state==Activity.Walk) {
                Leap(tx-Width/2,ground,Rectangle.Empty);
                Say(ground-ty>scale*50 ? "¡Demasiado alto!" : "¡Miau! ♥");
            }
        } else if(ty>=area.Bottom-25) {
            if(toy==Toy.Yarn && hits++<4) {
                vx=tx>area.Left+area.Width/2 ? -620 : 620;
                vy=-520; Say("¡Otra vez!");
                Begin(Activity.Sit);
            } else {
                Say(toy==Toy.Food ? "¡Ñam! ♥" : "¡Qué felicidad!");
                ResetPlay(); Begin(Activity.Sit);
            }
        }
    }
}
