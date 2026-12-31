using System;
using System.Drawing;
using System.Windows.Forms;

sealed class CatPanel : Form {
    readonly CatSession session;
    readonly ListView list=new ListView();
    readonly ImageList portraits=new ImageList();
    readonly Label count=new Label();
    readonly Button pause,visibility,locate,edit,remove;
    readonly Color ink=Color.FromArgb(47,39,66);
    readonly Color accent=Color.FromArgb(96,65,161);
    readonly Font heading=new Font("Segoe UI",17,FontStyle.Bold);

    internal CatPanel(CatSession session,Icon icon) {
        this.session=session;
        Text="Mis gatos · CatCompany";
        Icon=icon;
        TopMost=true;
        ShowInTaskbar=false;
        StartPosition=FormStartPosition.Manual;
        MaximizeBox=MinimizeBox=false;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        AutoScaleMode=AutoScaleMode.None;
        Font=SystemFonts.MessageBoxFont;
        BackColor=Color.FromArgb(248,246,251);
        ForeColor=ink;
        var title=new Label {Text="Mis gatos",Font=heading,AutoSize=true,ForeColor=ink};
        Controls.Add(title);
        Controls.Add(count);
        count.AutoSize=true;
        count.ForeColor=Color.DimGray;
        var add=ActionButton("+ Agregar gato",delegate {session.Edit(this,null); SelectRow(list.Items.Count-1);});
        add.BackColor=accent;
        add.ForeColor=Color.White;
        list.View=View.Details;
        list.HeaderStyle=ColumnHeaderStyle.Nonclickable;
        list.FullRowSelect=true;
        list.HideSelection=false;
        list.MultiSelect=false;
        list.BorderStyle=BorderStyle.FixedSingle;
        list.Columns.Add("Nombre");
        list.Columns.Add("Personalidad");
        list.Columns.Add("Actividad");
        list.SmallImageList=portraits;
        list.AccessibleName="Gatos de la sesión";
        list.SelectedIndexChanged+=delegate {UpdateActions();};
        list.DoubleClick+=delegate {if(Selected!=null) session.Edit(this,Selected);};
        Controls.Add(list);
        locate=ActionButton("Localizar",delegate {Locate();});
        edit=ActionButton("Editar",delegate {if(Selected!=null) session.Edit(this,Selected);});
        pause=ActionButton("Pausar",delegate {var w=Selected; if(w!=null) w.cat.Pause(!w.cat.paused);});
        visibility=ActionButton("Ocultar",delegate {var w=Selected; if(w!=null) w.Visible=!w.Visible;});
        remove=ActionButton("Quitar",delegate {RemoveSelected();});
        remove.ForeColor=Color.Firebrick;
        var all=ActionButton("Pausar todos",delegate {session.PauseAll(true);});
        var resume=ActionButton("Reanudar todos",delegate {session.PauseAll(false);});
        var quit=ActionButton("Salir de CatCompany",delegate {session.ExitThread();});
        layout=delegate(int dpi,Rectangle work) {
            double scale=Math.Min(dpi/96.0,Math.Min((work.Width-20)/560.0,(work.Height-60)/422.0));
            scale=Math.Max(.5,scale);
            Func<int,int> px=n=>(int)Math.Round(n*scale);
            ClientSize=new Size(px(560),px(422));
            title.Location=new Point(px(16),px(10));
            count.Location=new Point(px(20),px(48));
            add.SetBounds(px(394),px(17),px(146),px(36));
            list.SetBounds(px(20),px(80),px(520),px(218));
            list.Columns[0].Width=px(205);
            list.Columns[1].Width=px(130);
            list.Columns[2].Width=px(155);
            portraits.ImageSize=new Size(px(36),px(36));
            Button[] actions={locate,edit,pause,visibility,remove};
            for(int i=0;i<actions.Length;i++) actions[i].SetBounds(px(20+106*i),px(310),px(96),px(34));
            all.SetBounds(px(20),px(370),px(136),px(34));
            resume.SetBounds(px(165),px(370),px(162),px(34));
            quit.SetBounds(px(350),px(370),px(190),px(34));
        };
    }

    readonly Action<int,Rectangle> layout;
    Button ActionButton(string label,Action action) {
        var button=new Button {Text=label,FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=ink};
        button.FlatAppearance.BorderColor=Color.FromArgb(214,208,227);
        button.Click+=delegate {action(); if(!IsDisposed) RefreshRows();};
        Controls.Add(button);
        return button;
    }

    internal static Point PanelLocation(Rectangle work,Point cursor,Size size) {
        int x=cursor.X<work.Left+work.Width/2 ? work.Left+8 : work.Right-size.Width-8;
        int y=cursor.Y<work.Top+work.Height/2 ? work.Top+8 : work.Bottom-size.Height-8;
        return new Point(Math.Max(work.Left,Math.Min(x,work.Right-size.Width)),
                         Math.Max(work.Top,Math.Min(y,work.Bottom-size.Height)));
    }

    internal void OpenAt(Point point) {
        Rectangle work=Screen.FromPoint(point).WorkingArea;
        layout(new Desktop().Dpi(work),work);
        Location=PanelLocation(work,point,Size);
        Rebuild();
        if (!Visible) Show();
        Activate();
    }

    internal CatWindow Selected {
        get { return list.SelectedItems.Count==0 ? null : (CatWindow)list.SelectedItems[0].Tag; }
    }
    internal void SelectRow(int index) {
        if(index<0 || index>=list.Items.Count) return;
        list.Items[index].Selected=true;
        list.Items[index].Focused=true;
        list.EnsureVisible(index);
    }

    internal void Rebuild() {
        int index=list.SelectedIndices.Count==0 ? 0 : list.SelectedIndices[0];
        list.BeginUpdate();
        list.Items.Clear();
        portraits.Images.Clear();
        portraits.ColorDepth=ColorDepth.Depth32Bit;
        // Materialize the native list so each bitmap is copied before disposal.
        IntPtr handle=portraits.Handle;
        foreach(var window in session.windows) {
            var profile=window.cat.profile;
            var portrait=new Bitmap(portraits.ImageSize.Width,portraits.ImageSize.Height);
            using(var g=Graphics.FromImage(portrait)) {
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(window.Sheet,new Rectangle(0,0,portrait.Width,portrait.Height),6,13,20,20,GraphicsUnit.Pixel);
            }
            using (portrait) portraits.Images.Add(portrait);
            var row=new ListViewItem(profile.Name,list.Items.Count){Tag=window};
            row.SubItems.Add(CatProfile.Labels[(int)profile.Kind]);
            row.SubItems.Add("");
            list.Items.Add(row);
        }
        list.EndUpdate();
        SelectRow(Math.Min(index,list.Items.Count-1));
        RefreshRows();
    }

    static string ActivityName(CatWindow w) {
        if(!w.Visible) return "Oculto";
        if(w.cat.paused) return "En pausa";
        if(w.cat.social!=null) return w.cat.social.Label;
        if(w.cat.game.toy==Toy.Food) return "Busca comida";
        if(w.cat.game.toy!=Toy.None) return "Jugando";
        switch(w.cat.state) {
            case Activity.Walk: return "Paseando";
            case Activity.Nap: return "Durmiendo";
            case Activity.Grip: case Activity.Climb: return "Trepando";
            case Activity.Jump: case Activity.Prepare: return "Saltando";
            case Activity.Peek: return "Observando";
            case Activity.Fall: case Activity.Land: return "Aterrizando";
            default: return "Descansando";
        }
    }
    internal void RefreshRows() {
        int visible=0;
        foreach(ListViewItem row in list.Items) {
            var w=(CatWindow)row.Tag;
            if(w.Visible) visible++;
            string activity=ActivityName(w);
            if(row.SubItems[2].Text!=activity) row.SubItems[2].Text=activity;
        }
        count.Text=list.Items.Count==0 ? "Agrega tu primer gato" :
            visible+" de "+list.Items.Count+" en el escritorio";
        UpdateActions();
    }
    void UpdateActions() {
        var w=Selected;
        locate.Enabled=edit.Enabled=pause.Enabled=visibility.Enabled=remove.Enabled=w!=null;
        pause.Text=w!=null && w.cat.paused ? "Reanudar" : "Pausar";
        visibility.Text=w!=null && !w.Visible ? "Mostrar" : "Ocultar";
    }
    internal void Locate() {
        var w=Selected;
        if(w==null) return;
        Rectangle area=Screen.FromRectangle(Bounds).WorkingArea;
        var cat=w.cat;
        int size=20*cat.ScaleFor(area);
        cat.Drag(new Point(area.Left+(area.Width-size)/2,area.Bottom-size),area);
        cat.Say("¡Aquí estoy!");
        w.Bounds=cat.Bounds;
        w.Show();
        Hide();
    }
    void RemoveSelected() {
        var w=Selected;
        if(w==null) return;
        if(MessageBox.Show(this,"¿Quitar a "+w.cat.profile.Name+" de Mis gatos? Se eliminará su perfil.",
            "Quitar gato",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
        try {session.Change(w,null);}
        catch(System.IO.IOException ex) {MessageBox.Show(this,ex.Message,Text);}
        catch(UnauthorizedAccessException ex) {MessageBox.Show(this,ex.Message,Text);}
    }
    protected override void OnFormClosing(FormClosingEventArgs e) {
        if(e.CloseReason==CloseReason.UserClosing) {e.Cancel=true; Hide();}
        base.OnFormClosing(e);
    }
    protected override void Dispose(bool disposing) {
        if(disposing) { portraits.Dispose(); heading.Dispose(); }
        base.Dispose(disposing);
    }
}
