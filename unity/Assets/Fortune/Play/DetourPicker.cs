using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int trialSign,signChoice,trialBooth,boothChoice;
        int AttractionColumn => boothChoice>0?1:signChoice>0?2:0;
        static string PracticeName(NightState n) => n.Booth!=0?"부스 연습":n.Detour!=0?"샛길 연습":"일반전 연습";
        static int PracticeChance(NightState n) => n.Booth!=0?NightBooth.Chance:NightDetour.Percent[n.Detour];
        static string BoothName(int booth) => C.StreetNames[(int)NightBooth.Type(booth)];
        static string SignName(int sign) => C.StreetNames[(int)NightDetour.Type(sign)];
        static readonly int[] SignColors={Aqua,0xff88b4,0x85dafa,0xffac67,0xff8582,Sun};

        void CatalogSigns(int zone)
        {
            bool booth=boothChoice>0;
            int choice=booth?boothChoice:signChoice;
            int[] colors=booth?BoothColors:SignColors;
            ui.Box(972,300,559,82,Ink,7);
            ui.Panorama(Roads[zone],.79f,977,305,549,72);
            ui.Box(977,305,549,72,Ink,5,.79f);
            if(booth) BoothIcon(0,1016,341,62);
            else ui.DetourIcon(0,1016,341,66,-6);
            ui.Words(C.Zone[zone]+(booth?"   /   둘째 길":"   /   셋째 길"),1060,307,441,38,24,White,Left);
            ui.Words(booth?"기본 길 50%   ·   놀이 부스 5종 각 10%":"원정에서 기본 길 50%   ·   샛길 합계 50%",1060,344,444,31,18,Aqua,Left);
            for(int i=1;i<=(booth?NightBooth.Count:NightDetour.Count);i++) {
                int goal=(int)(booth?NightBooth.Type(i):NightDetour.Type(i));
                float y=391+(i-1)*72;
                bool hot=Area("nightSign"+i,974,y,552,66);
                bool selected=choice==i;
                int ink=hot || selected?Ink:White;
                ui.Box(974,y,552,66,hot?Sun:selected?colors[i]:Indigo,6);
                if(booth) BoothIcon(i,1014,y+33,57);
                else ui.DetourIcon(i,1014,y+33,62,hot?-8:0);
                ui.Words(C.StreetNames[goal],1060,y+1,292,34,23,ink,Left);
                ui.Words((booth?NightBooth.Chance:NightDetour.Percent[i])+"%",1360,y+1,140,34,23,selected || hot?Ink:colors[i],Right);
                ui.Words(C.Orders[goal],1060,y+34,453,29,18,ink,Left);
            }
            ui.Words(booth?"첫길 자동 진행   ·   부스 한 경기만 연습":"앞의 두 길은 자동 진행   ·   수첩에 기록 안 함",976,747,550,35,18,DeepSea);
            Button(booth?"nightBooths":"nightDetours","기본 길",983,787,112,46,Indigo,20);
            Button(booth?"nightDetours":"nightBooths",booth?"D  샛길":"B  부스",1102,787,127,46,Aqua,20);
            Button("nightPractice",(booth?BoothName(choice):SignName(choice))+" 연습   ›",1236,787,282,46,Sun,22);
        }

        bool PickSign(string id)
        {
            if(page!=Page.Journal || journalTab!=2) return false;
            if(id=="nightDetours" || id=="nightBooths") {
                boothChoice=id=="nightBooths" && boothChoice==0?1:0;
                signChoice=id=="nightDetours" && signChoice==0?1:0;
                if(AttractionColumn>0) journalItem=journalItem/4*4+AttractionColumn;
                ClearChoices(options); focus=0;
                return true;
            }
            if(!id.StartsWith("nightSign",System.StringComparison.Ordinal)) return false;
            if(int.TryParse(id.Substring(9),out int sign) && sign>0) {
                if(boothChoice!=0 && sign<=NightBooth.Count) boothChoice=sign;
                if(signChoice!=0 && sign<=NightDetour.Count) signChoice=sign;
            }
            return true;
        }
    }
}
