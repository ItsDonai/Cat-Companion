using System;


enum Personality { Calm, Rebel, Playful, Shy }

sealed class CatProfile {
    internal readonly string Name;
    internal readonly Personality Kind;
    internal static readonly string[] Labels = {"Tranquilo","Rebelde","Juguetón","Tímido"};
    internal CatProfile(string name = "Michi", Personality kind = Personality.Calm) {
        if (String.IsNullOrWhiteSpace(name) || name.Length>24 || Array.Exists(name.ToCharArray(),Char.IsControl))
            throw new ArgumentException("Escribe un nombre de 1 a 24 caracteres.");
        if (!Enum.IsDefined(typeof(Personality),kind)) throw new ArgumentException("Personalidad desconocida.");
        Name = name.Trim();
        Kind = kind;
    }
    internal int WalkSpeed {
        get { return Kind==Personality.Calm ? 14 : Kind==Personality.Playful ? 24 : 18; }
    }
    internal int ChaseSpeed {
        get { return Kind==Personality.Calm ? 45 : Kind==Personality.Playful ? 110 : 85; }
    }
    internal int Hits {
        get { return Kind==Personality.Calm ? 1 : Kind==Personality.Playful ? 6 : 3; }
    }
}
