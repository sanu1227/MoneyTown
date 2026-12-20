using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRecipe;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void MenuDiscoveries()
        {
            var d=Discoveries;
            int group=DiscoveryGroup;
            for(int i=0;i<NightFindings.MenuPages;i++) {
                float x=51+230*(i%4),y=286+70*(i/4);
                int count=d.Orders(i);
                bool hot=Area("nightFindRow"+i,x,y,218,59),on=i==group;
                if(hot) ui.Box(x-4,y-4,226,67,Aqua,7);
                ui.Badge(x,y,218,59,on?Milk:Indigo,7);
                ui.Words(DishPage(i),x+11,y,132,57,22,on?Ink:White,Left);
                ui.Words(count+" / 6",x+146,y,61,57,19,on?DeepSea:count==6?Aqua:Slate);
            }
            for(int j=0;j<NightFindings.MenuPageSize;j++) {
                int id=NightFindings.MenuPageSize*group+j;
                float x=51+461*(j/3),y=437+136*(j%3);
                bool have=d.Saw(3,id),hot=Area("nightIndex"+id,x,y,446,124);
                int fill=PressColor(journalItem==id,hot,have),ink=PaperText(fill);
                if(hot) ui.Box(x-4,y-4,454,132,Aqua,7);
                ui.Badge(x,y,446,124,fill,6);
                ui.Badge(x+13,y+10,114,104,Ink,6);
                ui.Item(R.Start+id,x+70,y+62,87,have?1:.68f);
                NewFindingDot(3,id,x,y);
                ui.Words(C.Family[id/3],x+149,y+12,98,40,21,ink,Left);
                ui.Words(WhoSaw(3,id),x+251,y+12,173,40,20,have?Berry:ink,Right);
                ui.Words(R.Names[id],x+148,y+53,273,58,30,ink,Left);
            }
            int selected=journalItem;
            bool seen=d.Saw(3,selected);
            Paper(985,286,564,552,Milk);
            ui.Badge(1007,308,518,104,Ink,8);
            ui.Words(R.Names[selected],1025,319,290,81,33,White,Left);
            ui.Words(seen?"발견   "+WhoSaw(3,selected):"아직 못 봤어",1317,320,185,80,21,seen?Aqua:Sun,Right);
            for(int i=0;i<2;i++) {
                int part=i==0?R.First(selected):R.Second(selected);
                float x=1016+i*270;
                ui.Item(part,x+113,471,78);
                ui.Words(C.Label(part),x,514,226,42,22,Indigo);
            }
            ui.Words("+",1238,445,56,57,38,Berry);
            Dashes(1019,561,494,Indigo);
            ui.Words(R.Details[selected],1021,570,491,91,21,Ink,Left);
            ui.Words("이 묶음 6종 발견    ›    "+NightStamps.Names[28+group],
                1014,661,504,46,20,d.Orders(group)==6?DeepSea:Berry);
            DiscoveryPlay();
        }
    }
}
