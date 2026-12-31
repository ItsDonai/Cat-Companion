using System;
using System.Drawing;
using System.Windows.Forms;

sealed class ProfileDialog : Form {
    internal CatProfile Result { get; private set; }

    internal ProfileDialog(CatProfile current, Action<CatProfile> saveProfile) {
        Text="Perfil de mi gato";
        Font=SystemFonts.MessageBoxFont;
        FormBorderStyle=FormBorderStyle.FixedDialog;
        StartPosition=FormStartPosition.CenterParent;
        MaximizeBox=MinimizeBox=ShowInTaskbar=false;
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(350,260);
        var name=new TextBox { Left=20,Top=40,Width=310,MaxLength=24,Text=current.Name };
        var types=new ComboBox { Left=20,Top=100,Width=310,DropDownStyle=ComboBoxStyle.DropDownList };
        types.Items.AddRange(CatProfile.Labels);
        var hint=new Label { Left=20,Top=135,Width=310,Height=62 };
        string[] descriptions={
            "Pasea despacio y da un toque suave al ovillo.",
            "Explora a menudo y a veces ignora el láser.",
            "Pide jugar y persigue el ovillo más veces.",
            "Se aparta de los movimientos bruscos y espera a que alejes el cursor del plato."
        };
        types.SelectedIndexChanged += delegate { hint.Text=descriptions[types.SelectedIndex]; };
        types.SelectedIndex=(int)current.Kind;
        var cancel=new Button { Text="Cancelar",Left=124,Top=209,Width=98,Height=32,DialogResult=DialogResult.Cancel };
        var save=new Button { Text="Guardar",Left=230,Top=209,Width=100,Height=32 };
        save.Click += delegate {
            try {
                var profile=new CatProfile(name.Text,(Personality)types.SelectedIndex);
                if (saveProfile!=null) saveProfile(profile);
                Result=profile;
                DialogResult=DialogResult.OK;
            } catch (ArgumentException ex) {
                MessageBox.Show(this,ex.Message,Text);
            } catch (System.IO.IOException ex) {
                MessageBox.Show(this,"No se pudo guardar el perfil. "+ex.Message,Text);
            } catch (UnauthorizedAccessException ex) {
                MessageBox.Show(this,ex.Message,Text);
            }
        };
        Controls.AddRange(new Control[]{
            new Label {Left=20,Top=16,Text="&Nombre",AutoSize=true},name,
            new Label {Left=20,Top=76,Text="&Personalidad",AutoSize=true},types,hint,cancel,save
        });
        AcceptButton=save;
        CancelButton=cancel;
    }
}
