using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;

sealed class CatSession : ApplicationContext {
    readonly SocialGroup social = new SocialGroup();
    readonly List<CatModel> active = new List<CatModel>();
    readonly Desktop desktop = new Desktop();
    internal readonly List<CatWindow> windows = new List<CatWindow>();
    readonly Timer timer = new Timer { Interval = 25 };
    readonly Stopwatch clock = new Stopwatch();
    readonly ProfileStore store;
    readonly ContextMenuStrip menu = new ContextMenuStrip();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Icon icon;
    CatPanel panel;
    readonly Stopwatch refresh=Stopwatch.StartNew();
    bool editing;

    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);
    static Icon MakeIcon() {
        string[] pixels={
            "                ","  ##        ##  "," #oo#      #oo# "," #opo######opo# ",
            " #opoooooooopo# "," #oooooooooooo# ","#ooooowwwwooooo#","#oo##wwwwww##oo#",
            "#oo##wwwwww##oo#","#owwwwwppwwwwwo#","#wwwwww##wwwwww#"," #wwww#ww#wwww# ",
            "  #wwwwwwwwww#  ","   ##########   ","                ","                "
        };
        using(var bmp=new Bitmap(16,16)) {
            for(int y=0;y<16;y++) for(int x=0;x<16;x++) {
                char c=pixels[y][x];
                if(c!=' ') bmp.SetPixel(x,y,c=='#'?Color.FromArgb(46,31,56):
                    c=='o'?Color.FromArgb(255,168,83):c=='w'?Color.Ivory:Color.Salmon);
            }
            IntPtr h=bmp.GetHicon();
            try { using(var source=Icon.FromHandle(h)) return (Icon)source.Clone(); }
            finally { DestroyIcon(h); }
        }
    }

    internal CatSession(ProfileStore store, bool showTray=true) {
        this.store=store;
        var profiles=store.LoadCats();
        icon=MakeIcon();
        menu.Items.Add("Mis gatos…",null,delegate{OpenPanel();});
        menu.Items.Add("Agregar gato…",null,delegate{OpenPanel(); Edit(panel,null);});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Pausar todos",null,delegate{PauseAll(true);});
        menu.Items.Add("Reanudar todos",null,delegate{PauseAll(false);});
        menu.Items.Add("Mostrar todos",null,delegate{ShowAll(true);});
        menu.Items.Add("Ocultar todos",null,delegate{ShowAll(false);});
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Salir de CatCompany",null,delegate{ExitThread();});
        tray.Icon=icon;
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=delegate(object sender,MouseEventArgs e) {
            if (e.Button==MouseButtons.Left) OpenPanel();
        };
        foreach(var profile in profiles) Spawn(profile);
        RefreshPanel();
        tray.Visible=showTray;
        if (profiles.Length==0 && showTray) OpenPanel();
        timer.Tick+=delegate {
            int elapsed=(int)Math.Min(100,clock.ElapsedMilliseconds);
            clock.Restart();
            desktop.BeginFrame();
            active.Clear();
            foreach(var window in windows) {
                if(window.CanInteract) active.Add(window.cat);
            }
            social.Tick(active,elapsed);
            foreach(var window in windows) window.Tick(elapsed);
            if (panel!=null && panel.Visible && refresh.ElapsedMilliseconds>=400) {
                refresh.Restart();
                panel.RefreshRows();
            }
        };
        clock.Start();
        timer.Start();
    }

    void Spawn(CatProfile profile) {
        var area=Screen.FromPoint(Cursor.Position).WorkingArea;
        var model=new CatModel(desktop,area,Guid.NewGuid().GetHashCode());
        model.SetProfile(profile);
        int slots=Math.Max(1,area.Width/(model.Width+24));
        int start=(slots/3+windows.Count)%slots;
        for(int i=0;i<slots;i++) {
            model.pos=area.Left+((start+i)%slots)*(model.Width+24);
            if(!windows.Exists(w=>w.Visible && w.Bounds.IntersectsWith(model.Bounds))) break;
        }
        var window=new CatWindow(model,this);
        windows.Add(window);
        window.Show();
    }

    internal void OpenPanel() {
        if (editing) return;
        if (panel==null || panel.IsDisposed) panel=new CatPanel(this,icon);
        panel.OpenAt(Cursor.Position);
    }

    void RefreshPanel() {
        tray.Text="CatCompany · Mis gatos ("+windows.Count+")";
        if(panel!=null && !panel.IsDisposed) panel.Rebuild();
    }

    internal void Edit(Form owner,CatWindow window) {
        if(editing) return;
        editing=true;
        try {
            var original=window==null ? new CatProfile("Gato "+(windows.Count+1)) : window.cat.profile;
            using(var dialog=new ProfileDialog(original,p=>Change(window,p))) {
                if(window==null) dialog.Text="Agregar gato";
                dialog.ShowDialog(owner);
            }
        } finally { editing=false; }
    }

    // Save first, so failed writes leave the desktop and the list unchanged.
    internal void Change(CatWindow window,CatProfile value) {
        var profiles=windows.ConvertAll(w=>w.cat.profile);
        int index=windows.IndexOf(window);
        if(window==null) profiles.Add(value);
        else if(value==null) profiles.RemoveAt(index);
        else profiles[index]=value;
        store.SaveCats(profiles);
        if(window==null) Spawn(value);
        else if(value==null) {
            windows.Remove(window);
            window.Dispose();
        } else {
            window.cat.SetProfile(value);
            window.UpdateName();
            window.cat.Say("¡Miau!");
        }
        RefreshPanel();
    }

    internal void PauseAll(bool pause) {
        foreach(var w in windows) w.cat.Pause(pause);
    }
    internal void ShowAll(bool visible) {
        foreach(var w in windows) w.Visible=visible;
    }

    protected override void Dispose(bool disposing) {
        if(disposing) {
            timer.Dispose();
            tray.Visible=false;
            tray.Dispose();
            menu.Dispose();
            if(panel!=null) panel.Dispose();
            foreach(var window in windows) window.Dispose();
            windows.Clear();
            icon.Dispose();
        }
        base.Dispose(disposing);
    }
}
