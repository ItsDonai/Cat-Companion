using System;
using System.Windows.Forms;

static class Program {
    [STAThread]
    static void Main(string[] args) {
        Application.EnableVisualStyles();
        if (Array.IndexOf(args, "--test") >= 0) {
            Checks.Run();
            return;
        }
        using (var session = new CatSession()) Application.Run(session);
    }
}
