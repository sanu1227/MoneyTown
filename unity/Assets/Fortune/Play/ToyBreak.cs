using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // A small burst behind the defeated toy. Keep the middle clear for
    // the hit pose. Place all the pieces with one pooled UI mesh.
    internal readonly partial struct DuoArt
    {
        // A single notch at either end. The printed value stays on the
        // baseline while the edge of the paper bends and springs back.
        internal void SplashStub(float press)
        {
            Vector2 u=Vector2.right;
            float h=24-2*press;
            Box(new Vector2(0,1),u,32,h,Ink);
            Box(new Vector2(0,-1),u,28,h-4,Gold);
            Box(new Vector2(0,-3),u,28,h-6,Sun);
            Box(new Vector2(-2,4-h),u,24,1.25f,Milk);
            for(int side=-1;side<=1;side+=2)
                Disk(new Vector2(28*side,-1),4.25f,Ink,3);
        }

        // A short fan flies away from the direct hit. Its outline belongs
        // behind the toy, leaving the face and the primary value clear.
        internal void SplashFan(float t)
        {
            float fly=Outward(t),tail=1-t;
            for(int i=-2;i<=2;i++) {
                var dir=UnitTurn(Vector2.right,i*.77f);
                float first=31+37*fly;
                float reach=(i==0?58:(i&1)==0?43:34)*tail;
                float w=(i==0?19:13)*tail;
                PaperRay(dir*first,dir,reach,w,Ink);
                PaperRay(dir*(first+3*tail),dir,reach*.84f,w*.74f,Gold);
                PaperRay(dir*(first+6*tail),dir,reach*.66f,w*.49f,Milk);
            }
            for(int side=-1;side<=1;side+=2) {
                var dir=UnitTurn(Vector2.right,side*.42f);
                var p=dir*(62+29*fly);
                var axis=UnitTurn(dir,side*(.32f+1.9f*t));
                Box(p,axis,10*tail,7*tail,Ink);
                Box(p,axis,7*tail,4*tail,Sun);
            }
        }

        void FragmentTrail(MaterialHit kind,Vector2 p,float side,float t)
        {
            int ink=RivalImpact.Paint[(int)kind],glow=RivalImpact.Light[(int)kind];
            float tail=1-t;
            var foot=new Vector2(side*17,25);
            float turn=side>0?0:Mathf.PI;
            switch(kind) {
                case MaterialHit.Electric:
                    // One branching filament per side. End it at the large spark.
                    for(int pass=0;pass<3;pass++) {
                        var a=foot;
                        for(int i=1;i<=5;i++) {
                            var b=Vector2.Lerp(foot,p,i*.2f);
                            if(i<5) b.x+=side*(i%2==0?-12:14);
                            var dir=(b-a).normalized;
                            Box((a+b)*.5f,dir,(b-a).magnitude*.5f+1,(9-3*pass)*tail,
                                pass==0?Ink:pass==1?ink:glow);
                            a=b;
                        }
                    }
                    break;
                case MaterialHit.Water:
                case MaterialHit.Wind:
                    float r=60+39*Outward(t);
                    var arc=new Vector2(side*24,8);
                    for(int i=0;i<2;i++) {
                        float start=turn+side*(.17f-t*.56f);
                        InkArc(arc,Vector2.right,r-i*16,r-i*16,start,-side*1.45f,tail*(16-i*6),Ink,11);
                        InkArc(arc,Vector2.right,r-i*16,r-i*16,start,-side*1.45f,tail*(12-i*6),i==0?glow:Milk,11);
                    }
                    break;
                case MaterialHit.Fire:
                case MaterialHit.Ice:
                    Vector2 up=(p-foot).normalized;
                    float reach=(p-foot).magnitude;
                    PaperRay(foot,up,reach,27*tail,Ink);
                    PaperRay(foot,up,reach*.91f,21*tail,ink);
                    PaperRay(foot,up,reach*.72f,14*tail,glow);
                    break;
                default:
                    if(t>.53f) break;
                    var u=UnitTurn(Vector2.right,turn-side*.62f);
                    PaperRay(foot,u,70,13*tail,Ink);
                    PaperRay(foot,u,58,8*tail,glow);
                    break;
            }
        }

        public void ToyPieces(MaterialHit kind,float side,float t,bool splash)
        {
            int tint=RivalImpact.Light[(int)kind];
            float sweep=Outward(t);
            float radius=24+65*sweep;
            Vector2 center=new Vector2(0,26);
            InkArc(center,Vector2.right,radius,radius*.24f,-.31f,3.82f,7*(1-t),Ink,12);
            InkArc(center,Vector2.right,radius,radius*.24f,-.31f,3.82f,4*(1-t),tint,12);
            for(int i=0;i<(splash?4:6);i++) {
                float sign=(i&1)==1?side:-side;
                int row=i/2;
                float age=Mathf.Clamp01(t*(.92f+row*.12f+(sign>0?.08f:0)));
                float lift=row==0?115:row==1?63:27;
                if(!splash && kind==MaterialHit.Steel) lift*=.72f;
                float span=(splash?68:80)+row*19;
                Vector2 p=new Vector2(sign*(11+span*Outward(age)),6+24*age-LiftOff(age)*lift);
                var axis=new Vector2(sign*span*(2-2*age),24+(8*age-4)*lift).normalized;
                if(!splash && row==0) FragmentTrail(kind,p,sign,t);
                float r=splash?13-row*2:26-row*5;
                MaterialPiece(kind,p,UnitTurn(axis,sign*.53f*age),r*(1-.34f*t));
            }
        }
    }

    public sealed partial class FestivalGame
    {
        int lastBreak=-1;

        int FallenUnit(HitBeat beat)
        {
            var pack=Trip.Pack;
            if((uint)beat.Index>=pack.Trail.Count) return -1;
            var contact=pack.Trail[beat.Index];
            int main=contact.To;
            if((uint)main<pack.Count && pack.Down[main]==beat.Hit.At) return main;
            for(int i=0;i<pack.Count;i++)
                if((contact.Spill&(1<<i))!=0 && pack.Down[i]==beat.Hit.At) return i;
            return -1;
        }

        // A chain can clear a row. Audio follows the direct target first,
        // or one of the splash targets if only they fell. Never stack six
        // chimes or repeat the impact when the next packet arrives.
        void BreakSound(HitBeat beat,int stamp)
        {
            if(!Street || beat.Finisher || !beat.Damaging || beat.Hit.To>=0 ||
                lastBreak==stamp || beat.ContactAge<beat.Freeze || beat.Motion>=3) return;
            lastBreak=stamp;
            int i=FallenUnit(beat);
            if(i<0) return;
            var kind=RivalImpact.Agent(Trip.UnitArt(i));
            if(kind==MaterialHit.None) return;
            float pitch=kind==MaterialHit.Steel?1.14f:kind==MaterialHit.Felt?1.26f:1.44f;
            Tone(FirstToyFloor+(int)kind,.42f,pitch,PanAt(cast[BossSlot+i].Ground.x));
        }

        // Delay only the victims of this contact. Other toys keep moving
        // even when a fast turn or late report holds the current impact.
        static float FallAge(HitBeat beat,int down,float tick) =>
            beat.Hit!=null && down==beat.Hit.At && beat.ContactAge!=beat.Age?
                beat.ContactAge:tick-down-HitBeat.Flight;

        static float TumbleTime(HitBeat beat,int down,float age)
        {
            // Only this impact's actors pause. An earlier toy must carry
            // on tumbling through the freeze of the next link in a chain.
            float hold=beat.Hit!=null && beat.Hit.At==down?beat.Freeze:1;
            return Mathf.Clamp01((age-hold)/(9-hold));
        }

        static float ToyLift(MaterialHit kind) => kind switch {
            MaterialHit.Steel=>40, MaterialHit.Felt=>84, MaterialHit.Ticket=>108,
            MaterialHit.Ice=>51, MaterialHit.Fire=>71, MaterialHit.Wind=>98, _=>68
        };

#if FESTIVAL_PROBE
        int toyPrints;
#endif
        // All losses happen on the same beat. The fan sits under the cast,
        // so it cannot print a star over a face, a key or the main amount.
        void ScatterSplash(HitBeat beat)
        {
#if FESTIVAL_PROBE
            splashFans=splashStubs=0;
#endif
            if(!Street || feedback!=2 || !beat.Landed || beat.Hit==null || beat.Motion>=6 || ShowingHistory) return;
            var pack=Trip.Pack;
            var c=pack.Trail[beat.Index];
            if(c.Spill==0 || c.To<0) return;
            var source=cast[BossSlot+c.To].Chest;
            float t=Mathf.Clamp01(beat.Motion/6);
            for(int i=0;i<pack.Count;i++) {
                if((c.Spill&visibleUnits&(1<<i))==0 || unitOpacity[i]<=.08f) continue;
                var target=cast[BossSlot+i];
                var away=target.Chest-source;
                if(away.sqrMagnitude<1) away=Vector2.right;
                ui.SplashFan(target.Chest,away,target.Size,t,unitOpacity[i]*(1-t*t));
#if FESTIVAL_PROBE
                splashFans|=1<<i;
#endif
            }
        }

        void ScatterToys(HitBeat beat,float tick)
        {
#if FESTIVAL_PROBE
            toyPrints=0;
#endif
            if(!Street || feedback==0 || ShowingHistory || clearedUnits==0 || beat.Hit==null) return;
            var n=Trip;
            var pack=n.Pack;
            int cleared=clearedUnits&visibleUnits;
            for(int i=0;i<pack.Count;i++) {
                if((cleared&(1<<i))==0 || pack.Lane[i]<0 || beat.Prize==i) continue;
                if(beat.Finisher && (beat.Hit.To<0 && contactUnit==i || pack.Down[i]!=beat.Hit.At)) continue;
                float age=FallAge(beat,pack.Down[i],tick);
                float t=TumbleTime(beat,pack.Down[i],age);
                if(t<=0 || t>=1) continue;
                var kind=RivalImpact.Agent(n.UnitArt(i));
                if(kind==MaterialHit.None) continue;
                var f=cast[BossSlot+i];
                float alpha=1-Smooth((t-.55f)/.45f);
                bool other=beat.Hit.To>=0 || contactUnit!=i || beat.Hit.At!=pack.Down[i];
                if(feedback==1) {
                    ui.Oval(f.Ground.x,f.Ground.y,104,22,RivalImpact.Light[(int)kind],5,alpha*.74f);
                    continue;
                }
                float side=f.Ground.x<800?-1:1;
                var origin=f.Ground-Vector2.up*27;
                ui.ToyBreak(kind,origin,side,t,other,alpha);
#if FESTIVAL_PROBE
                toyPrints|=1<<i;
#endif
            }
        }
    }
}
