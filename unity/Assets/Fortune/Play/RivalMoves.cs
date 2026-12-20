using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A different rival may be preparing a skill by the time a hit is
        // shown. The last turn also outlives the room's twelve-contact buffer.
        int MoveArt(Impact h)
        {
            if(h==null || h.Source!=C.Rival+1 || h.From>=0 || !OnNight ||
                (h.Order==0?h.Cause!=Technique.NightSpecial:h.Cause!=Technique.NightEffect)) return -1;
            int live=game.Hits.IndexOf(h);
            if(live>=h.Order) return MoveInChain(h,live,false);
            for(int i=turnJournal.Count-1;i>=h.Order;i--)
                if(ReferenceEquals(h,turnJournal[i])) return MoveInChain(h,i,true);
            return -1;
        }

        // Only consecutive strikes with the same root and known caster can
        // inherit a name. A woken trap or a missing older hit breaks the link.
        int MoveInChain(Impact h,int index,bool saved)
        {
            int unit=-1;
            for(int i=0;i<=h.Order;i++) {
                int k=index-h.Order+i;
                var part=saved?turnJournal[k]:game.Hits[k];
                if(part==null || part.Root!=h.Root || part.Order!=i || part.From>=0 ||
                    part.Source!=C.Rival+1 || part.Cause!=(i==0?Technique.NightSpecial:Technique.NightEffect))
                    return -1;
                if(Trip.Boss) continue;
                var line=saved?turnJournal.StreetAt(k):Trip.Pack.Trail[k];
                if(i==0) unit=line.Cast;
                if((uint)unit>=Trip.Units || line.By!=unit) return -1;
            }
            return Trip.Boss?Trip.Enemy:Trip.UnitArt(unit);
        }

        void RivalSeal(int id,float x,float y,float size,float tilt=0)
        {
            ui.Oval(x,y,size,size,Milk);
            ui.MoveStamp(id,x,y,size,tilt);
        }

        void RivalCard()
        {
            var n=Trip;
            int id=n.Boss?n.Enemy:n.UnitArt(streetInfo);
            bool hot=!n.Boss && Area("nightSpeciesNext",58,429,339,59);
            ui.Box(58,429,339,59,hot?Aqua:n.Boss?Ink:Sun,8);
            if(n.Boss) RivalSeal(id,91,459,49);
            else ui.MoveStamp(id,91,459,54);
            ui.Words(n.Boss?"보스 고유기":C.Stage[id],125,430,192,25,18,n.Boss?Sun:Indigo,Left);
            ui.Words(C.StageMove[id],124,453,198,34,25,n.Boss?Milk:Ink,Left);
#if FESTIVAL_PROBE
            moveListed=ui.LastDropText;
#endif
            if(!n.Boss) ui.Words((streetInfo+1)+" / 3  ›",314,434,77,48,21,Indigo);
            ui.Words(C.StageRule[id],69,495,322,129,24,Ink,TextAnchor.UpperLeft);
        }

        void MoveWindup(float wind)
        {
            var n=Trip;
            bool launch=n.Final && !n.Launched;
            int id=n.Boss?n.Enemy:(uint)n.Pack.Acting<n.Units?n.UnitArt(n.Pack.Acting):-1;
            if(id<0) return;
            string by=n.Boss?NameOf(-1):StreetTarget(n.Pack.Acting);
            float hop=feedback==2?Mathf.Sin(Mathf.Clamp01(wind/14f)*Mathf.PI):0;
            ui.Badge(474,88,652,62,Ink,10);
            ui.Box(481,95,246,48,Sun,7);
            ui.Words(by,492,94,224,48,24,Ink);
            if(launch) {
                ui.Words("급출발    ·    자해 확률 "+n.CrashChance+"%",737,93,373,49,24,White);
            } else {
                RivalSeal(id,768,119,46+7*hop,11*hop);
                ui.Words(C.StageMove[id],802,92,212,50,27,White,Left);
            }
#if FESTIVAL_PROBE
            moveAnnounced=ui.LastDropText;
#endif
            if(!launch) ui.Words("준비 중",1011,94,96,48,21,Sun,Right);
        }

        void FlyMove(int id,HitBeat beat,Vector2 from,Vector2 to)
        {
            float t=beat.FlightProgress,side=from.x<to.x?1:-1;
            float size=(beat.Heavy?84:70)*(1+.18f*Hop(t));
            var p=Vector2.Lerp(from,to,t)+Vector2.down*(PathBend(beat,from,to)*Hop(t)*.5f);
            if(beat.Hit.From==beat.Hit.To) {
                side=from.x<800?1:-1;
                p.x+=side*(64+30*Hop(t));
                p.y-=55*Hop(t);
            }
            // Clear the point of contact for the splash and damage number.
            if(beat.Landed) return;
            ui.MoveStamp(id,Mathf.Clamp(p.x,54,1546),Mathf.Clamp(p.y,197,737),size,side*(t*76-43));
        }
    }
}
