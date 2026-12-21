using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The hit, roster and outcome are frozen during this shot. Anchor dust to the
        // first point of contact, even as the body bounces and slides a little farther.
        Vector2 floorContact;
        float slideEndX;

        void ThrowBody(HitBeat beat,Vector2 push)
        {
            int target=beat.Hit.To;
            bool rival=target<0;
            ref var body=ref Body(target);
            if(!rival) strokes[target]=-1;
            body.Step=0;
            body.Pose=3;
            float side=Mathf.Abs(push.x)<.08f?(body.Left?1:-1):Mathf.Sign(push.x);
            body.Left=side>0;
            float scale=feedback==2?1:feedback==1?.57f:.22f;
            bool tiger=rival && game.Stage==2;
            float range=tiger?126:rival?170:194;
            float height=tiger?59:rival && game.Stage==1?75:93;
            var travel=scale*new Vector2(side*range*(.6f+.4f*Mathf.Abs(push.x)),push.y*57);
            if(!rival) {
                // A fighter near a rope should fall at that rope rather than disappear.
                float edge=body.Size*.49f+6;
                travel.x=Mathf.Clamp(body.Ground.x+travel.x,edge,1600-edge)-body.Ground.x;
                travel.y=Mathf.Clamp(body.Ground.y+travel.y,Ring.Back-12,764)-body.Ground.y;
            }
            if(!Street) ClearLanding(beat,body,travel,height*scale);
            floorContact=body.Ground+travel*.78f;
            slideEndX=body.Ground.x+travel.x;
            body.Ground+=travel*beat.Slide;
            body.Lift=height*scale*beat.Air;
            body.Tilt=-side*scale*((rival?14:24)*beat.Air+6*beat.Slide-9*beat.Slam);
            if(beat.Age<beat.Freeze && feedback>0) body.Tint=feedback==2?0xff9380:0xffd9c5;
        }

#if FESTIVAL_PROBE
        readonly Vector2[] arcStep=new Vector2[4];
#endif

        // Make room for the whole arc at take-off. Reacting to the current
        // position alone would let people switch sides halfway through a fall.
        void ClearLanding(HitBeat beat,Figure flyer,Vector2 travel,float height)
        {
            var h=beat.Hit;
            Vector2 start=flyer.Ground-Vector2.up*(flyer.Size*.52f);
            float step=Smooth(beat.Age/4.1f);
            for(int i=0;i<game.Count;i++) {
#if FESTIVAL_PROBE
                arcStep[i]=default;
#endif
                if(feedback==0 || i==h.To || i==h.From || i==h.Partner) continue;
                ref var f=ref cast[i];
                Vector2 delta=f.Ground-Vector2.up*(f.Size*.68f)-start;
                float room=h.To<0?f.Size*.28f+flyer.Size*.39f:(f.Size+flyer.Size)*.41f;
                if(Mathf.Abs(delta.x)>Mathf.Abs(travel.x)+room ||
                    Mathf.Abs(delta.y)>height+Mathf.Abs(travel.y)+room) continue;
                Vector2 direction=new Vector2(Mathf.Sign(delta.x),Mathf.Sign(delta.y));
                float dx=0,dy=0;
                bool close=false;
                // First flight, heel contact, short rebound, stop. Compute
                // the minimum free step along either axis from the same arc.
                for(int j=0;j<=8;j++) {
                    float t=j/6f;
                    float lift=j<=6?4*t*(1-t):j==7?HitBeat.Restitution*HitBeat.Restitution:0;
                    float slide=j<=6?.78f*t:j==7?.86f:1;
                    Vector2 d=delta-travel*slide+Vector2.up*(height*lift);
                    if(d.sqrMagnitude<room*room) close=true;
                    if(Mathf.Abs(d.y)<room)
                        dx=Mathf.Max(dx,Mathf.Sqrt(room*room-d.y*d.y)-d.x*direction.x);
                    if(Mathf.Abs(d.x)<room)
                        dy=Mathf.Max(dy,Mathf.Sqrt(room*room-d.x*d.x)-d.y*direction.y);
                }
                if(!close) continue;
                float edge=f.Size*.53f+10;
                float x=Mathf.Clamp(f.Ground.x+direction.x*dx,edge,1600-edge)-f.Ground.x;
                float y=Mathf.Clamp(f.Ground.y+direction.y*dy,Mathf.Max(Ring.Back,164+f.Size),754)-f.Ground.y;
                bool across=dx+3*(dx-Mathf.Abs(x))<=dy+3*(dy-Mathf.Abs(y));
                Vector2 shift=across?new Vector2(x,0):new Vector2(0,y);
                shift=Vector2.ClampMagnitude(shift,f.Size*(feedback==2?.94f:.45f));
                if(feedback==2 && f.Pose==0 && step>0 && step<1) {
                    float weight=Hop(step)*Mathf.Clamp01(shift.magnitude/70);
                    if(weight>.34f) f.Pose=1;
                    f.Lift+=weight*11;
                    f.Tilt+=weight*Mathf.Clamp(shift.x*.15f,-8,8);
                }
                shift*=step;
                f.Ground+=shift;
#if FESTIVAL_PROBE
                arcStep[i]=shift;
#endif
            }
        }

        // Use the fallen unit's material, independent of the attacker's
        // weapon or what the next street is about to spawn.
        int LandingStyle(HitBeat beat)
        {
            if(beat.Hit.To>=0) return -1;
            if(!OnNight) return game.Stage;
            int art=Street?Trip.UnitArt(contactUnit):Trip.Enemy;
            var material=RivalImpact.Agent(art);
            return material==MaterialHit.None?-1:3+(int)material;
        }

#if FESTIVAL_PROBE
        int shownLanding=-1;
#endif

        void LandingDust(HitBeat beat)
        {
#if FESTIVAL_PROBE
            shownLanding=-1;
#endif
            float t=beat.FloorAge/5.6f;
            if(!beat.Thrown || t<0 || t>=1 || feedback==0 || ShowingHistory) return;
            float size=Body(beat.Hit.To).Size;
            if(feedback==2 && beat.Hit.To<0) {
                int style=LandingStyle(beat);
                if(style>=0) {
                    float scale=Street?Mathf.Clamp(size/242,.53f,.78f):1;
                    ui.LandingPrint(style,floorContact,scale,t,1-Smooth((t-.47f)/.53f));
#if FESTIVAL_PROBE
                    shownLanding=style;
#endif
                    return;
                }
            }
            float fade=1-Smooth(t);
            float r=(size*.47f+(1-(1-t)*(1-t))*130)*(feedback==2?1:.79f);
            float x=floorContact.x,y=floorContact.y;
            ui.Oval(x,y,r*2,r*.39f,Ink,10*fade,.66f*fade);
            ui.Oval(x,y,r*2,r*.39f,Milk,6*fade,fade);
            if(feedback<2) return;
            for(int side=-1;side<=1;side+=2) {
                float h=(51+35*Hop(t))*fade;
                ui.Dust(x+side*(r*.53f),y+10,side,79+92*t,h,fade);
                ui.Dust(x+side*(r*.82f),y-4,side,57+85*t,h*.61f,.92f*fade);
            }
        }

        void LandingBurst(HitBeat beat)
        {
            if(!beat.Thrown || beat.Hit.To<0 || beat.FloorAge<0 || feedback!=2 || ShowingHistory) return;
            float t=beat.FloorAge/5.6f;
            if(t>=1) return;
            float fade=1-Smooth((t-.38f)/.62f);
            float size=Body(beat.Hit.To).Size;
            for(int i=0;i<8;i++) {
                float side=(i&1)==0?-1:1;
                float flight=t*(1+.065f*(i%4));
                float x=side*(size*(.22f+.04f*i)+(136+(i*47%87))*flight);
                float y=-9-(73+(i*69%101))*Hop(flight)+53*flight*flight;
                var p=floorContact+new Vector2(x,y);
                ui.Star(p,34+(i%3)*4,side*(36*i+180*t),fade);
            }
        }
    }
}
