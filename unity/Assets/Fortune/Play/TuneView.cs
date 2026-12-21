using UnityEngine;
using static Sillyeok.Board;
using T=Sillyeok.NightTune;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if FESTIVAL_PROBE
        int tuneHot,tuneDone,tuneBox;
#endif
        static bool IsMachineCode(int code) => NightTune.Is(code) || code>=C.MachineBase && code<C.Rival;
        static string TuneRate(TuneNote a) => T.Rate(a.Id,a.Result);
        static string TuneName(TuneNote a) => T.Outcome(a.Id,a.Result);
        static int TuneHue(int result) => result==T.Stock?Milk:result==T.Evict || result==T.Warranty?Mint:
            result==T.Fired || result==T.Cross?Coral:result==T.Hat?Sun:Aqua;
        static string TuneNumbers(TuneNote a) => "순정 "+CallValue(a.Input,a.Power)+"   ›   수리 "+CallValue(a.Original,a.Raw);
        static string TuneActual(TuneNote a)
        {
            string extra=a.Blocked>0?"   방어 "+a.Blocked:a.Overflow>0?"   초과 "+a.Overflow:
                a.Aid>0?"   선회복 +"+a.Aid:"";
            return "적용   "+(a.To<0?"보스":"팀")+" "+(a.Left-a.Delta)+" → "+a.Left+
                extra+(a.Charge!=0?"   합동기 "+Plus(a.Charge):"");
        }
        static string TuneQuip(TuneNote a)
        {
            switch(a.Result) {
                case T.Stock:return "“고쳤어. 원래 이랬다고?”";
                case T.Cross:return a.Input<0?"“빨간 선이 이쪽 맞지?”":"“일단 플러그를 거꾸로 꽂아 봤어.”";
                case T.Warranty:return "“영수증 챙기길 잘했다.”";
                case T.Evict:return "“보스님, 택배 기사님이 찾으세요.”";
                case T.Fired:return "“반품 주소에 우리 집 쓴 사람 누구야?”";
                case T.Machine:
                    switch(T.Device(a.Id)) {
                        case 0:return "“멈춰! 컵이 하나밖에 없어!”";
                        case 1:return "“한 장이요. 한 장만 달라고요!”";
                        case 2:return "“결제는 누가 했는데?”";
                        case 3:return "“강풍 위에 태풍이 있었어?”";
                        default:return "“은박지 빼라니까!”";
                    }
                case T.Crew:return a.Charge>0?"“일단 배터리부터 바꿔 봤어.”":"“출장비는 누구한테 받아?”";
                default:
                    switch(T.Head(a.Id)) {
                        case 6:return "“어, 충전되네. 내 몸이.”";
                        case 10:return "“오백 원 삼켰어.”";
                        case 13:return "“나사 하나가 왜 남지?”";
                        case 14:return "“설명서가 같이 날아갔어!”";
                        case 15:return "“새벽에 먹어야 맛있지.”";
                        default:return "“내 모자부터 돌려줘.”";
                    }
            }
        }
        string RepairPair(int owner,int mate) => Shorten(NameOf(owner),5)+" × "+Shorten(NameOf(mate),5);

        // Don't read the replacement, updated charge or actual destination
        // until the same frame that reveals the impact.
        bool TuneBanner(HitBeat beat)
        {
            if(!HaveTools || !Trip.Boss || beat.Recap) return false;
            var h=beat.Hit;
            bool moving=h!=null && T.Is(h.Source-1) && beat.Age<15;
            if(!moving && (!Trip.Tuning(game) || Present-game.Latest.At<8)) return false;
            var a=moving?Trip.TuneAt(Trip.Leg):default;
            if(moving && !a.Matches(h)) return false;
            int owner=moving?a.Owner:game.Actor,mate=moving?a.Mate:game.Latest.Partner;
            bool revealed=moving && beat.Landed;
            int hue=revealed?TuneHue(a.Result):Sun;
            ui.Badge(419,91,762,94,Ink,14);
            ui.Badge(429,100,244,75,hue,7);
            ui.RepairUnit(Trip.Machine,475,137,81,revealed?7:-7);
            string tag=!revealed?T.Title:a.Result>=T.Cross?C.Machine[Trip.Machine]:T.Jobs[a.Result];
            ui.Words(tag,515,102,151,36,22,Ink);
            string chance=!revealed?C.Machine[Trip.Machine]:a.Result>=T.Evict?"10억 분의 1":TuneRate(a);
            ui.Words(chance,511,137,156,35,19,Ink);
            ui.Words(RepairPair(owner,mate)+(revealed?"    ·    "+TuneName(a):"    ·    수리 중"),
                680,94,481,46,23,Milk);
            string meter=revealed && a.Charge!=0?"   합동기 "+Plus(a.Charge):"";
            ui.Words(revealed?CallValue(a.Input,a.Power)+"   ›   "+CallValue(a.To,a.Delta)+meter:
                C.Label(Trip.Kits[owner].Items[7])+"   +   "+NightWork.Dept[NightWork.Department(Trip.Kits[mate].Items[5]/C.PerFamily)],
                678,136,483,42,24,revealed?h.Blunder?Coral:Aqua:Sun);
#if FESTIVAL_PROBE
            if(revealed) tuneDone=a.At; else if(!moving) tuneHot=game.Latest.At;
#endif
            return true;
        }

        void PassMachine(float tick)
        {
            if(!OnNight || feedback==0 || ShowingHistory || !Trip.Tuning(game)) return;
            float age=tick-game.Latest.At-6;
            if(age<=0) return;
            float t=feedback>1?Smooth(age/11):1,arc=Hop(t);
            var p=Vector2.Lerp(BagSpot(game.Actor),BagSpot(game.Latest.Partner),t);
            p.y=Mathf.Max(244,p.y-arc*104);
            ui.RepairUnit(Trip.Machine,p.x,p.y,104*Smooth(age/4)+20*arc,feedback>1?30*(t-.5f):0);
        }
        void FlyMachine(HitBeat beat,Vector2 to)
        {
            var a=Trip.TuneAt(Trip.Leg);
            if(!a.Matches(beat.Hit) || beat.Landed) return;
            float t=beat.FlightProgress,hop=Hop(t);
            var start=BagSpot(a.Mate);
            var p=Vector2.Lerp(start,to,t);
            if(feedback>1) {
                p.y=Mathf.Max(234,p.y-61*hop);
                ui.Line(Vector2.Lerp(start,p,.53f),p,12,Ink,.65f);
                ui.Line(Vector2.Lerp(start,p,.57f),p,6,Sun);
            }
            ui.RepairUnit(Trip.Machine,p.x,p.y,104+29*hop,feedback>1?15+t*132:0);
        }

        // The parcel sticker only uses an empty piece of the arena. Never
        // cover the number, the clerk or the rival the ticket just evicted.
        void ReturnParcel(HitBeat beat,Vector2 point)
        {
            if(!HaveTools || feedback==0 || !Trip.Boss) return;
            var a=Trip.TuneAt(Trip.Leg);
            if(!a.Matches(beat.Hit) || a.Result<T.Warranty) return;
            labelSpace.Reset();
            for(int i=0;i<game.Count;i++) labelSpace.Block(GaugeBody(i));
            labelSpace.Block(GaugeBody(BossSlot));
            labelSpace.Block(new Rect(0,GaugeLimit,1600,315));
            if(numberRect.width>0) labelSpace.Block(numberRect);
            float sign=point.x<800?1:-1;
            var slot=SkySlot(point+new Vector2(sign*76,0));
            if(slot.width<118) return;
            var c=slot.center;
            float t=feedback==1?.5f:Mathf.Clamp01(beat.Age/13);
            float f=feedback==1?1:Smooth(t*6)*(1-Smooth((t-.78f)*5));
            if(f<.15f) return;
            float arc=Hop(t);
            float r=slot.width*f*.46f;
            float lift=feedback==1?0:Mathf.Sin(t*6)*r*.065f;
            float x=c.x,y=c.y+lift;
            bool gift=a.Result==T.Warranty, enemy=a.Result==T.Evict;
            ui.Oval(x,y+r*.79f,1.58f*r,.21f*r,Ink,0,.5f);
            ui.Box(x-.84f*r,y-.32f*r,1.68f*r,r,Ink,7*f);
            ui.Box(x-.77f*r,y-.26f*r,1.54f*r,.86f*r,0xc07640,5*f);
            float head=y-r*(.22f+.23f*arc);
            if(enemy) ui.Rival(Trip.Enemy,x,head+.68f*r,1.3f*r,.93f*r,false,1,-6,rim:2);
            else ui.Portrait(gift,game.Players[gift?a.Mate:a.Owner].Hero,x-.59f*r,head-.52f*r,1.18f*r,false);
            ui.Box(x-.84f*r,y+.01f*r,1.68f*r,.74f*r,Ink,6*f);
            ui.Box(x-.78f*r,y+.08f*r,1.56f*r,.60f*r,gift?Mint:0xffb54d,4*f);
            ui.Box(x-.11f*r,y+.08f*r,.22f*r,.60f*r,Milk,2*f);
            ui.Badge(x-.52f*r,y+.13f*r,1.04f*r,.50f*r,gift?Indigo:Berry,5*f);
            ui.Words(gift?"무상":"착불",x-.49f*r,y+.11f*r,.98f*r,.52f*r,Mathf.Max(12,Mathf.RoundToInt(.34f*r)),White);
#if FESTIVAL_PROBE
            tuneBox=a.At;
#endif
        }

        static AudioClip TuneCue(int result)
        {
            var pcm=new float[Hz*2/3];
            Note(pcm,0,124,.079f,.24f,1);
            Note(pcm,.032f,837,.048f,.11f,2);
            int count=result>=T.Warranty?5:result==T.Stock?1:3;
            for(int i=0;i<count;i++) {
                float f=result==T.Fired?780-i*138:result==T.Evict?392+i*211:
                    result==T.Crew?330+i*110:result==T.Cross?560-i*207:
                    result==T.Warranty?494+i*123:result==T.Machine?152+i*39:
                    result==T.Hat?554+i*139:417;
                Note(pcm,.094f+i*.075f,f,.158f,.17f,result==T.Machine || result==T.Fired?1:0);
            }
            return Clip(T.Title+" "+T.Jobs[result],pcm);
        }
    }
}
