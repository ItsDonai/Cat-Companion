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
        bool first;
        using (var instance = new System.Threading.Mutex(false,@"Local\CatCompany.Tray",out first)) {
            if (!first) {
                MessageBox.Show("Abre Mis gatos desde el icono junto al reloj.","CatCompany ya está abierto");
                return;
            }
            try {
                using (var session = new CatSession(ProfileStore.Local())) Application.Run(session);
            } catch (Exception ex) {
                MessageBox.Show(ex.Message,"CatCompany",MessageBoxButtons.OK,MessageBoxIcon.Error);
            }
        }
    }
}
