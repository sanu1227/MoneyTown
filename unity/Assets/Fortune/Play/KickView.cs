using UnityEngine;
using static Sillyeok.Board;
using B=Sillyeok.NightKick;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int kickTossSeen,kickSeen,kickExtreme;
#endif
        static int KickTint(int face) => face==B.Rider || face==B.Toe || face==B.Lost?Coral:
            face==B.Orbit || face==B.Store?Mint:face==B.Office?Sun:Aqua;
        static string KickName(KickNote a) => B.Outcome(a.Id,a.Result);
        static string KickOdds(KickNote a) => B.Rate(a.Id,a.Result);
        static string KickLine(KickNote a)
        {
            switch(a.Result) {
                case B.Orbit: return "“지구 한 바퀴 돌고도 나보다 일찍 왔네.”";
                case B.Rider: return "“신발은 거기 있고 왜 내가 날아가?”";
                case B.Lost: return a.Delta>0?"“제 신발을 왜 드세요?”":"“배부르다고 반품했어.”";
                case B.Office:
                    switch(B.Dept(a.Id)) {
                        case 0:return "“대포에 그걸 넣으면 어떡해!”";
                        case 1:return "“깔창 밑에 약이 왜 있지?”";
                        case 2:return "“한 번 더요? 저 맨발인데요.”";
                        default:return "“착불은 미리 말해 줘야지!”";
                    }
                case B.Store:return a.Delta==0?"“팝콘 더 못 먹어.”":"“팝콘은 빼고 신발만 돌려줘.”";
                case B.Toe:return "“아야. 반대쪽 발에 꽂혔어.”";
                default:return a.Delta==0?"“신발만 잃었어.”":a.To<0?"“저기요, 그거 제 신발인데요.”":"“야, 그걸 왜 네가 받아!”";
            }
        }
        static string KickScore(KickNote a) => CallValue(a.To,a.Delta)+
            (a.Charge!=0?"   ·   합동기 "+Plus(a.Charge):"");
        static string KickInfo(KickNote a)
        {
            string change=a.Spill>0?"적 "+(a.Spill+1)+"마리 "+Plus(a.Delta):
                (a.To<0?"적":"팀")+" 체력 "+(a.Left-a.Delta)+" → "+a.Left;
            string extra=a.Blocked>0?"   방어 "+a.Blocked:a.Overflow>0?"   초과 "+a.Overflow:
                a.Aid>0?"   선회복 +"+a.Aid:"";
            return "기본 "+CallValue(a.Original,a.Raw)+"    ›    "+change+extra;
        }

        bool KickBanner(HitBeat beat)
        {
            if(!Street || !Trip.Kicks || beat.Recap) return false;
            var h=beat.Hit;
            bool flight=h!=null && B.Is(h.Source-1) && beat.Age<14;
            if(!flight && (!Trip.Flying(game) || Present-game.Latest.At<9)) return false;
            var a=flight?Trip.KickAt(Trip.Leg):default;
            if(flight && !a.Matches(h)) return false;
            bool landed=flight && beat.Landed;
            int owner=flight?a.Owner:game.Actor;
            int id=flight?a.Id:B.Id(Trip.Kits[owner]);
            int hue=landed?KickTint(a.Result):Sun;
            ui.Badge(419,91,762,94,Ink,14);
            ui.Badge(429,100,235,75,hue,7);
            ui.KickBoot(id,477,136,92,landed?-12:12);
            ui.Words(landed?B.Distance[a.Result]:B.Title,521,102,134,37,23,Ink);
            ui.Words(landed?KickOdds(a):B.Label(id),520,137,135,33,19,Ink);
            string who=Shorten(NameOf(owner),6);
            ui.Words(who+"   ·   "+(landed?KickName(a):"신발이 벗겨졌다!"),678,96,473,43,23,Milk);
            ui.Words(landed?KickScore(a):B.Paths[B.Dept(id)]+"   ·   적중 "+B.Rate(id,B.Aisle),
                678,137,473,42,24,landed?h.Blunder?Coral:Aqua:Sun);
#if FESTIVAL_PROBE
            if(landed) kickSeen=a.At; else if(!flight) kickTossSeen=game.Latest.At;
#endif
            return true;
        }

        Vector2 ShoeAim(Vector2 origin)
        {
            // Leave the runner's head free. Fly behind the cast if the
            // natural arc crosses someone else's lane.
            var aim=new Vector2(Mathf.Lerp(origin.x,800,.15f),Mathf.Max(263,origin.y-145));
            KeepStreetClear(false);
            labelSpace.Start(124,124,194);
            for(int i=0;i<=3;i++)
                labelSpace.Offer(aim.x-62,Mathf.Max(196,aim.y-62-47*i),0,i*60);
            return labelSpace.Cost<float.MaxValue?labelSpace.Best.center:aim;
        }
        void TossShoe(float tick)
        {
            if(!Street || feedback==0 || ShowingHistory || !Trip.Flying(game)) return;
            float age=tick-game.Latest.At-6;
            if(age<=0) return;
            int id=B.Id(Trip.Kits[game.Actor]);
            var origin=BagSpot(game.Actor);
            var end=ShoeAim(origin);
            float side=origin.x<800?1:-1;
            bool animate=feedback>1;
            float t=animate?Smooth(age/17):1;
            float arc=Hop(t);
            var p=Vector2.Lerp(origin+new Vector2(0,34),end,t);
            p.y=Mathf.Max(259,p.y-arc*65);
            p.x+=side*arc*38;
            if(animate && t>.04f && t<.90f) {
                var d=new Vector2(-side,1.15f);
                ui.Line(p+32*d,p+70*d,10,Ink,.9f);
                ui.Line(p+34*d,p+68*d,5,Sun);
                ui.Line(p+new Vector2(-57*side,20),p+new Vector2(-94*side,57),5,Milk);
            }
            ui.Oval(p.x,origin.y+59,79-arc*31,12,Ink,0,.36f);
            ui.KickBoot(id,p.x,p.y,(111+arc*33)*Smooth(age/4),side*(animate?360*t-18:0));
        }
        void FlyShoe(HitBeat beat,Vector2 to)
        {
            var a=Trip.KickAt(Trip.Leg);
            if(!a.Matches(beat.Hit) || beat.Landed) return;
            float t=beat.FlightProgress;
            var start=ShoeAim(BagSpot(a.Owner));
            var p=Vector2.Lerp(start,to,t);
            if(feedback>1) {
                p.y=Mathf.Max(215,p.y-56*Hop(t));
                ui.Line(Vector2.Lerp(start,p,.29f),p,12,Ink,.8f);
                ui.Line(Vector2.Lerp(start,p,.32f),p,6,Sun);
            }
            ui.KickBoot(a.Id,p.x,p.y,109+26*Hop(t),feedback>1?(to.x<start.x?-1:1)*t*238:0);
        }

        void ShoeBurst(HitBeat beat,Vector2 point)
        {
            if(!Street || feedback==0) { skyBounds=default; return; }
            var a=Trip.KickAt(Trip.Leg);
            if(!a.Matches(beat.Hit) || a.Result<B.Orbit) { skyBounds=default; return; }
            if(!PlaceSkyArt(a.At,point)) return;
            Rect slot=skyBounds;
            bool rider=a.Result==B.Rider;
            float t=feedback>1?Mathf.Clamp01(beat.Age/11):.48f;
            var c=slot.center;
            float radius=slot.width*.32f;
            if(!rider) ui.Globe(c.x,c.y,slot.width*.73f,9-27*t);
            float theta=t*Mathf.PI*2-.95f;
            var mark=rider?c+new Vector2(0,(.45f-t)*radius*1.76f):
                c+new Vector2(Mathf.Cos(theta),Mathf.Sin(theta))*radius;
            if(rider) {
                ui.Star(c,slot.width*.78f,21+t*73,.95f);
                float w=radius*1.9f;
                ui.Portrait(false,game.Players[a.Owner].Hero,mark.x-w*.5f,mark.y-w*.5f,w,false);
                ui.KickBoot(a.Id,c.x,c.y+radius,slot.width*.44f,5);
            } else ui.KickBoot(a.Id,mark.x,mark.y,slot.width*.46f,theta*Mathf.Rad2Deg+90);
#if FESTIVAL_PROBE
            kickExtreme=a.At;
#endif
        }
        static AudioClip KickCue(int result)
        {
            var pcm=new float[Hz*2/3];
            Note(pcm,0,92,.125f,.28f,1);
            Note(pcm,.013f,194,.079f,.19f,2);
            int count=result>=B.Orbit?6:result==B.Store?3:2;
            for(int i=0;i<count;i++) {
                float f=result==B.Orbit?262+i*174:result==B.Rider?932-i*156:
                    result==B.Toe?234-i*99:result==B.Store?494+i*165:result==B.Lost?518-i*182:
                    result==B.Office?641+i*295:318-i*122;
                Note(pcm,.048f+i*.077f,f,.145f,.19f,result==B.Rider || result==B.Toe?1:0);
            }
            return Clip(B.Title+" "+B.Names[result],pcm);
        }
    }
}
