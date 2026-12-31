using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;

sealed class CatWindow : Form {
    internal readonly CatModel cat;
    internal Bitmap Sheet { get { return sheet; } }
    readonly ToolStripMenuItem edit = new ToolStripMenuItem();

    readonly Bitmap sheet;
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    Point grab, origin;
    int grabSize;
    bool dragging, moved;
    ToolStripMenuItem pause;
    readonly FloatLayer item = new FloatLayer(), bubble = new FloatLayer();

    protected override bool ShowWithoutActivation { get { return true; } }

    internal CatWindow(CatModel cat, CatSession session = null) {
        this.cat = cat;
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("cat.png"))
        using (var source = new Bitmap(stream)) sheet = new Bitmap(source);
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = DoubleBuffered = true;
        BackColor = TransparencyKey = Color.Magenta;
        Text = "CatCompany";
        Bounds = cat.Bounds;
        Setup();
        UpdateName();
        if (session!=null) {
            menu.Items.Add("Mis gatos…",null,delegate { session.OpenPanel(); });
            edit.Click += delegate { session.Edit(this,this); };
        }
        menu.Items.Add(edit);
        AddCareMenu();
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Láser (15 s)",null,delegate{ cat.game.Play(Toy.Laser); });
        menu.Items.Add("Soltar ovillo en 2 s",null,delegate{ cat.game.Play(Toy.Yarn); });
        menu.Items.Add("Dejar comida en 2 s",null,delegate{ cat.game.Play(Toy.Food); });
        menu.Items.Add("Terminar juego",null,delegate{ cat.ResetPlay(); cat.Begin(Activity.Sit); });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Subir a la ventana más alta",null,delegate{ cat.navigation.Start(true); });
        menu.Items.Add("Saltar a otra ventana",null,delegate{ cat.motion.Explore(false); });
        menu.Items.Add("Trepar por una ventana",null,delegate{ cat.motion.Explore(true); });
        menu.Items.Add("Trepar por el escritorio",null,delegate{ cat.motion.Edge(); });
        menu.Items.Add("Saltar al suelo",null,delegate{ cat.motion.Down(); });
        var auto = new ToolStripMenuItem("Explorar automáticamente"){Checked=true,CheckOnClick=true};
        auto.CheckedChanged += delegate{cat.explore=auto.Checked;};
        menu.Items.Add(auto);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Saltar", null, delegate { cat.ResetPlay(); cat.motion.Leap(cat.pos,cat.ground,cat.platform); });
        pause = new ToolStripMenuItem("Pausar paseo") { CheckOnClick = true };
        pause.CheckedChanged += delegate { cat.Pause(pause.Checked); };
        menu.Items.Add(pause);
        var sizes = new ToolStripMenuItem("Tama\u00f1o");
        foreach (int size in new [] {3,5,8}) {
            int value = size;
            sizes.DropDownItems.Add(size + "x", null, delegate { cat.ResizeCat(value); });
        }
        menu.Items.Add(sizes);
        menu.Items.Add("Ocultar este gato",null,delegate { Hide(); });
        if (session!=null) menu.Items.Add("Salir de CatCompany",null,delegate { session.ExitThread(); });
        ContextMenuStrip = menu;
    }

    internal void UpdateName() {
        Text = "CatCompany · " + cat.profile.Name;
        edit.Text = "Perfil de " + cat.profile.Name.Replace("&","&&") + " · " +
            CatProfile.Labels[(int)cat.profile.Kind] + "…";
    }

    protected override void OnVisibleChanged(EventArgs e) {
        base.OnVisibleChanged(e);
        if (!Visible && !Disposing) { item.Hide(); bubble.Hide(); }
    }

    protected override void OnFormClosing(FormClosingEventArgs e) {
        if (e.CloseReason==CloseReason.UserClosing) {
            e.Cancel=true;
            Hide();
        }
        base.OnFormClosing(e);
    }

    void AddCareMenu() {
        var status = new ToolStripMenuItem("¿Cómo está?");
        status.DropDownOpening += delegate {
            var h=cat.habits;
            string[] rows={
                "Energía    "+Math.Round(h.energy)+" %",
                "Hambre    "+Math.Round(h.hunger)+" %",
                "Afecto    "+Math.Round(h.affection)+" %",
                "Diversión    "+Math.Round(h.fun)+" %",
                "Aburrimiento    "+Math.Round(h.Boredom)+" %",
                "Curiosidad    "+Math.Round(h.curiosity)+" %",
                "Estrés    "+Math.Round(h.stress)+" %",
                "Temperatura    "+h.Temperature
            };
            for(int i=0;i<rows.Length;i++) status.DropDownItems[i].Text=rows[i];
        };
        for(int i=0;i<8;i++) status.DropDownItems.Add(new ToolStripLabel("…"));
        menu.Items.Add(status);
        menu.Items.Add("Acariciar",null,delegate { cat.habits.Pet(); });
        var climate = new ToolStripMenuItem("Ambiente virtual");
        foreach(string label in new[]{"Frío","Templado","Cálido"}) {
            var choice=new ToolStripMenuItem(label);
            Climate value=(Climate)climate.DropDownItems.Count;
            choice.Checked=cat.habits.climate==value;
            choice.Click += delegate {
                cat.habits.climate=value;
                foreach(ToolStripMenuItem option in climate.DropDownItems) option.Checked=option==choice;
            };
            climate.DropDownItems.Add(choice);
        }
        menu.Items.Add(climate);
    }

    internal bool CanInteract { get { return Visible && Enabled && !dragging && !menu.Visible; } }
    internal void Tick(int milliseconds) {
        if (!Visible) return;
        if (CanInteract) cat.Advance(milliseconds);
        RefreshView();
    }
    protected override void Dispose(bool disposing) {
        if (disposing) {

            item.Dispose();
            bubble.Dispose();
            menu.Dispose();
            sheet.Dispose();
        }
        base.Dispose(disposing);
    }

    void RefreshView() {
        Bounds = cat.Bounds;
        pause.Checked = cat.paused;
        UpdateBubble();
        if (cat.game.toy == Toy.None) item.Hide();
        else item.At((int)cat.game.tx-20,(int)cat.game.ty-20);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e) {
        SpriteRenderer.Draw(e.Graphics, sheet, cat, ClientRectangle);
    }

    void Setup() {
        item.Size = new Size(40,40);
        item.draw = DrawItem;
        bubble.Size = new Size(144,42);
        bubble.draw = delegate(Graphics g) {
            g.FillRectangle(Brushes.MidnightBlue,2,2,140,32);
            g.FillRectangle(Brushes.Ivory,4,4,136,28);
            g.FillPolygon(Brushes.MidnightBlue,new[]{new Point(63,33),new Point(81,33),new Point(72,42)});
            TextRenderer.DrawText(g,cat.message,SystemFonts.MessageBoxFont,new Rectangle(4,4,136,28),
                Color.MidnightBlue,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
        };
    }
    void UpdateBubble() {
        if (cat.Time>=cat.until) { bubble.Hide(); return; }
        int y=cat.ground-cat.scale*15-44;
        bubble.At(cat.Limit(Left+Width/2-72,cat.area.Left,cat.area.Right-144),y<cat.area.Top ? cat.ground : y);
    }
    void DrawItem(Graphics g) {
        if(cat.game.toy==Toy.Laser) {
            g.FillEllipse(Brushes.Crimson,13,13,14,14);
            g.FillEllipse(Brushes.Red,15,15,10,10);
            g.FillEllipse(Brushes.White,18,18,4,4);
        } else if(cat.game.toy==Toy.Yarn) {
            g.FillEllipse(Brushes.Indigo,3,6,34,34);
            g.FillEllipse(Brushes.MediumPurple,5,8,30,30);
            g.TranslateTransform(20,23); g.RotateTransform((float)(cat.game.tx*3));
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
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        grab = e.Location;
        grabSize = cat.Width;
        origin = Cursor.Position;
        dragging = Capture = true;
        moved = false;
    }

    Point lastStroke;
    int stroke;
    long strokeTime;
    protected override void OnMouseEnter(EventArgs e) {
        base.OnMouseEnter(e);
        lastStroke=Cursor.Position;
        stroke=0;
    }
    protected override void OnMouseMove(MouseEventArgs e) {
        base.OnMouseMove(e);
        Point p = Cursor.Position;
        if (!dragging) {
            int distance=Math.Abs(p.X-lastStroke.X)+Math.Abs(p.Y-lastStroke.Y);
            if (cat.Time-strokeTime>500 || distance>cat.Width/2) stroke=0;
            else stroke+=distance;
            lastStroke=p;
            strokeTime=cat.Time;
            if (stroke>=cat.Width) {
                cat.habits.Pet();
                stroke=0;
            }
            return;
        }
        if (!moved && Math.Abs(p.X-origin.X)+Math.Abs(p.Y-origin.Y)>4)
            cat.habits.Disturb(false);
        moved |= Math.Abs(p.X-origin.X)+Math.Abs(p.Y-origin.Y)>4;
        if (!moved) return;
        Rectangle work = Screen.FromPoint(p).WorkingArea;
        int size = work==cat.area ? cat.Width : cat.ScaleFor(work)*20;
        cat.Drag(new Point(p.X-grab.X*size/grabSize,p.Y-grab.Y*size/grabSize),work);
        RefreshView();
    }

    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !dragging) return;
        dragging = Capture = false;
        if (!moved) {
            cat.ResetPlay();
            if (cat.state==Activity.Nap) cat.habits.Disturb(true);
            cat.Say(cat.state==Activity.Nap ? "¡Estaba durmiendo!" : "¡Qué felicidad! ♥");
            cat.motion.Leap(cat.pos,cat.ground,cat.platform);
        } else if(!cat.paused) cat.motion.Fall();
    }

}
