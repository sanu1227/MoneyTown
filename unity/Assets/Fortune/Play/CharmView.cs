using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using Ch=Sillyeok.NightCharm;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int jingleAt,claspAt,mascotAt;
#endif
        // The old rival is enamelled into the pendant. Small sizes keep
        // only the face, metal edge and hanging loop.
        void CharmPin(int zone,float x,float y,float size,float tilt=0,float alpha=1) =>
            CharmPin(ui,zone,x,y,size,tilt,alpha);
        static void CharmPin(Board ui,int zone,float x,float y,float size,float tilt,float alpha=1)
        {
            int art=Ch.Art(zone);
            float rot=-tilt*Mathf.Deg2Rad;
            float dx=-Mathf.Sin(rot)*size,dy=Mathf.Cos(rot)*size;
            float u=x+dx*.102f,v=y+dy*.102f;
            float loopX=x-dx*.327f,loopY=y-dy*.327f;
            ui.Oval(loopX,loopY,size*.358f,size*.358f,Ink,size*.102f,alpha);
            ui.Oval(loopX,loopY,size*.307f,size*.307f,Sun,size*.048f,alpha);
            ui.Oval(u,v,size*.825f,size*.825f,Ink,0,alpha);
            ui.Oval(u,v,size*.762f,size*.762f,Sun,0,alpha);
            ui.Oval(u,v,size*.664f,size*.664f,Indigo,0,alpha);
            if(size>76) {
                ui.Oval(u,v,size*.710f,size*.710f,Ink,size*.019f,alpha);
                ui.Oval(u-size*.23f,v-size*.265f,size*.06f,size*.06f,Milk,0,alpha);
                ui.Oval(u+size*.23f,v+size*.265f,size*.06f,size*.06f,0xe18124,0,alpha);
            }
            ui.Rival(art,u,v+size*.268f,size*.592f,size*.583f,false,alpha,tilt,rim:size*.013f);
        }
        static int CharmHue(int result) => result==Ch.Reverse || result==Ch.Overtime?Coral:
            result==Ch.Refund?Mint:result>=Ch.Giant?Sun:Aqua;
        static string CharmName(CharmNote a) => a.Result==Ch.Forward?Ch.Names[a.Zone]:Ch.FacesText[a.Result];
        bool PreviousWin(int leg) => Trip.WinnerAt(leg*4-1)==1;
        string CharmRate(CharmNote a) => Ch.Rate(PreviousWin(a.Leg),a.Result);
        static string CharmLine(CharmNote a) => a.Result==Ch.Dismiss?"“저쪽도 퇴근시켰어!”":
            a.Result==Ch.Overtime?"“우리 오늘 여기서 자?”":
            a.Result==Ch.Giant?(a.To<0?"“아까 그분, 우리 편이야?”":"“사장님이 왜 가방에서 나와!”"):
            a.Result==Ch.Refund?"“교통비는 실비 처리래.”":
            a.Result==Ch.Reverse?(a.To<0?"“쟤한테 팁을 왜 줘?”":"“잠깐, 거꾸로 달았어!”"):
            a.To<0?"“기념품으로 한 대 더!”":a.To==a.Owner?"“이거 사길 잘했다.”":"“야, 이거 네 거야!”";
        bool CharmBanner(HitBeat beat)
        {
            if(!OnNight || !Trip.Boss || !Trip.Charms || beat.Recap) return false;
            var h=beat.Hit;
            bool flight=h!=null && Ch.Is(h.Source-1) && beat.Age<14;
            if(!flight && (!Trip.Jingling(game) || Present-game.Latest.At<10)) return false;
            var a=flight?Trip.CharmAt(Trip.Leg):default;
            bool landed=flight && beat.Landed;
            int owner=flight?a.Owner:game.Actor,zone=Trip.Zones[Trip.Leg-1];
            int fee=flight?a.Fee:-game.Latest.Delta;
            string label=landed?Ch.FacesText[a.Result]:Ch.Title;
            string odds=landed?CharmRate(a):"할증 −"+fee;
            int hue=landed?CharmHue(a.Result):Sun;
            ui.Badge(428,91,744,94,Ink,14);
            ui.Badge(438,100,229,75,hue,7);
            CharmPin(zone,480,135,81,landed?-6:6);
            ui.Words(label,521,102,138,36,22,Ink);
            ui.Words(odds,521,137,138,34,20,Ink);
            ui.Words(Shorten(NameOf(owner),6)+"   "+(landed?CharmLine(a):"“가방에서 소리 나.”"),679,96,473,43,22,White);
            string title=landed?StrikeTarget(h)+"  "+StrikeValue(h)+(a.Raw!=a.Delta?"    (기본 "+Plus(a.Raw)+")":""):
                Ch.Names[zone]+"   ×   "+C.Family[Ch.Ring(Trip.Kits[owner])];
            ui.Words(title,679,138,473,41,24,landed?h.Blunder?Coral:Aqua:Sun);
#if FESTIVAL_PROBE
            if(landed) claspAt=h.At;
            else if(!flight) jingleAt=game.Latest.At;
#endif
            return true;
        }

        void LiftPendant(float tick)
        {
            if(!OnNight || feedback==0 || ShowingHistory || !Trip.Jingling(game)) return;
            float age=tick-game.Latest.At-7;
            if(age<=0) return;
            float t=Smooth(age/8),angle=feedback>1?Mathf.Cos(age*.51f)*19:0;
            var p=BagSpot(game.Actor);
            CharmPin(Trip.Zones[Trip.Leg-1],p.x+angle*1.2f,p.y,102*t,angle,t);
        }
        void FlyPendant(HitBeat beat,Vector2 to)
        {
            var h=beat.Hit;
            var a=Trip.CharmAt(Trip.Leg);
            if(!a.Matches(h)) return;
            var start=BagSpot(a.Owner);
            float t=beat.FlightProgress,rise=Hop(t),side=start.x<800?1:-1;
            var p=Vector2.Lerp(start,to,t);
            p.y-=rise*(a.Owner==a.To?99:60);
            if(a.Owner==a.To) p.x+=rise*side*83;
            if(!beat.Landed) CharmPin(a.Zone,p.x,p.y,97+rise*45,(t-.5f)*side*66);
        }

        // Keep the visitor in front of the cast, beside the impact, until
        // it springs back into the pendant. Never announce a face in flight.
        void PendantBurst(HitBeat beat,Vector2 point)
        {
            if(!OnNight || !Ch.Is(beat.Hit.Source-1) || feedback==0 || beat.Age>10) return;
            var a=Trip.CharmAt(Trip.Leg);
            if(!a.Matches(beat.Hit) || a.Result!=Ch.Giant) return;
            float side=a.To<0?(BagSpot(a.Owner).x<800?-1:1):point.x<800?1:-1;
            float settle=Smooth((beat.Age-4)/6);
            float spring=feedback>1?Hop(Mathf.Clamp01(beat.Age/9)):0;
            float scale=1-settle;
            float x=point.x+side*((a.To<0?145:214)+36*spring+67*settle);
            float bottom=Mathf.Clamp(point.y+(a.To<0?103:-46)-50*spring-45*settle,391,532);
            if(scale>.03f) {
                float size=(171+spring*26)*scale;
                ui.Oval(x,bottom+6,size*.9f,size*.147f,Ink,0,.58f*scale);
                ui.Rival(Ch.Art(a.Zone),x,bottom,size*1.15f,size,side<0,1,
                    side*(feedback>1?12-28*spring:0),rim:4);
            }
            if(settle>.42f) CharmPin(a.Zone,x,bottom-45,78,side*14,(1-settle)*1.4f);
#if FESTIVAL_PROBE
            mascotAt=a.At;
#endif
        }

        static AudioClip CharmCue(int result)
        {
            bool down=result==Ch.Reverse || result==Ch.Overtime;
            bool rare=result>=Ch.Giant;
            var pcm=new float[rare?Hz*3/5:Hz/3];
            // Two short metal clicks and an inharmonic ringing edge.
            for(int i=0;i<2;i++) {
                float onset=.04f*i;
                float hz=(down?1-i*.27f:.74f+i*.26f)*(result==Ch.Refund?1440:1080);
                Note(pcm,onset,hz,.17f,.22f);
                Note(pcm,onset,hz*2.31f,.083f,.11f,2);
            }
            if(result==Ch.Refund) Note(pcm,.112f,1920,.158f,.18f);
            if(rare) for(int i=0;i<3;i++) {
                float hz=result==Ch.Giant?146.8f:down?437-105*i:587+293*i;
                Note(pcm,.126f+.096f*i,hz,.231f,.22f,1);
            }
            return Clip(Ch.Title+" "+Ch.FacesText[result],pcm);
        }
    }
}
