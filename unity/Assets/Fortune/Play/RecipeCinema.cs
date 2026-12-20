using UnityEngine;
using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRecipe;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static readonly string[] SpecialOrders={
            "적이 맞았다", "내가 맞았다",
            "세 번 같은 면", "뒷면 둘",
            "적에게 약값 청구", "팀에게 약값 청구"
        };
        static readonly string[] TastingNotes={
            "안 넘어져! 야, 돈 더 넣지 마!",
            "누가 내 쪽으로 탁자 기울였냐?",
            "한 번만 더 하면 월급 나오겠는데?",
            "동전은 앞면에 사장님 얼굴 있더라.",
            "약이 남아서요. 거스름돈 여기요.",
            "저쪽 약값이 왜 내 급여에서 빠져?"
        };
        static string DishPage(int page) => page==8?"특별 주문":C.Family[page*2]+" · "+C.Family[page*2+1];
        static string SideOdds(int clip) => clip<2?"1/128":clip==2?"1/4":clip==3?"3/8":"초과 회복";

        void CinemaRecipes()
        {
            for(int i=0;i<9;i++) {
                float x=54+i*166;
                bool hot=Area("turnFilmArea"+i,x,152,154,58);
                bool on=district==i;
                ui.Box(x,152,154,58,on?Sun:hot?Milk:Indigo,7);
                if(on) ui.Box(x+61,192,26,26,Sun,0,1,45);
                ui.Words(DishPage(i),x+3,152,145,56,22,on||hot?Ink:White);
            }
            bool special=district==8;
            for(int side=0;side<2;side++) {
                float x=52+758*side;
                int family=district*2+side;
                ui.Box(x,239,739,60,Ink,7,.96f);
                ui.Box(x+9,249,10,40,special?(side==0?Mint:Coral):Tints[family],4);
                string dept=special?(side==0?"적이 당한 쪽":"우리가 당한 쪽"):C.Family[family];
                ui.Words(dept,x+38,240,283,57,28,Sun,Left);
                ui.Words(special?"같은 메뉴, 다른 결말":"재료 두 장   /   첫 발동",x+302,243,413,51,20,White,Right);
            }
            // The comparison page reads across, with the bad outcome beside
            // the good one. Register its buttons in the same order as Next.
            for(int slot=0;slot<6;slot++) {
                int side=special?slot%2:slot/3,line=special?slot/2:slot%3;
                int family=district*2+side;
                float x=52+758*side;
                int clip=2*line+side;
                int item=special?R.Count+clip:family*3+line;
                int recipe=TurnSample.Dish(item);
                float y=311+line*171;
                bool hot=Area("turnFilmPick"+(TurnSample.MenuStart+item),x,y,739,157);
                ui.Box(x,y,739,157,hot?Sun:Milk,8);
                ui.Box(x+11,y+9,220,139,Ink,7);
                if(special) {
                    ui.Item(R.Start+recipe,x+68,y+77,76);
                    ui.Words(SideOdds(clip),x+117,y+22,104,53,23,Aqua);
                    ui.Words("특별 주문",x+109,y+81,113,48,19,Milk);
                } else {
                    for(int i=0;i<2;i++) {
                        int part=i==0?R.First(recipe):R.Second(recipe);
                        float top=y+11+67*i;
                        ui.Item(part,x+48,top+33,55,1,i==0?-9:7);
                        ui.Words(C.Part[part],x+87,top,132,63,19,White,Left);
                    }
                    ui.Box(x+86,y+78,124,2,Tints[recipe/3],0,.73f);
                }
                ui.Words(R.Names[recipe],x+257,y+8,353,49,29,Ink,Left);
                ui.Badge(x+609,y+17,104,37,hot?Ink:Indigo,6);
                ui.Words("시연   ›",x+611,y+16,99,38,20,hot?Sun:White);
                if(special) {
                    ui.Words(SpecialOrders[clip],x+257,y+58,453,45,24,DeepSea,Left);
                    ui.Words("“"+TastingNotes[clip]+"”",x+257,y+101,450,43,20,Berry,Left);
                } else ui.Words(R.Details[recipe],x+257,y+59,453,91,20,Indigo,Left);
            }
        }

        void RecipeResult()
        {
            int item=sample.Index-TurnSample.MenuStart;
            int recipe=TurnSample.Dish(item),family=recipe/3,who=sample.Employee;
            var hit=sample.MenuHit;
            var k=Trip.Kits[who];
            ui.Box(266,119,1067,114,Ink,10);
            ui.Item(R.Start+recipe,347,175,88);
            ui.Words(Shorten(NameOf(who),7)+"   /   "+C.Family[family]+" 비밀 메뉴",427,124,557,44,23,Aqua,Left);
            ui.Words(R.Names[recipe],427,166,591,55,37,Milk,Left);
            ui.Badge(980,148,313,55,Sun,7);
            ui.Words(item>=R.Count?SpecialOrders[item-R.Count]:"두 번째 스킬   /   첫 발동",990,147,295,56,22,Ink);
            for(int i=0;i<2;i++) {
                float x=284+532*i;
                ui.Box(x,252,501,92,Indigo,7);
                ui.Item(k.Items[i+2],x+62,298,79);
                ui.Words(C.SlotName[i+2],x+129,256,293,34,18,Aqua,Left);
                ui.Words(C.Label(k.Items[i+2]),x+129,286,328,52,26,Milk,Left);
            }
            ui.Oval(800,298,59,59,Sun);
            ui.Words("+",761,266,77,60,39,Ink);
            ui.Words(R.Details[recipe],292,352,1014,86,24,Indigo);
            Dashes(293,446,1013,Ink);
            int count=0;
            if(hit!=null) foreach(var h in game.Hits)
                if(h.At>hit.At && h.Source==hit.Drawn) count++;
            string line=count==0?"이 턴의 추가 타격 없음":"이 턴에 메뉴가 만든 타격   "+count+"회";
            ui.Words(line,298,451,644,56,23,Berry,Left);
            ui.Words("첫 타   "+(hit==null?"":StrikeTarget(hit)+"  "+StrikeValue(hit)),930,451,366,56,21,Indigo,Right);
            if(count==0) {
                ui.Box(288,514,1021,88,Indigo,6);
                ui.Words("스킬 2가 한 번 더 나오면   "+C.Label(k.Items[3])+"   기본 효과로 돌아가.",316,521,960,74,24,White);
            } else {
                float step=1022f/count;
                int index=0;
                foreach(var h in game.Hits) if(h.At>hit.At && h.Source==hit.Drawn) {
                    float x=287+step*index++;
                    ui.Box(x,513,step-8,88,Ink,7);
                    ui.Words(StrikeTarget(h),x+7,514,step-20,40,22,White);
                    ui.Words(StrikeValue(h),x+7,550,step-20,49,28,ResultInk(h));
                }
            }
            string note=item>=R.Count?"“"+TastingNotes[item-R.Count]+"”":
                "같은 계열 스킬 두 장이면 경기마다 한 번. 재료 순서가 바뀌어도 같은 메뉴야.";
            ui.Words(note,300,607,1001,58,22,Indigo);
        }
    }
}
