using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int collected,fresh;
        bool albumOpen;
        const string AlbumVersion="festival.keepsakes.v1.";
        string ProfileKey(string key)
        {
#if FESTIVAL_PROBE
            return AlbumVersion+System.IO.Path.GetFileName(folder??"sandbox")+"."+key;
#else
            return AlbumVersion+key;
#endif
        }
        string AlbumKey(int id) => ProfileKey(id.ToString());

        void ReadAlbum()
        {
            collected=0;
            bestBingo=PlayerPrefs.GetInt(ProfileKey("bingo"),0);
            // Any seven lines on a 3x3 card also complete the eighth.
            if(bestBingo<0 || bestBingo>8 || bestBingo==7) bestBingo=0;
            for(int i=0;i<Keepsakes.Count;i++)
                if(PlayerPrefs.GetInt(AlbumKey(i),0)==1) collected|=1<<i;
        }

        void Collect()
        {
            int earned=Keepsakes.Earned(game,me);
            fresh=earned&~collected;
            int lines=new BingoView(game.Bingo).Total;
            if(fresh==0 && lines<=bestBingo) return;
            bestBingo=Mathf.Max(bestBingo,lines);
            collected|=fresh;
#if FESTIVAL_PROBE
            if(kind!="solo") return;
#endif
            // Monotone unlocks, one versioned key per sticker. Never write credentials or a name.
            if(lines==bestBingo) PlayerPrefs.SetInt(ProfileKey("bingo"),bestBingo);
            for(int i=0;i<Keepsakes.Count;i++)
                if((fresh&(1<<i))!=0) PlayerPrefs.SetInt(AlbumKey(i),1);
            PlayerPrefs.Save();
        }

        string AlbumTitle => fresh==0?"기념 딱지   "+Keepsakes.Total(collected)+" / "+Keepsakes.Count:
            "새 딱지   +"+Keepsakes.Total(fresh);

        void Album()
        {
            ui.Art("MarketGate",-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.87f);
            ui.Box(0,0,1600,9,Sun);
            ui.Badge(62,40,247,60,Sun);
            ui.Words("복작시장   /   수첩",63,39,240,56,24,Ink);
            ui.Words("기념 딱지",344,27,540,86,54,White,TextAnchor.MiddleLeft,2);
            ui.Words("모은 딱지    "+Keepsakes.Total(collected)+" / "+Keepsakes.Count,1022,37,492,70,33,Aqua,TextAnchor.MiddleRight);
            ui.Words("장원전에서 겪은 일을 모아 두는 곳. 딱지는 결산 때 붙어요.",73,112,955,47,24,Milk,TextAnchor.MiddleLeft);
            ui.Words(bestBingo==8?"황금 빙고   /   8줄 완성":"사고 빙고 최고 기록    "+bestBingo+"줄",
                1030,112,480,47,25,Sun,TextAnchor.MiddleRight);
            for(int i=0;i<Keepsakes.Count;i++) {
                bool found=(collected&(1<<i))!=0,newOne=(fresh&(1<<i))!=0;
                float x=64+494*(i%3),y=180+189*(i/3);
                int rim=newOne?Sun:found?Aqua:Indigo;
                ui.Box(x+2,y+6,479,172,Ink,11);
                ui.Box(x,y,479,172,rim,11);
                ui.Box(x+5,y+5,469,162,found?Milk:Ink,10);
                ui.Art("Keepsakes",i,x+13,y+11,149,149,false,found?1:.36f,0,found?White:Slate);
                ui.Words("0"+(i+1),x+178,y+12,55,32,18,found?Indigo:Slate,TextAnchor.MiddleLeft);
                if(newOne) {
                    ui.Box(x+355,y,114,38,Sun,6);
                    ui.Words("새 딱지",x+354,y-1,111,36,19,Ink);
                }
                ui.Words(Keepsakes.Names[i],x+175,y+43,287,49,31,found?Ink:Slate,TextAnchor.MiddleLeft);
                ui.Words(Keepsakes.Clues[i],x+176,y+92,276,64,21,found?Indigo:White,TextAnchor.MiddleLeft);
            }
            ui.Words("이 PC에 보관해요.  딱지를 몇 장 모아도 당첨 확률은 같아요.",72,782,1110,65,23,Milk,TextAnchor.MiddleLeft);
            Button("closeAlbum",page==Page.Book?"수첩으로":"결산으로",1259,775,264,78,Sun,28);
        }
    }
}
