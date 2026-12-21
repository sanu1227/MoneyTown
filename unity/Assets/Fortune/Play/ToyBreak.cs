using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // A small burst behind the defeated toy. Keep the middle clear for
    // the hit pose. Place all the pieces with one pooled UI mesh.
    internal readonly partial struct DuoArt
    {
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
                lastBreak==stamp || beat.Age<beat.Freeze || beat.Motion>=3) return;
            lastBreak=stamp;
            int i=FallenUnit(beat);
            if(i<0) return;
            var kind=RivalImpact.Agent(Trip.UnitArt(i));
            if(kind==MaterialHit.None) return;
            float pitch=kind==MaterialHit.Steel?1.14f:kind==MaterialHit.Felt?1.26f:1.44f;
            Tone(FloorSound+4+(int)kind,.42f,pitch,PanAt(cast[BossSlot+i].Ground.x));
        }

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
                float age=tick-pack.Down[i]-HitBeat.Flight;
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
