using System;
using System.Drawing;

enum Climate { Cold, Mild, Warm }

// All meters use simulated seconds and stay local to one cat.
sealed class Habits {
    readonly CatModel cat;
    internal Habits(CatModel cat) { this.cat=cat; }
    internal double energy=100, hunger, affection=75, fun=65, curiosity=25, stress;
    internal double Boredom { get { return 100-fun; } }
    internal Climate climate=Climate.Mild;
    // A comfort scale, not degrees. 50 is neutral.
    internal double warmth=50;
    internal string Temperature { get { return warmth<32 ? "Frío" : warmth>68 ? "Calor" : "A gusto"; } }
    long nextRequest, nextRetreat, nextRest, nextPet, nextInterest;
    long lastDrag=-10000;
    Point previous;
    bool observed;
    internal bool Retreating { get { return observed && cat.Time+2400<nextRetreat; } }

    static double Meter(double n) { return Math.Max(0,Math.Min(100,n)); }

    internal void Reset() {
        observed=false;
        nextRequest=cat.Time+45000;
        nextRetreat=cat.Time+1000;
    }

    internal void Pet() {
        if (cat.Time<nextPet) return;
        nextPet=cat.Time+1200;
        affection=Meter(affection+18);
        stress=Meter(stress-16);
        cat.Say(cat.state==Activity.Nap ? "Zzz… ♥" : "Prrr… ♥");
    }

    internal void Disturb(bool wokeUp) {
        if (wokeUp || cat.Time-lastDrag<6000)
            stress=Meter(stress+(cat.profile.Kind==Personality.Shy ? 25 : 17));
        if (!wokeUp) lastDrag=cat.Time;
    }

    internal void Enjoy(double points) {
        fun=Meter(fun+points);
        stress=Meter(stress-points*.25);
    }

    internal void Investigate() {
        curiosity=Meter(curiosity-40);
        Enjoy(12);
        nextInterest=cat.Time+12000;
    }

    void Simulate(double dt) {
        bool asleep=cat.state==Activity.Nap;
        bool playing=cat.game.toy==Toy.Yarn || cat.game.toy==Toy.Laser;
        bool playful=cat.profile.Kind==Personality.Playful;
        hunger=Meter(hunger+dt/4);
        energy=Meter(energy+dt*(asleep ? 5 : playing ? -.75 : -.24));
        stress=Meter(stress-dt*(asleep ? 3 : .45));
        double ambient=climate==Climate.Cold ? 15 : climate==Climate.Warm ? 85 : 50;
        double target=asleep ? 50 : ambient+(playing ? 10 : 0);
        warmth=Meter(warmth+(target-warmth)*(1-Math.Exp(-dt/(asleep ? 6 : 18))));
        if (asleep) return;
        affection=Meter(affection-dt*(playful ? .32 : .2));
        if (playing) Enjoy(dt*2.5);
        else {
            fun=Meter(fun-dt*(playful ? .65 : .3));
            curiosity=Meter(curiosity+dt*(cat.profile.Kind==Personality.Rebel ? 3.2 : 1.5));
        }
    }

    internal void Update(double dt) {
        if (cat.paused) return;
        Simulate(dt);
        if (cat.motion.Busy || cat.game.toy!=Toy.None || cat.state==Activity.Nap) return;
        if (energy<15 || (cat.Time>=nextRest && (stress>=60 || warmth<32 || warmth>68))) {
            if (stress>=60) cat.Say("Un ratito de calma");
            else if (warmth<32) cat.Say("¡Qué frío!");
            else if (warmth>68) cat.Say("¡Qué calor!");
            cat.Begin(Activity.Nap);
            nextRest=cat.Time+40000;
            return;
        }
        if (cat.social!=null && cat.profile.Kind!=Personality.Shy) return;
        if (cat.social==null && cat.Time>=nextRequest && cat.Time>=cat.until) {
            if (hunger>=75) cat.Say("¿Comida?");
            else if (affection<35) {
                cat.Say("¿Caricias?");
                if (cat.area.Contains(cat.desktop.Pointer)) {
                    cat.direction=cat.desktop.Pointer.X<cat.pos+cat.Width/2 ? -1 : 1;
                    cat.Begin(Activity.Walk);
                }
            } else if (Boredom>=55 || (cat.profile.Kind==Personality.Playful && fun<65))
                cat.Say("¿Jugamos?");
            nextRequest=cat.Time+(hunger>=75 ? 120000 : 60000);
        }
        if (cat.social==null && cat.Time>=nextInterest && stress<40 && (curiosity>=65 || Boredom>=75)) {
            if (cat.explore) cat.nextExplore=cat.Time;
            else {
                cat.Begin(Activity.Walk);
                Investigate();
            }
        }
        if (cat.profile.Kind!=Personality.Shy) return;
        Point p=cat.desktop.Pointer;
        double dx=p.X-cat.pos-cat.Width/2;
        if (observed && cat.Time>=nextRetreat && Math.Abs(dx)<cat.Width &&
            Math.Abs(p.Y-cat.ground+cat.Height/2)<cat.Height &&
            Math.Abs(p.X-previous.X)+Math.Abs(p.Y-previous.Y)>cat.scale*9) {
            cat.social=null;
            cat.direction=dx<0 ? 1 : -1;
            cat.Begin(Activity.Walk);
            nextRetreat=cat.Time+3500;
            stress=Meter(stress+12);
            cat.Say("¡Uy!");
        }
        observed=true;
        previous=p;
    }
}
