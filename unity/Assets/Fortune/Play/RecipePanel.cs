using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Let both original icons meet at impact. This runs only for a
        // follow-up whose public result is already on the action strip.
        void TossMenu(HitBeat beat,int code,Vector2 from,Vector2 to)
        {
            int id=code-NightRecipe.Start;
#if FESTIVAL_PROBE
            menuFlights++;
#endif
            float t=beat.FlightProgress,hop=Hop(t);
            float fade=beat.Landed?.6f*Mathf.Clamp01(1-beat.Age/1.2f):1;
            float side=from.x<to.x?1:-1;
            var p=Vector2.Lerp(from,to,t)+Vector2.down*(PathBend(beat,from,to)*hop*.44f);
            float width=(beat.Heavy?73:60)*(1+.18f*beat.Shock);
            if(beat.Hit.From==beat.Hit.To) {
                side=from.x<800?1:-1;
                p+=new Vector2(side*width*(.35f+.89f*hop),-45*hop);
            }
            float dx=side*(.16f*width+25*hop),dy=.13f*width+49*hop;
            float radius=width*(.7f+.20f*hop);
            for(int i=0;i<2;i++) {
                float x=p.x+(i==0?-dx:dx),y=p.y+(i==0?-dy:dy);
                ui.Oval(x,y,radius+11,radius+11,Ink,0,fade);
                ui.Oval(x,y,radius+5,radius+5,i==0?Sun:Tints[id/3],0,fade);
                ui.Item(i==0?NightRecipe.First(id):NightRecipe.Second(id),x,y,radius,fade,
                    (i==0?-1:1)*(11+hop*40));
            }
        }

        void MenuDetails(NightKit k)
        {
            int id=NightRecipe.Id(k);
            string state=(k.Used&NightRecipe.Flag)==0?"이번 경기 첫 발동":"사용 완료   ·   다음은 기본 스킬";
            ui.Item(NightRecipe.Start+id,1062,656,79);
            ui.Words("비밀 메뉴   /   "+state,1122,608,388,36,18,DeepSea,Left);
            ui.Words(NightRecipe.Names[id],1122,644,390,54,26,Berry,Left);
            ui.Words(C.Part[k.Items[2]]+"  +  "+C.Part[k.Items[3]],1015,698,490,39,20,Ink,Left);
            ui.Words(NightRecipe.Details[id],1015,740,490,89,21,Indigo,Left);
        }

        void MenuCandidates(NightKit k)
        {
            int first=k.Items[2],family=first/C.PerFamily,weight=k.Weight(family);
            string chance=(weight*50f/70).ToString(weight==1?"0.###":"0")+"%";
            ui.Words("비밀 메뉴   /   "+C.Family[family]+" 스킬이 또 나오면",1014,606,495,47,22,Berry,Left);
            int line=0;
            for(int other=family*C.PerFamily+3;other<=family*C.PerFamily+5;other++) {
                if(other==first) continue;
                int id=NightRecipe.Pair(first,other);
                float y=662+line++*83;
                ui.Box(1013,y,496,75,Indigo,5);
                ui.Item(other,1054,y+37,57);
                ui.Words(C.Part[other]+"  +  "+C.Part[first],1099,y+2,329,34,17,White,Left);
                ui.Words(NightRecipe.Names[id],1099,y+33,300,39,22,Sun,Left);
                ui.Words(chance,1395,y+11,101,51,21,Aqua,Right);
            }
        }
    }
}
