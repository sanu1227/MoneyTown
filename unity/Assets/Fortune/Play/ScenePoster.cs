using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using S=Sillyeok.TurnSample;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool PosterReady => finder.Count>0 && finder.Count<=SceneSearch.PageSize/2;

        // The poster is a cover, not a simulated turn. The only place that
        // creates the seeded rehearsal is PlaySample, after confirmation.
        void DrawScenePoster()
        {
            int index=finder.Selected,zone=S.Venue(index),lead=S.Performer(index);
            var card=finder.Caption(index);
            var group=SceneRack.At(index);
            var part=SceneRack.Get(group);
            int n=index-part.Start,tone=SectionHue[part.Section];
            ui.Box(34,216,1532,605,Ink,11,.93f);
            if(finder.Count>1 && finder.Count<4) {
                ui.Words("“"+finder.Query+"”",64,225,561,65,27,Sun,Left);
                ui.Words(finder.Count+"편",634,225,135,65,25,Aqua,Right);
                ui.Words("검색어를 바꾸려면 위의 글자를 눌러.",70,755,696,49,22,Slate,Left);
            }
            bool single=finder.Count==1;
            bool hot=Area("turnFilmPoster",single?54:813,single?253:224,single?1490:735,single?531:589) && focusMouse;
            float artX=single?81:822,artY=single?322:235;
            if(single) {
                ui.Box(54,253,1490,531,hot?Aqua:tone,11);
                ui.Box(61,261,1476,515,Ink,10);
                ui.Words(SceneRack.Titles[part.Section]+"   /   "+part.Title,86,263,548,55,24,tone,Left);
                ui.Words("#"+(index+1).ToString("000"),626,266,162,50,25,Milk,Right);
                ui.Words("사건 시연     /     기록 제외",85,718,681,48,21,Slate,Left);
            } else {
                ui.Box(809,222,743,594,hot?Sun:tone,7);
                ui.Box(816,229,729,580,Ink,6);
            }
            float beat=feedback==2?Mathf.Sin(Clock*2.7f):0;
            float pan=.54f+(feedback==2?.022f*Mathf.Sin(Clock*.85f):0);
            ui.Panorama(Roads[zone],pan,artX,artY,715,392);
            ui.Box(artX,artY,715,392,Ink,0,.11f);
            ui.Badge(artX+8,artY+9,301,52,Ink,11);
            ui.Words(C.Zone[zone],artX+26,artY+8,265,50,24,Milk,Left);
            ui.Badge(artX+473,artY+9,235,52,tone,11);
            ui.Words(part.Title,artX+486,artY+8,207,50,23,Ink);
            float feet=artY+(single?374:327);
            ui.Oval(artX+164,feet,203,34,Ink,opacity:.5f);
            ui.Oval(artX+164,feet,197,31,White,4,.9f);
            int who=lead>=0?lead:selected;
            ui.Crew(who,StubPoses[n%4],artX+158,feet,single?268:226,false,beat*5,beat*3,White,1,4);
            float x=artX+503,y=artY+(single?224:194)+beat*8;
            ui.Oval(x,y,251,251,Ink,opacity:.85f);
            ui.Oval(x,y,241,241,tone,6);
            ui.Star(new Vector2(x-115,y-96),44,17+beat*12,.94f);
            ui.Star(new Vector2(x+125,y+74),51,beat*13,.94f);
            int icon=card.Icon;
            switch(group) {
                case Reel.Tunes: ui.RepairUnit(NightTune.Device(icon),x,y,236,beat*7-9); break;
                case Reel.Kicks: ui.KickBoot(icon,x,y,236,beat*8-12); break;
                case Reel.Dodges: ui.CourtBall(icon,x,y,225,beat*6); break;
                case Reel.Charms: CharmPin(icon,x,y,220); break;
                case Reel.Black: ui.Foil(BlackTicket.First+n,x,y,1.35f,0); break;
                case Reel.Rare: ui.Foil(1+n,x,y,1.35f,0); break;
                case Reel.Masks: ui.Rival(icon,x,y+98,206,196,false,1,beat*3,White,4); break;
                case Reel.Visitors: ui.Visitor(n/4,x-100,y-100,200,beat*4); break;
                case Reel.Recipes: ui.Item(icon,x,y,210,1,-9+beat*4); break;
                case Reel.Cups: case Reel.Drinks: ui.SodaCup(icon,x,y,199,0,beat*4); break;
                case Reel.Rescues: ui.RescueRing(icon,x,y,193,0,beat*4); break;
                case Reel.Transfers: ui.Tram(icon,x,y,217,beat*4); break;
                case Reel.Habits: ui.HabitPin(n/4,x,y,203,beat*4); break;
                case Reel.Tape: ui.TapeIcon(icon,x,y,192,1,beat*4); break;
                case Reel.Bonuses: ui.LuckyBag(icon,x,y,178,.45f,beat*4); break;
                case Reel.Tandems: ui.Clapper(icon,x,y,180,.35f,beat*4); break;
                case Reel.Roads: ui.Midway(new RideMotion(new RoadMotion(zone,x,y+54,1.5f,0))); break;
                case Reel.Ribbons:
                    ui.Item(S.RibbonId(n)/4*C.PerFamily+12,x,y,202,1,beat*3);
                    break;
                default:
                    ui.Portrait(n%2==0,who,x-98,y-98,196,true);
                    break;
            }
            string odds=finder.Odds(index);
            string frequency=finder.OneIn(index);
            if(odds=="") odds="시연 "+(n+1)+" / "+part.Count;
            string note=PosterNote(group,n,card);
            if(single) {
                ui.Words(card.Title,853,291,630,106,54,Sun,Left);
                if(card.Line!=note) ui.Words(card.Line,852,391,629,57,25,tone,Left);
                ui.Words(note,853,card.Line==note?389:444,631,103,27,Milk,Left);
            } else {
                ui.Box(822,577,715,53,Ink,0,.92f);
                ui.Words("#"+(index+1).ToString("000"),841,577,102,51,25,tone,Left);
                ui.Words(card.Title,945,573,563,58,34,White,Left);
                ui.Words(note,843,630,668,76,24,Milk,Left);
            }
#if FESTIVAL_PROBE
            posterLine=ui.LastDropText;
#endif
            if(frequency.Length!=0) {
                if(single) {
                    ui.Box(1246,560,234,54,Indigo,8);
                    ui.Words(frequency,1255,558,216,56,26,Sun);
                } else ui.Words(frequency,843,744,352,35,23,Sun,Left);
            }
#if FESTIVAL_PROBE
            posterFrequency=frequency.Length==0?null:ui.LastDropText;
#endif
            if(single) ui.Words(odds,853,557,frequency.Length==0?629:381,63,31,Aqua,Left);
            else ui.Words(odds,843,710,352,frequency.Length==0?69:34,25,Aqua,Left);
#if FESTIVAL_PROBE
            posterOdds=ui.LastDropText;
#endif
            if(single) {
                ui.Badge(843,648,633,85,hot?Aqua:Sun,14);
                ui.Words("Enter    한 턴 보기   ›",853,647,605,82,32,Ink);
            } else {
                ui.Badge(1202,709,308,70,hot?Aqua:Sun,12);
                ui.Words("Enter    한 턴 보기   ›",1218,708,274,69,25,Ink);
            }
        }

        static string PosterNote(Reel reel,int n,SceneCaption card)
        {
            switch(reel) {
                case Reel.Tunes:
                    return NightTune.Rule(card.Icon,S.TuneFace(n))+"   ·   순정 "+Plus(S.TuneInput(n))+" › "+Plus(S.TuneForce(n));
                case Reel.Kicks:
                    return NightKick.Rule(card.Icon,S.KickFace(n))+"    ·    기본 "+Plus(S.KickForce(n));
                case Reel.Dodges:
                    int shot=S.CourtFace(n);
                    return (shot==NightDodge.Return?NightDodge.Detail(card.Icon):NightDodge.Rules[shot])+
                        "    ·    기본 "+Plus(S.CourtForce(n));
                case Reel.Charms:
                    int face=S.CharmFace(n);
                    return face==NightCharm.Forward?NightCharm.Effects[card.Icon]+"   ·   "+NightCharm.Engravings[S.Clasp(n)]:
                        face==NightCharm.Giant?(S.WonCharm(n)?"지난 보스가 적에게 피해 ×3":"지난 보스가 나에게 피해 ×3"):NightCharm.Rules[face];
                case Reel.Visitors: return VisitorTicket.Rules[n];
                case Reel.Signals: return SignalTicket.Rules[n/2];
                case Reel.Clauses: return ClauseTicket.Rules[n/2];
                case Reel.Recipes: return NightRecipe.Details[S.Dish(n)];
                case Reel.Tandems: return NightTandem.Targets[card.Icon/4]+" · "+NightTandem.Effects[card.Icon%4];
                case Reel.Roads: return NightRoad.Rules[NightRoad.Effect(n/3,n%3)];
                case Reel.Bonuses: return NightBonus.Detail(card.Icon);
                case Reel.Mix: return NightMix.Detail(NightMix.Start+n);
                default: return card.Line;
            }
        }
    }
}
