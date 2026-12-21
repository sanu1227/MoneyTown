using UnityEngine;
using static Sillyeok.Board;
using D=Sillyeok.NightDodge;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int catchSeen,throwSeen,planetSeen;
#endif
        static int ThrowHue(int result) => result==D.Ref || result==D.Meteor?Coral:
            result==D.Bank?Sun:result>=D.Bench?Mint:Aqua;
        static string DodgeName(DodgeNote a) => D.Outcome(a.Id,a.Result);
        static string DodgeRate(DodgeNote a) => D.Rate(a.Result,D.Match(a.Id));
        static string DodgeLine(DodgeNote a)
        {
            switch(a.Result) {
                case D.Moon: return "“달 따다 준다며. 진짜였어?”";
                case D.Meteor: return "“야, 그거 공 아니잖아!”";
                case D.Bench: return "“관중석에서 왜 뛰어와!”";
                case D.Ref: return "“저 아직 공도 안 놨는데요?”";
                case D.Bank: return a.To<0?"“벽도 한 명으로 쳐 줘?”":"“벽은 저쪽 편인가 봐.”";
                default: return a.To<0?a.Raw>0?"“적이 고맙대.”":"“받자마자 던졌어!”":
                    a.Raw<0?"“준 사람한테 돌려줬지.”":a.Delta==0?"“이미 배불러.”":"“간식인 줄 알았어.”";
            }
        }
        string ThrowPair(int pitcher,int catcher) => Shorten(NameOf(pitcher),6)+"  →  "+Shorten(NameOf(catcher),6);
        static string ThrowScore(DodgeNote a)
        {
            string guard=a.ShieldGain>0?"   ·   "+(a.Result==D.Meteor?"적":"팀")+" 방어막 +"+a.ShieldGain:"";
            return CallValue(a.To,a.Delta)+guard;
        }
        bool DodgeBanner(HitBeat beat)
        {
            if(!Street || !Trip.Dodges || beat.Recap) return false;
            var h=beat.Hit;
            bool flight=h!=null && D.Is(h.Source-1) && beat.Age<14;
            if(!flight && (!Trip.Returning(game) || Present-game.Latest.At<9)) return false;
            var a=flight?Trip.DodgeAt(Trip.Leg):default;
            if(flight && !a.Matches(h)) return false;
            bool landed=flight && beat.Landed;
            int pitcher=flight?a.Pitcher:game.Latest.From,catcher=flight?a.Owner:game.Actor;
            int id=flight?a.Id:D.Id(Trip.Kits[pitcher],Trip.Kits[catcher]);
            int hue=landed?ThrowHue(a.Result):Sun;
            ui.Badge(428,91,744,94,Ink,14);
            ui.Badge(438,100,246,75,hue,7);
            ui.CourtBall(id,483,137,86,landed?-8:8);
            ui.Words(landed?DodgeName(a):D.Title,524,102,151,36,21,Ink);
            ui.Words(landed?DodgeRate(a):D.Label(id),524,137,151,34,20,Ink);
            ui.Words(landed?Shorten(NameOf(catcher),6)+"   "+DodgeLine(a):
                ThrowPair(pitcher,catcher)+"   ·   잡았다!",692,96,459,44,22,White);
            string info=landed?ThrowScore(a):D.Throws[D.Coat(id)]+"   "+D.Rate(D.Return,D.Match(id))+
                (D.Match(id)?"   ·   같은 부서":"");
            ui.Words(info,692,137,459,42,24,landed?h.Blunder?Coral:Aqua:Sun);
#if FESTIVAL_PROBE
            if(landed) throwSeen=a.At; else if(!flight) catchSeen=game.Latest.At;
#endif
            return true;
        }

        void PassBall(float tick)
        {
            if(!Street || feedback==0 || ShowingHistory || !Trip.Returning(game)) return;
            var first=game.Latest;
            float age=tick-first.At-5;
            if(age<=0) return;
            int id=D.Id(Trip.Kits[first.From],Trip.Kits[game.Actor]);
            bool animate=feedback>1;
            float t=animate?Mathf.Clamp01(age/10):1;
            Vector2 start=BagSpot(first.From),end=BagSpot(game.Actor);
            Vector2 p=Vector2.Lerp(start,end,t);
            float dir=end.x<start.x?-1:1;
            p.y=Mathf.Max(237,p.y-Hop(t)*92);
            float squeeze=animate?.18f*Hop((age-10)/4):0;
            float pop=animate?Hop((age-14)/6):0;
            if(animate && t<1) {
                Vector2 d=(end-start).normalized;
                ui.Line(p-106*d,p-32*d,14,Ink,.8f);
                ui.Line(p-102*d,p-36*d,6,Sun);
            }
            ui.Oval(p.x,p.y+52,86+44*squeeze,13,Ink,0,.39f);
            float fade=Smooth(age/4);
            ui.CourtBall(id,p.x,p.y-pop*34,fade*(108+Hop(t)*30+pop*11),
                dir*(animate?(t-1)*190+pop*17:0),fade,squeeze);
        }
        void FlyBall(HitBeat beat,Vector2 to)
        {
            var a=Trip.DodgeAt(Trip.Leg);
            if(!a.Matches(beat.Hit) || beat.Landed) return;
            Vector2 start=BagSpot(a.Owner);
            float t=beat.FlightProgress;
            Vector2 p=Vector2.Lerp(start,to,t);
            p.y-=Hop(t)*(a.Owner==a.To?130:62);
            if(a.Owner==a.To) p.x+=Hop(t)*(start.x<800?98:-98);
            ui.CourtBall(a.Id,p.x,p.y,112+26*Hop(t),(to.x>=start.x?1:-1)*t*186);
        }
        Rect skyBounds;
        int skyBeat=-1;
        Rect SkySlot(Vector2 point)
        {
            float side=point.x<800?1:-1;
            for(float size=190;size>=118;size-=36) {
                labelSpace.Start(size,size,196);
                float top=Mathf.Clamp(point.y-size*.83f,198,GaugeLimit-size-5);
                for(int i=0;i<=8;i++) {
                    float y=top+((i+1)/2)*(i%2==1?48:-48);
                    labelSpace.Offer(point.x+side*158-size/2,y,0,Mathf.Abs(y-top));
                    labelSpace.Offer(point.x-side*158-size/2,y,0,Mathf.Abs(y-top)+48);
                }
                if(labelSpace.Cost<360 || size==118 && labelSpace.Cost<float.MaxValue) return labelSpace.Best;
            }
            return default;
        }
        bool PlaceSkyArt(int at,Vector2 point)
        {
            var previous=skyBounds;
            skyBounds=default;
            KeepStreetClear(true);
            if(skyBeat==at && previous.width>0) {
                labelSpace.Start(previous.width,previous.height,196);
                labelSpace.Offer(previous.x,previous.y,0,0);
                if(labelSpace.Cost==0) skyBounds=previous;
            }
            if(skyBounds.width==0) skyBounds=SkySlot(point);
            skyBeat=at;
            return skyBounds.width>0;
        }
        void CourtBurst(HitBeat beat,Vector2 point)
        {
            if(!Street || feedback==0) { skyBounds=default; return; }
            var a=Trip.DodgeAt(Trip.Leg);
            if(!a.Matches(beat.Hit) || a.Result<D.Moon) { skyBounds=default; return; }
            if(!PlaceSkyArt(a.At,point)) return;
            bool moon=a.Result==D.Moon;
            float t=Smooth((beat.Age-4)/8);
            var c=skyBounds.center;
            float size=skyBounds.width*(.88f-.55f*t);
            float tilt=feedback>1?(moon?1:-1)*7*Hop(beat.Age/12):0;
            ui.SkyBall(moon,c.x,c.y,size,tilt,1-t);
#if FESTIVAL_PROBE
            planetSeen=a.At;
#endif
        }

        static AudioClip CourtCue(int result)
        {
            var pcm=new float[Hz*3/5];
            // Rubber contact, a separate second bounce off the wall, a
            // whistle for a foul, and a short rise/fall for the two planets.
            Note(pcm,0,123,.13f,.29f,1);
            Note(pcm,0,245,.09f,.18f,2);
            if(result==D.Bank) Note(pcm,.125f,201,.166f,.32f,1);
            if(result==D.Ref) {
                Note(pcm,.073f,1470,.143f,.20f);
                Note(pcm,.111f,1661,.257f,.17f);
            }
            if(result>=D.Bench) for(int i=0;i<4;i++) {
                float pitch=result==D.Meteor?376-89*i:result==D.Moon?587+232*i:348+116*i;
                Note(pcm,.059f+i*.074f,pitch,.211f,.205f,result==D.Meteor?1:0);
            }
            return Clip(D.Title+" "+D.Names[result],pcm);
        }
    }
}
