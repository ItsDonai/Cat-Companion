using System;
using System.IO;

sealed class ProfileStore {
    readonly string path;
    internal ProfileStore(string path) { this.path=path; }
    internal static ProfileStore Local() {
        return new ProfileStore(Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),"CatCompany","profile.txt"));
    }

    internal CatProfile Load() {
        try {
            string[] lines=File.ReadAllLines(path);
            Personality kind;
            if (lines.Length==2 && Enum.TryParse(lines[1],out kind))
                return new CatProfile(lines[0],kind);
        } catch (IOException) { }
          catch (UnauthorizedAccessException) { }
          catch (ArgumentException) { }
        return new CatProfile();
    }

    string Roster { get { return path+".cats"; } }
    internal CatProfile[] LoadCats() {
        if (!File.Exists(Roster)) return new[]{Load()};
        string[] lines = File.ReadAllLines(Roster);
        if (lines.Length%2!=0) throw new InvalidDataException("Lista de gatos incompleta.");
        var result = new CatProfile[lines.Length/2];
        for (int i=0;i<result.Length;i++) {
            Personality kind;
            if (!Enum.TryParse(lines[2*i+1],out kind)) throw new InvalidDataException("Perfil desconocido.");
            result[i]=new CatProfile(lines[2*i],kind);
        }
        return result;
    }

    internal void SaveCats(System.Collections.Generic.IEnumerable<CatProfile> profiles) {
        var lines=new System.Collections.Generic.List<string>();
        foreach (var profile in profiles) {
            lines.Add(profile.Name);
            lines.Add(profile.Kind.ToString());
        }
        Write(Roster,lines.ToArray());
    }

    internal void Save(CatProfile profile) {
        Write(path,new[]{profile.Name,profile.Kind.ToString()});
    }

    static void Write(string path,string[] lines) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllLines(temp,lines);
            if (File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
        } finally {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
