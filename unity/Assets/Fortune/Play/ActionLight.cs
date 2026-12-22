using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal enum FloorSignal { Turn, Hurt, Recover, Stop, Trigger, Cancel, Full, RivalRecover }

    internal readonly partial struct DuoArt
    {
        // A pair of arrows points to the actor's feet. The recipient gets
        // a different silhouette for damage, healing, full health and blocks.
        internal void FloorMark(FloorSignal signal)
        {
            bool lead=signal==FloorSignal.Turn;
            bool rivalHeal=signal==FloorSignal.RivalRecover;
            int accent=lead || signal==FloorSignal.Trigger?Sun:signal==FloorSignal.Hurt?0xff694b:
                signal==FloorSignal.Recover?0x8cffac:rivalHeal?RivalCandy:signal==FloorSignal.Full?Milk:Sky;
            Vector2 At(int i,float r) {
                var p=circle[i%24];
                return new Vector2(61*p.x*r,11*p.y*r);
            }
            void Arc(DuoArt art,int i,float outer,float inner,int color) {
                art.Quad(At(i,outer),At(i+1,outer),At(i+1,inner),At(i,inner),color);
            }
            for(int i=0;i<24;i++) {
                Arc(this,i,1.26f,.61f,Ink);
                Arc(this,i,1.12f,.78f,accent);
            }
            for(int side=-1;side<=1;side+=2) {
                Vector2 p=new Vector2(63*side,-7);
                if(lead) {
                    Vector2 tip=p-new Vector2(20*side,0);
                    for(int j=0;j<2;j++) {
                        Vector2 end=tip+new Vector2((j==0?0:5)*side,0);
                        float w=j==0?32:24;
                        float h=j==0?13:9;
                        Quad(end,end+new Vector2(w*side,-h),end+new Vector2((w-4)*side,0),
                            end+new Vector2(w*side,h),j==0?Ink:Sun);
                    }
                } else {
                    if(rivalHeal) {
                        // The rival gets diamonds, even on a self-heal.
                        var diagonal=new Vector2(.707f,.707f);
                        Box(p,diagonal,11.8f,11.8f,Ink);
                        Box(p,diagonal,9.5f,9.5f,accent);
                    } else {
                        Disk(p,14,Ink);
                        Disk(p,11,accent);
                    }
                    var u=signal==FloorSignal.Hurt?new Vector2(.8f,.6f):Vector2.right;
                    if(signal==FloorSignal.Trigger) {
                        Box(p,Vector2.up,8,1.6f,Ink);
                        Box(p,new Vector2(.866f,.5f),8,1.6f,Ink);
                        Box(p,new Vector2(.866f,-.5f),8,1.6f,Ink);
                    } else if(signal==FloorSignal.Cancel) {
                        Box(p,new Vector2(.707f,.707f),8,2.2f,Ink);
                        Box(p,new Vector2(.707f,-.707f),8,2.2f,Ink);
                    } else if(signal==FloorSignal.Full) {
                        Heart(p,8.7f,Ink);
                    } else if(signal==FloorSignal.Stop) {
                        Box(p-Vector2.right*3,Vector2.up,6,1.65f,Ink);
                        Box(p+Vector2.right*3,Vector2.up,6,1.65f,Ink);
                    } else {
                        Box(p,u,8,2.5f,Ink);
                        if(signal==FloorSignal.Recover || rivalHeal) Box(p,Vector2.up,8,2.5f,Ink);
                    }
                }
            }
        }
    }

    public sealed partial class FestivalGame
    {
        bool CueUnit(int unit) => unit>=0 && unit<Trip.Units && (visibleUnits&(1<<unit))!=0 &&
            unitOpacity[unit]>.42f && streetHP[unit]>0;

        void ActionLights(HitBeat beat)
        {
            if(!TurnFight || visibleTurn.Position<0) return;
            int lead=visibleTurn.Actor,target=visibleTurn.Receiver;
            int source=lead<0?BossSlot:lead;
            int receiver=target<0?BossSlot:target;
            if(Street) {
                var contact=visibleTurn.Preparing?new StreetContact { By=Trip.Pack.Acting,To=-1 }:
                    Trip.Pack.Trail[beat.Index];
                if(lead<0) source=CueUnit(contact.By)?BossSlot+contact.By:-1;
                if(target<0) receiver=CueUnit(contact.To)?BossSlot+contact.To:-1;
            }
            bool landed=target>=-1 && receiver>=0;
            int partner=visibleTurn.Partner;
            // Never pick out the recipient before the contact. Include the
            // second employee in the same light during a joint attack.
            if(lead>=-1 && (source>=0 || partner>=0 || landed))
                LightParticipants(source,partner,landed?receiver:-1);
            if(lead>=-1 && source>=0 && (!landed || receiver!=source)) Accent(source,FloorSignal.Turn);
            if(partner>=0 && (!landed || partner!=receiver)) Accent(partner,FloorSignal.Turn);
            if(landed) Accent(receiver,ContactSignal(beat.Hit));
        }

        FloorSignal ContactSignal(Impact h)
        {
            if(h.Delta<0) return FloorSignal.Hurt;
            if(h.Delta>0) return h.To<0?FloorSignal.RivalRecover:FloorSignal.Recover;
            if(Cancelled(h)) return FloorSignal.Cancel;
            if(!OnNight || h.Overflow>0) return FloorSignal.Full;
            return h.Blocked==0 && h.Raw>=0?FloorSignal.Trigger:FloorSignal.Stop;
        }

        static float MarkWidth(float size,bool opponent) => Mathf.Clamp(size*1.42f,139,opponent?345:245);

        readonly Rect[] crewSignals=new Rect[4];
        Rect leftSignal,rightSignal;
        void Accent(int slot,FloorSignal sign)
        {
            var f=cast[slot];
            float w=MarkWidth(f.Size,slot>=BossSlot);
            ui.FloorMark(sign,f.Ground.x,f.Ground.y+3,w);
            if(slot<BossSlot) {
                // Shadows scroll with the stage. The nameplates stay in screen space.
                var center=f.Ground+ui.ArenaOffset+Vector2.up*3;
                float k=w/160;
                crewSignals[slot]=new Rect(center.x-w*.5f,center.y-22*k,w,37*k);
                return;
            }
            if(sign==FloorSignal.Turn) return;
            // Only reserve the two small symbols, leaving the centre of
            // the shadow free for a nearby name tag in a crowded arena.
            float unit=w/160,half=(sign==FloorSignal.RivalRecover?17:14)*unit+2;
            var p=f.Ground+ui.ArenaOffset+new Vector2(0,3-7*unit);
            leftSignal=new Rect(p.x-63*unit-half,p.y-half,2*half,2*half);
            rightSignal=new Rect(p.x+63*unit-half,p.y-half,2*half,2*half);
        }
    }
}
