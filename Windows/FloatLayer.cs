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
