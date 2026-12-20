using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int trialSign,signChoice;
        static string SignName(int sign) => C.StreetNames[(int)NightDetour.Type(sign)];
        static readonly int[] SignColors={Aqua,0xff88b4,0x85dafa,0xffac67,0xff8582,Sun};

        void CatalogSigns(int zone)
        {
            ui.Box(972,300,559,82,Ink,7);
            ui.Panorama(Roads[zone],.79f,977,305,549,72);
            ui.Box(977,305,549,72,Ink,5,.79f);
            ui.DetourIcon(0,1016,341,66,-6);
            ui.Words(C.Zone[zone]+"   /   셋째 길",1060,307,441,38,24,White,Left);
            ui.Words("원정에서 기본 길 50%   ·   샛길 합계 50%",1060,344,444,31,18,Aqua,Left);
            for(int i=1;i<=NightDetour.Count;i++) {
                int sign=i;
                float y=391+(i-1)*72;
                bool hot=Area("nightSign"+i,974,y,552,66);
                bool selected=signChoice==i;
                int ink=hot || selected?Ink:White;
                ui.Box(974,y,552,66,hot?Sun:selected?SignColors[i]:Indigo,6);
                ui.DetourIcon(i,1014,y+33,62,hot?-8:0);
                ui.Words(SignName(sign),1060,y+1,292,34,23,ink,Left);
                ui.Words(NightDetour.Percent[i]+"%",1360,y+1,140,34,23,selected || hot?Ink:SignColors[i],Right);
                ui.Words(C.Orders[(int)NightDetour.Type(sign)],1060,y+34,453,29,18,ink,Left);
            }
            ui.Words("앞의 두 길은 자동 진행   ·   수첩에 기록 안 함",976,747,550,35,18,DeepSea);
            Button("nightDetours","D   기본 길",988,787,181,46,Indigo,20);
            Button("nightPractice",SignName(signChoice)+" 연습   ›",1186,787,324,46,Sun,22);
        }

        bool PickSign(string id)
        {
            if(page!=Page.Journal || journalTab!=2) return false;
            if(id=="nightDetours") {
                signChoice=signChoice==0?1:0;
                if(signChoice>0) journalItem=journalItem/4*4+2;
                ClearChoices(options); focus=0;
                return true;
            }
            if(!id.StartsWith("nightSign",System.StringComparison.Ordinal)) return false;
            if(signChoice!=0 && int.TryParse(id.Substring(9),out int sign) && sign>=1 && sign<=NightDetour.Count)
                signChoice=sign;
            return true;
        }
    }
}
