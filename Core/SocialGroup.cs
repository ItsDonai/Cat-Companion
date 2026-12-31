using System;
using System.Collections.Generic;
using System.Drawing;

// One coordinator per desktop session. Each cat can join only one pair.
sealed class SocialGroup {
    readonly List<Encounter> pairs = new List<Encounter>();
    int scan, first;

    static bool Available(CatModel c) {
        return !c.paused && !c.motion.Busy && c.game.toy==Toy.None &&
            (c.state==Activity.Sit || c.state==Activity.Walk) &&
            c.habits.energy>=20 && c.habits.stress<40 && c.habits.hunger<75 &&
            !c.habits.Retreating && (!c.platform.IsEmpty || c.ground==c.area.Bottom);
    }

    static bool Together(CatModel a, CatModel b) {
        return a.area==b.area && a.ground==b.ground && a.platform.Equals(b.platform);
    }

    internal void Tick(IList<CatModel> cats,int ms) {
        foreach (var c in cats) {
            c.dishOccupied=false;
            if(c.game.toy!=Toy.Food || c.profile.Kind!=Personality.Shy) continue;
            foreach(var other in cats) {
                if(other==c || other.area!=c.area) continue;
                Rectangle near=other.Bounds;
                near.Inflate(c.Width/2,c.Height/2);
                if(near.Contains((int)c.game.tx,(int)c.game.ty)) { c.dishOccupied=true; break; }
            }
        }
        for(int i=pairs.Count-1;i>=0;i--) {
            var pair=pairs[i];
            if(pair.Advance(cats,ms)) continue;
            pair.End();
            pairs.RemoveAt(i);
        }
        scan-=ms;
        if(scan>0 || cats.Count<2) return;
        scan=500;
        first=(first+1)%cats.Count;
        for(int i=0;i<cats.Count;i++) {
            var a=cats[(i+first)%cats.Count];
            if(!Ready(a)) continue;
            CatModel best=null;
            double distance=5*a.Width;
            foreach(var b in cats) {
                if(a==b || !Ready(b) || !Together(a,b)) continue;
                double d=Math.Abs(Center(a)-Center(b));
                if(d>distance) continue;
                distance=d;
                best=b;
            }
            if(best!=null) pairs.Add(new Encounter(a,best));
        }
    }

    static bool Ready(CatModel c) {
        return c.social==null && c.Time>=c.nextSocial && c.Time>=c.until && Available(c);
    }
    static double Center(CatModel c) { return c.pos+c.Width/2; }

    internal sealed class Encounter {
        readonly CatModel left,right;
        readonly bool shy,play,rebel;
        int elapsed, phase;
        double leftGoal,rightGoal;
        internal string Label { get; private set; }
        Rectangle Floor { get { return left.platform.IsEmpty ? left.area : left.platform.Segment; } }

        internal Encounter(CatModel a,CatModel b) {
            left=Center(a)<=Center(b) ? a : b;
            right=left==a ? b : a;
            left.social=right.social=this;
            shy=Either(Personality.Shy);
            rebel=Either(Personality.Rebel);
            play=rebel || Either(Personality.Playful);
            Label=shy ? "Tomando distancia" : "Acercándose";
            if(shy) {
                Face();
                var timid=left.profile.Kind==Personality.Shy ? left : right;
                timid.Say("¡Uy!");
                SetGoals(left.profile.Kind==Personality.Shy ? -left.Width : 0,
                         right.profile.Kind==Personality.Shy ? right.Width : 0);
            }
        }

        bool Either(Personality kind) { return left.profile.Kind==kind || right.profile.Kind==kind; }
        static void Rest(CatModel c) { c.Begin(Activity.Sit); }
        void Face() {
            Rest(left); Rest(right);
            left.direction=1; right.direction=-1;
        }

        // Distances are relative to the supporting window, even as it moves.
        void SetGoals(double dx,double dy) {
            leftGoal=left.pos-Floor.Left+dx;
            rightGoal=right.pos-Floor.Left+dy;
        }

        bool Move(CatModel c,double offset,double pace,double dt) {
            double goal=Floor.Left+Math.Max(0,Math.Min(Floor.Width-c.Width,offset));
            if(Math.Abs(goal-c.pos)<.5) {
                if(c.state!=Activity.Sit) Rest(c);
                return true;
            }
            if(c.state!=Activity.Walk) { c.motion.Stop(); c.Begin(Activity.Walk); }
            c.direction=Math.Sign(goal-c.pos);
            c.motion.MoveTowards(goal,pace,dt);
            return false;
        }

        internal bool Advance(IList<CatModel> cats,int ms) {
            if(!cats.Contains(left) || !cats.Contains(right) || left.social!=this || right.social!=this ||
                !Together(left,right) || !Available(left) || !Available(right)) return false;
            elapsed+=ms;
            double dt=ms/1000.0;
            if (phase==2) {
                foreach (var other in cats) {
                    if (other==left || other==right || !Together(left,other)) continue;
                    double start=Math.Min(left.pos,Floor.Left+leftGoal);
                    double end=Math.Max(right.pos,Floor.Left+rightGoal)+right.Width;
                    if (other.pos<end && other.pos+other.Width>start) return false;
                }
            }
            if(shy || phase==2) {
                bool done=Move(left,leftGoal,shy ? 55 : 65,dt);
                done &= Move(right,rightGoal,shy ? 55 : 65,dt);
                return !done && elapsed<1800;
            }
            if(phase==0) {
                double gap=right.pos-left.pos-(left.Width+right.Width)*.87;
                if(gap>1) {
                    if(elapsed>4000) return false;
                    SetGoals(gap/2,-gap/2);
                    Move(left,leftGoal,play ? 38 : 22,dt);
                    Move(right,rightGoal,play ? 38 : 22,dt);
                    return true;
                }
                Face();
                phase=1; elapsed=0;
                Label=play ? "Invitando a jugar" : "Saludando";
                var initiator=right.profile.Kind==Personality.Rebel ||
                    (!rebel && right.profile.Kind==Personality.Playful) ? right : left;
                initiator.Say(rebel ? "¡Te pillo!" : play ? "¿Jugamos?" : "Miau ♥");
                foreach(var cat in new[]{left,right}) {
                    cat.habits.affection=Math.Min(100,cat.habits.affection+8);
                    cat.habits.Enjoy(play ? 16 : 6);
                }
            }
            if(elapsed<1100) return true;
            if(!play) return false;
            double roomLeft=left.pos-Floor.Left;
            double roomRight=Floor.Right-right.pos-right.Width;
            bool goRight=rebel ? left.profile.Kind==Personality.Rebel : roomRight>=roomLeft;
            if ((goRight ? roomRight : roomLeft)<left.Width/2) goRight=!goRight;
            double distance=Math.Min(goRight ? roomRight : roomLeft,2.5*Math.Min(left.Width,right.Width));
            if(distance<left.Width/2) return false;
            phase=2; elapsed=0;
            Label=rebel ? "Persiguiendo" : "Jugando juntos";
            SetGoals(goRight ? distance*.85 : -distance,goRight ? distance : -distance*.85);
            return true;
        }

        internal void End() {
            foreach(var c in new[]{left,right}) {
                c.nextSocial=c.Time+(c.profile.Kind==Personality.Playful ? 18000 : shy ? 45000 : 30000);
                if(c.social!=this) continue;
                c.social=null;
                if(!Available(c)) continue;
                c.motion.Stop();
                c.direction=c==left ? -1 : 1;
                c.Begin(Activity.Walk);
            }
        }
    }
}
