using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // Draw behind the crew in the coordinate system of the raised prop.
    // All four cues pull in, leaving the expanding shapes for actual hits.
    internal readonly partial struct DuoArt
    {
        public void ReadyArt(int hero,float side,float t)
        {
            float pull=1-t;
            var axis=new Vector2(side,0);
            if(hero==0) {
                // Three compression marks fold down onto the star on the hammer.
                for(int i=-1;i<=1;i++) {
                    var u=UnitTurn(axis,side*(-2.76f+i*.68f));
                    float rise=1-Mathf.Abs(i)*.21f;
                    float reach=22+22*pull*pull;
                    var p=u*reach;
                    PaperRay(p,u,26*rise,8,Ink);
                    PaperRay(p+u*4,u,17*rise,4.5f,i==0?Sun:White);
                }
                Glint(new Vector2(-side*21,-10),5+11*t);
            } else if(hero==1) {
                // A pair of beamed quavers travels toward the tambourine.
                var c=new Vector2(side*(27+11*pull),-8-13*pull);
                for(int layer=0;layer<2;layer++) {
                    int pen=layer==0?Ink:Electric;
                    float edge=layer==0?2:0;
                    for(int note=0;note<2;note++) {
                        var p=c+new Vector2(side*16*note,-4*note);
                        Disk(p,6.6f+edge,pen,2);
                        Box(p+new Vector2(side*4,-10),axis,2.1f+edge,10+edge,pen);
                    }
                    Box(c+new Vector2(side*12,-21),new Vector2(side,-.25f).normalized,10+edge,3+edge,pen);
                }
                InkArc(Vector2.zero,axis,22,21,.25f*side,1.66f*side,4,Ink);
                InkArc(Vector2.zero,axis,22,21,.25f*side,1.66f*side,2,White);
            } else if(hero==2) {
                // Separate little parabolas, with the nearest kernel dropping last.
                for(int i=0;i<3;i++) {
                    float u=Mathf.Clamp01((t+.18f-.13f*i)/1.11f);
                    float height=(i==1?34:19)*4*u*(1-u);
                    float drift=(i-1)*(16+6*pull)-7*pull;
                    Kernel(new Vector2(drift*side,-14-height),i==1?11:8);
                }
            } else {
                // Twin sole treads curl under the lifted sneaker.
                for(int i=0;i<2;i++) {
                    float radius=23+12*i+14*pull;
                    float a=(.08f-.64f*t+.37f*i)*side;
                    InkArc(Vector2.zero,axis,radius,radius*.94f,a,2.23f*side,5.4f,Ink);
                    InkArc(Vector2.zero,axis,radius,radius*.94f,a,2.23f*side,2.9f,i==0?White:0xff95fe);
                }
                Glint(new Vector2(side*24,7-15*t),7+6*t);
            }
        }
    }

    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int raisedProps;
#endif
        void ReadyProps(HitBeat beat,float wind)
        {
#if FESTIVAL_PROBE
            raisedProps=0;
#endif
            if(feedback!=2 || ShowingHistory) return;
            var h=beat.Hit;
            // Hold the accent across the snapshot boundary. Hand it off to
            // the existing outgoing trail half a tick after the launch.
            if(h!=null && beat.Age<0) {
                float after=beat.Age+HitBeat.Flight;
                if(after>=.5f || h.From<0 || h.Order!=0 || h.Cause==Technique.Overtime) return;
                float t=1+Mathf.Min(0,after)*.5f;
                float fade=1-Smooth(2*after);
                PrimeProp(h.From,h.Verb,t,fade);
                if(h.Partner>=0) PrimeProp(h.Partner,h.PartnerVerb,t,fade);
                return;
            }
            if(!TurnFight || game.Between || game.Streak!=0 || game.Actor<0 || wind>=4.5f ||
                game.Cause==Technique.Overtime || beat.Recap) return;
            float load=Mathf.Clamp01(1-wind/4.5f);
            PrimeProp(game.Actor,game.Verb,load,1);
            if(game.Partner>=0) PrimeProp(game.Partner,game.PartnerVerb,load,1);
        }

        void PrimeProp(int seat,int verb,float t,float fade)
        {
            var f=cast[seat];
            if(verb<5 || verb>8 || f.Pose!=4 || t<=0 ||
                (game.Turn?.Kind==Surprise.Mask && game.Turn.Star==seat)) return;
            int hero=game.Players[seat].Hero;
            var tip=WeaponPoint(f,hero);
            float scale=f.Size/144;
            float alpha=Smooth(t*3.4f)*fade;
            var hue=SparkColors.For(hero);
            ui.LightStage(tip,f.Ground,f.Size,hue,(.09f+.45f*t)*alpha,0,0,t,.18f*t*alpha,false);
            ui.ReserveSparks().Charge(tip,f.Ground,scale,hue,t,alpha,verb,f.Left?-1:1);
            ui.PropCue(tip,scale,hero,f.Left?-1:1,f.Tilt,t,alpha);
#if FESTIVAL_PROBE
            raisedProps|=1<<seat;
#endif
        }
    }
}
