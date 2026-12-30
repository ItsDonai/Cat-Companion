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

    internal void Save(CatProfile profile) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try {
            File.WriteAllLines(temp,new[]{profile.Name,profile.Kind.ToString()});
            if (File.Exists(path)) File.Replace(temp,path,null);
            else File.Move(temp,path);
        } finally {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }
}
