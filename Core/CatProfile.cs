using System;
using System.Drawing;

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

sealed class Habits {
    readonly CatModel cat;
    internal Habits(CatModel cat) { this.cat=cat; }
    internal double energy=100, hunger=0;
    long nextRequest, nextRetreat;
    Point previous;
    bool observed;
    internal void Reset() {
        observed=false;
        nextRequest=cat.Time+45000;
        nextRetreat=cat.Time+1000;
    }
    internal void Update(double dt) {
        if (cat.paused) return;
        bool sleeping=cat.state==Activity.Nap;
        hunger=Math.Min(100,hunger+dt/4);
        energy=Math.Max(0,Math.Min(100,energy+dt*(sleeping ? 5 : cat.game.toy==Toy.None ? -.24 : -.75)));
        if (cat.motion.Busy || cat.game.toy!=Toy.None || sleeping) return;
        if (energy<15) { cat.Begin(Activity.Nap); return; }
        if (cat.Time>=nextRequest && cat.Time>=cat.until) {
            if (hunger>=75) cat.Say("¿Comida?");
            else if (cat.profile.Kind==Personality.Playful) cat.Say("¿Jugamos?");
            nextRequest=cat.Time+(hunger>=75 ? 120000 : 60000);
        }
        if (cat.profile.Kind!=Personality.Shy) return;
        Point p=cat.desktop.Pointer;
        double dx=p.X-cat.pos-cat.Width/2;
        if (observed && cat.Time>=nextRetreat && Math.Abs(dx)<cat.Width &&
            Math.Abs(p.Y-cat.ground+cat.Height/2)<cat.Height &&
            Math.Abs(p.X-previous.X)+Math.Abs(p.Y-previous.Y)>cat.scale*9) {
            cat.direction=dx<0 ? 1 : -1;
            cat.Begin(Activity.Walk);
            nextRetreat=cat.Time+3500;
            cat.Say("¡Uy!");
        }
        observed=true;
        previous=p;
    }
    internal bool Retreating { get { return observed && cat.Time+2400<nextRetreat; } }
}
