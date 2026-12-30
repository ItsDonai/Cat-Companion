using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;

sealed class CatSession : ApplicationContext {
    readonly Desktop desktop = new Desktop();
    readonly List<CatWindow> windows = new List<CatWindow>();
    readonly Timer timer = new Timer { Interval = 25 };
    readonly Stopwatch clock = new Stopwatch();

    internal CatSession() {
        AddCat(ProfileStore.Local());
        timer.Tick += delegate {
            int elapsed = (int)Math.Min(100, clock.ElapsedMilliseconds);
            clock.Restart();
            desktop.BeginFrame();
            foreach (CatWindow window in windows) window.Tick(elapsed);
        };
        clock.Start();
        timer.Start();
    }

    internal CatWindow AddCat(ProfileStore store = null) {
        var model = new CatModel(desktop, Screen.PrimaryScreen.WorkingArea, Guid.NewGuid().GetHashCode());
        if (store!=null) model.SetProfile(store.Load());
        var window = new CatWindow(model,store);
        windows.Add(window);
        window.FormClosed += delegate {
            windows.Remove(window);
            if (windows.Count == 0) ExitThread();
        };
        window.Show();
        return window;
    }

    protected override void Dispose(bool disposing) {
        if (disposing) {
            timer.Dispose();
            foreach (CatWindow window in windows.ToArray()) window.Dispose();
            windows.Clear();
        }
        base.Dispose(disposing);
    }
}
