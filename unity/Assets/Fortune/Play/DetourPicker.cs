using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int trialSign,signChoice,trialBooth,boothChoice,trialParade,paradeChoice;
        int AttractionColumn => boothChoice>0?1:signChoice>0?2:0;
        bool PickingAttraction => paradeChoice>0 || boothChoice>0 || signChoice>0;
        static string PracticeName(NightState n) => n.Parade!=0?"퍼레이드 연습":
            n.Booth!=0?"부스 연습":n.Detour!=0?"샛길 연습":"일반전 연습";
        static int PracticeChance(NightState n) => n.Parade!=0?NightParade.Percent[n.Parade]:
            n.Booth!=0?NightBooth.Chance:NightDetour.Percent[n.Detour];
        static string ParadeName(int parade) => C.StreetNames[(int)NightParade.Type(parade)];
        static string BoothName(int booth) => C.StreetNames[(int)NightBooth.Type(booth)];
        static string SignName(int sign) => C.StreetNames[(int)NightDetour.Type(sign)];
        static readonly int[] SignColors={Aqua,0xff88b4,0x85dafa,0xffac67,0xff8582,Sun};
        static readonly int[] ParadeColors={Aqua,Aqua,0xff9ed0,0xff9673,0x99daff,0xcab1ff,Sun};
        static readonly string[] StreetPages={"nightParades","nightBooths","nightDetours"};
        static readonly string[] StreetShortcuts={"A  행진","B  부스","D  샛길"};
        static readonly string[] StreetSeats={"첫길","둘째 길","셋째 길"};

        void CatalogSigns(int zone)
        {
            bool parade=paradeChoice>0,booth=boothChoice>0;
            int choice=parade?paradeChoice:booth?boothChoice:signChoice;
            int[] colors=parade?ParadeColors:booth?BoothColors:SignColors;
            int column=AttractionColumn;
            ui.Box(972,300,559,82,Ink,7);
            ui.Panorama(Roads[zone],column*.5f,977,305,549,72);
            ui.Box(977,305,549,72,Ink,5,.79f);
            if(parade) ui.ParadeIcon(0,1018,341,73,0,-7);
            else if(booth) BoothIcon(0,1016,341,62);
            else ui.DetourIcon(0,1016,341,66,-6);
            ui.Words(C.Zone[zone]+"   /   "+StreetSeats[column],1060,307,441,38,24,White,Left);
            ui.Words(parade?"기본 길 50%   ·   퍼레이드 6종 합계 50%":
                booth?"기본 길 50%   ·   놀이 부스 5종 각 10%":"원정에서 기본 길 50%   ·   샛길 합계 50%",1060,344,444,31,18,Aqua,Left);
            int count=parade?NightParade.Count:booth?NightBooth.Count:NightDetour.Count;
            float pitch=parade?60:72;
            for(int i=1;i<=count;i++) {
                int goal=(int)(parade?NightParade.Type(i):booth?NightBooth.Type(i):NightDetour.Type(i));
                float y=390+(i-1)*pitch;
                bool hot=Area("nightSign"+i,974,y,552,pitch-3);
                bool selected=choice==i;
                int ink=hot || selected?Ink:White;
                ui.Box(974,y,552,pitch-4,hot?Sun:selected?colors[i]:Indigo,6);
                if(parade) ui.ParadeIcon(i,1014,y+28,58,hot?1:0,hot?-9:0);
                else if(booth) BoothIcon(i,1014,y+33,57);
                else ui.DetourIcon(i,1014,y+33,62,hot?-8:0);
                float header=parade?29:34;
                ui.Words(C.StreetNames[goal],1060,y+1,292,header,23,ink,Left);
                int rate=parade?NightParade.Percent[i]:booth?NightBooth.Chance:NightDetour.Percent[i];
                ui.Words(rate+"%",1360,y+1,140,header,23,selected || hot?Ink:colors[i],Right);
                ui.Words(C.Orders[goal],1060,y+header,453,parade?25:29,18,ink,Left);
            }
            ui.Words(parade?"첫길 한 경기만 연습   ·   전부 잡아도 통과":
                booth?"첫길 자동 진행   ·   부스 한 경기만 연습":"앞의 두 길은 자동 진행   ·   수첩에 기록 안 함",976,747,550,35,18,DeepSea);
            Button(StreetPages[column],"기본 길",977,787,102,47,Indigo,19);
            int b=0;
            for(int i=0;i<3;i++) if(i!=column)
                Button(StreetPages[i],StreetShortcuts[i],1086+102*b++,787,96,47,Aqua,19);
            string name=parade?ParadeName(choice):booth?BoothName(choice):SignName(choice);
            Button("nightPractice",name+" 연습  ›",1292,787,232,47,Sun,21);
        }

        bool PickSign(string id)
        {
            if(page!=Page.Journal || journalTab!=2) return false;
            if(id=="nightDetours" || id=="nightBooths" || id=="nightParades") {
                paradeChoice=id=="nightParades" && paradeChoice==0?1:0;
                boothChoice=id=="nightBooths" && boothChoice==0?1:0;
                signChoice=id=="nightDetours" && signChoice==0?1:0;
                if(PickingAttraction) journalItem=journalItem/4*4+AttractionColumn;
                ClearChoices(options); focus=0;
                return true;
            }
            if(!id.StartsWith("nightSign",System.StringComparison.Ordinal)) return false;
            if(int.TryParse(id.Substring(9),out int sign) && sign>0) {
                if(paradeChoice!=0 && sign<=NightParade.Count) paradeChoice=sign;
                if(boothChoice!=0 && sign<=NightBooth.Count) boothChoice=sign;
                if(signChoice!=0 && sign<=NightDetour.Count) signChoice=sign;
            }
            return true;
        }
    }
}
