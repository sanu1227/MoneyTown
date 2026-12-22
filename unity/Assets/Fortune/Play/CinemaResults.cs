using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void DrawFinder()
        {
            // The search cursor, not the ordinary menu order, owns Enter.
            if(!focusMouse) focus=0;
            ui.Words("사건 검색",47,16,240,62,44,Sun,Left);
            ui.Words("시연은 기록에 남지 않아",49,77,242,39,19,Milk,Left);
            bool field=Area("turnFilmInput",291,26,736,83);
            ui.Box(285,21,858,93,field?Sun:Aqua,12);
            ui.Box(291,27,845,81,Milk,10);
            ui.Oval(333,62,35,35,Ink,6);
            ui.Line(new Vector2(345,74),new Vector2(359,88),7,Ink);
            string query=finder.Query;
            bool empty=query.Length==0;
            if(!empty && replaceQuery && composing.Length==0) ui.Box(368,41,650,53,0xb6f3ec,4);
            ui.Words(empty?"사건 이름, 초성, 구역, #번호, 1억 분의 1":query,377,33,639,66,30,empty?0x595877:Ink,Left);
#if FESTIVAL_PROBE
            searchPreview=ui.LastDropText;
#endif
            Button("turnFilmClear","지우기",1031,40,96,55,White,19,!empty);
            ui.Words(finder.Count+"편",1154,23,164,80,36,Sun);
            Button("turnFilmLeaveFind","Esc   분류로",1327,33,229,67,Milk,24);

            ui.Box(0,132,1600,76,Indigo);
            ui.Words("바로 찾기",47,138,145,60,22,White,Left);
            for(int i=0;i<Suggestions.Length;i++) {
                float x=199+i*228;
                bool chosen=query==Suggestions[i];
                bool hot=Area(SuggestIds[i],x,142,211,53);
                ui.Box(x,142,211,53,hot?Sun:chosen?Aqua:Ink,8);
                ui.Words(Suggestions[i],x+6,143,199,49,23,hot||chosen?Ink:Milk);
            }
            if(finder.Count==0) {
                ui.Box(274,305,1052,391,Ink,16,.97f);
                ui.Crew(2,3,477,624,274,false,0,-8,White,1,rim:4);
                ui.Words("일치하는 시연이 없어",661,355,590,98,44,Sun,Left);
                if(finder.FilteredByRate) {
                    ui.Words("표시된 확률이 같은 사건만 찾아.",664,451,601,69,27,Milk,Left);
                    ui.Words("키링 0.00001%   또는   수리 10억 분의 1",663,534,573,67,26,Aqua,Left);
                } else {
                    ui.Words("검색어를 줄이거나 초성으로 찾아봐.",664,451,601,69,27,Milk,Left);
                    ui.Words("보스 키링    →    ㅂㅅㅋㄹ",663,534,556,67,28,Aqua,Left);
                }
            } else {
                int row=finder.Page*SceneSearch.PageSize;
                if(PosterReady) DrawScenePoster();
                if(finder.Count>1)
                    for(int i=0;i<SceneSearch.PageSize && row+i<finder.Count;i++) FindCard(i,row+i);
            }
            ui.Box(0,829,1600,71,Ink);
            if(finder.FilteredByRate && finder.Count>0 && !PosterReady) {
                ui.Words(finder.Odds(finder.Selected),48,835,376,56,24,Aqua,Left);
#if FESTIVAL_PROBE
                selectedRate=ui.LastDropText;
#endif
                ui.Words("Enter   재생",429,835,152,56,21,Milk,Right);
            } else ui.Words("방향키   이동     Enter   재생     Ctrl+A   전체 선택",49,835,543,56,21,Milk,Left);
            if(finder.Count>0) {
                bool copied=copiedFilm==finder.Selected && Clock<copiedFilmUntil;
                Button("turnFilmCopy",copied?FilmNumber+" 복사됨":"F6   "+FilmNumber+" 복사",615,840,227,48,copied?Sun:Aqua,21);
                ui.Words((finder.Cursor+1)+" / "+finder.Count+"편",854,836,195,55,23,Sun,Right);
                Button("turnFilmFindPrev","PgUp   이전",1070,840,168,48,Milk,20,finder.Pages>1);
                ui.Words((finder.Page+1)+" / "+finder.Pages,1247,836,127,55,22,Aqua);
                Button("turnFilmFindNext","다음   PgDn",1384,840,169,48,Milk,20,finder.Pages>1);
            }
        }

        void FindCard(int cell,int position)
        {
            int index=finder.Index(position),zone=TurnSample.Venue(index),who=TurnSample.Performer(index);
            var card=finder.Caption(index);
            var group=SceneRack.At(index);
            var part=SceneRack.Get(group);
            int accent=SectionHue[part.Section];
            float x=PosterReady?48:48+cell%2*759;
            float y=PosterReady?224+cell*150+(4-finder.Count)*75:224+cell/2*150;
            bool here=position==finder.Cursor;
            bool hot=Area("turnFilmMatch"+index,x,y,740,137) && focusMouse;
            if(here || hot) ui.Box(x-5,y-5,750,147,hot?Aqua:Sun,10);
            ui.Box(x,y,740,137,Ink,9);
            ui.Box(x+4,y+4,731,129,here?0xffefab:hot?White:Milk,7);
            ui.Panorama(Roads[zone],.47f,x+12,y+9,181,119);
            ui.Box(x+12,y+9,181,119,Ink,0,.24f);
            FinderArt(group,index,card.Icon,x+103,y+54,here || hot);
            ui.Box(x+12,y+99,181,29,Ink,0,.95f);
            ui.Words(C.Zone[zone],x+16,y+98,173,29,18,Milk);
            for(int i=0;i<8;i++) ui.Box(x+204,y+12+i*15,3,8,Indigo,0,.42f);
            ui.Box(x+221,y+11,148,32,Ink,6);
            ui.Words(part.Title,x+225,y+10,140,32,20,accent);
            ui.Words("#"+(index+1).ToString("000"),x+380,y+9,84,34,20,Indigo,Left);
            if(who>=0) {
                ui.Oval(x+549,y+27,35,35,Colors[who]);
                ui.Portrait(true,who,x+532,y+10,34,false);
                ui.Words(Roster.Names[who],x+575,y+10,82,33,20,Indigo,Left);
            }
            ui.Words(card.Title,x+224,y+42,454,47,31,Ink,Left);
#if FESTIVAL_PROBE
            searchTitles[cell]=ui.LastDropText;
#endif
            ui.Words(card.Line,x+225,y+88,455,39,21,Indigo,Left);
#if FESTIVAL_PROBE
            searchLines[cell]=ui.LastDropText;
#endif
            ui.Box(x+685,y+10,39,117,hot || here?Ink:Indigo,6);
            ui.Words("›",x+685,y+22,39,84,40,here?Sun:Milk);
        }

        void FinderArt(Reel group,int index,int icon,float x,float y,bool selectedCard)
        {
            int n=index-SceneRack.Get(group).Start;
            float tilt=feedback==0 || !selectedCard?0:4*Mathf.Sin(Clock*3.5f);
            switch(group) {
                case Reel.Rare: ui.Foil(n+1,x,y,.57f,0); break;
                case Reel.Black: ui.Foil(n+BlackTicket.First,x,y,.57f,0); break;
                case Reel.Tape: ui.TapeIcon(icon,x,y,89,1,tilt); break;
                case Reel.Visitors: ui.Visitor(n/4,x-45,y-45,90,tilt); break;
                case Reel.Habits: ui.HabitPin(n/4,x,y,89,tilt); break;
                case Reel.Recipes: ui.Item(icon,x,y,91,1,tilt); break;
                case Reel.Masks: ui.Rival(icon,x,y+44,140,88,false,1,tilt,White,2); break;
                case Reel.Transfers: ui.Tram(icon,x,y,99,tilt); break;
                case Reel.Tandems: ui.Clapper(icon,x,y,87,0,tilt); break;
                case Reel.Bonuses: ui.LuckyBag(icon,x,y,85,0,tilt); break;
                case Reel.Rescues: ui.RescueRing(icon,x,y,82,0,tilt); break;
                case Reel.Cups: case Reel.Drinks: ui.SodaCup(icon,x,y,85,0,tilt); break;
                case Reel.Tunes: ui.RepairUnit(NightTune.Device(icon),x,y,99,tilt-9); break;
                case Reel.Kicks: ui.KickBoot(icon,x,y,99,tilt-11); break;
                case Reel.Dodges: ui.CourtBall(icon,x,y,90,tilt); break;
                case Reel.Charms: CharmPin(icon,x,y,91); break;
                case Reel.Roads:
                    ui.Midway(new RideMotion(new RoadMotion(n/3,x,y+38,.63f,0)));
                    break;
                default:
                    int lead=TurnSample.Performer(index);
                    if(lead<0) lead=n%4;
                    ui.Crew(lead,StubPoses[n%4],x,y+43,90,false,0,tilt,White,1,rim:2);
                    break;
            }
        }
    }
}
