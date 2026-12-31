using System;
using System.Drawing;
using System.Collections.Generic;

enum Toy { None, Laser, Yarn, Food }

sealed class ToyGame {
    readonly CatModel cat;
    internal ToyGame(CatModel cat) { this.cat = cat; }
    internal Toy toy;
    internal double tx, ty;
    double vx, vy;
    long release;
    int hits;
    bool following;

    internal void Clear() { toy = Toy.None; following = false; }
    internal void Play(Toy kind) {
        cat.ResetPlay(); cat.ResumeWalk();
        if (kind==Toy.Laser && cat.profile.Kind==Personality.Rebel && cat.random.Next(3)==0) {
            cat.Begin(Activity.Sit);
            cat.Say("Hoy no…");
            return;
        }
        toy=kind; hits=0; vx=vy=0;
        release=cat.Time+(kind==Toy.Laser ? 0 : 2000);
        following=true;
        cat.Begin(Activity.Sit);
        cat.Say(kind==Toy.Laser ? "¡A cazar!" : "Mueve el cursor…");
    }
    internal void Chase(long now,double dt) {
        if (following) {
            Point p=cat.desktop.Pointer;
            tx=cat.Limit(p.X,cat.area.Left+20,cat.area.Right-20);
            ty=cat.Limit(p.Y,cat.area.Top+20,cat.area.Bottom-20);
            if(toy!=Toy.Laser && now>=release) following=false;
        } else {
            vy+=1450*dt; ty+=vy*dt; tx+=vx*dt;
            if(tx<cat.area.Left+20 || tx>cat.area.Right-20) {
                vx*=-0.8; tx=cat.Limit(tx,cat.area.Left+20,cat.area.Right-20);
            }
            if(ty>=cat.area.Bottom-20) {
                ty=cat.area.Bottom-20;
                vy=toy==Toy.Yarn && vy>90 ? -vy*0.44 : 0;
                vx*=Math.Exp(-2*dt);
            }
        }
        if(cat.motion.Busy) return;
        if(now-release> (toy==Toy.Laser ? 15000 : 45000)) {
            cat.ResetPlay(); cat.Begin(Activity.Sit); cat.Say("¿Ya se acabó? :("); return;
        }
        if(toy!=Toy.Laser && following) return;
        if (toy==Toy.Food && cat.profile.Kind==Personality.Shy && now-release<8000 &&
            (cat.dishOccupied || (Math.Abs(cat.desktop.Pointer.X-tx)<cat.Width && Math.Abs(cat.desktop.Pointer.Y-ty)<cat.Height))) return;
        if(cat.ground!=cat.area.Bottom) { cat.motion.Leap(cat.pos,cat.area.Bottom,Surface.Empty); return; }
        double dx=tx-cat.pos-cat.Width/2;
        if(Math.Abs(dx)>cat.scale*6) {
            cat.direction=Math.Sign(dx);
            if(cat.state!=Activity.Walk) cat.Begin(Activity.Walk);
            cat.motion.MoveTowards(tx-cat.Width/2,cat.profile.ChaseSpeed,dt);

        } else if(toy==Toy.Laser) {
            if(now-cat.started>420 || cat.state==Activity.Walk) {
                cat.habits.Enjoy(5);
                cat.motion.Leap(tx-cat.Width/2,cat.ground,Surface.Empty);
                cat.Say(cat.ground-ty>cat.scale*50 ? "¡Demasiado alto!" : "¡Miau! ♥");
            }
        } else if(ty>=cat.area.Bottom-25) {
            if(toy==Toy.Yarn && hits++<cat.profile.Hits) {
                cat.habits.Enjoy(12);
                double force=cat.profile.Kind==Personality.Calm ? .5 : 1;
                vx=(tx>cat.area.Left+cat.area.Width/2 ? -620 : 620)*force;
                vy=-520*force; cat.Say("¡Otra vez!");
                cat.Begin(Activity.Sit);
            } else {
                if (toy==Toy.Food) cat.habits.hunger=0;
                cat.Say(toy==Toy.Food ? "¡Ñam! ♥" : "¡Qué felicidad!");
                cat.ResetPlay(); cat.Begin(Activity.Sit);
            }
        }
    }
}
