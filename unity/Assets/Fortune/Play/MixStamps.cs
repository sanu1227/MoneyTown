using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using M=Sillyeok.NightMix;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void GearStamps()
        {
            for(int i=0;i<4;i++) {
                string label=M.Targets[i]+"    "+C.Bits(Stamps.Combined(i))+" / 16";
                Button("nightSealHead"+i,label,48+242*i,287,231,63,stampLeg==i?Sun:Indigo,22);
            }
            int start=16*stampLeg;
            for(int i=0;i<16;i++) {
                int id=start+i;
                bool own=Stamps.SeenGear(id,true),friend=Stamps.SeenGear(id,false);
                float x=49+242*(i%4),y=366+(i/4)*124;
                bool hot=Area("nightIndex"+i,x,y,231,113);
                int fill=PressColor(journalItem==i,hot,own || friend);
                int ink=PaperText(fill);
                ui.Box(x,y,231,113,fill,7);
                ui.Box(x+9,y+9,51,42,DeptColor[i%4],6);
                ui.Words((id+1).ToString("00"),x+10,y+8,49,41,20,Ink);
                ui.Words(M.Names[id/4],x+66,y+6,155,44,21,ink);
                ui.Words(M.Soles[i%4],x+10,y+57,94,44,18,ink);
                ui.Box(x+107,y+59,111,40,own?Aqua:friend?Sun:Ink,6);
                ui.Words(own&&friend?"둘 다":own?"직접":friend?"동료":"미발견",
                    x+111,y+56,102,46,18,own||friend?Ink:Slate);
            }
            int index=start+journalItem,code=M.Start+index;
            Paper(1028,280,521,575,Milk);
            ui.Words("직접   "+Stamps.MyGear+"     동료   "+Stamps.FriendsGear+"     합계   "+Stamps.GearCount+" / 64",
                1058,299,459,58,22,Berry);
            Dashes(1064,367,445,Ink);
            ui.Words(M.Label(code)+"  ·  "+M.Soles[M.Shoe(code)],1055,388,465,59,28,Ink);
            ui.Words(M.Targets[stampLeg]+"     /     "+M.Coats[M.Coat(code)],1058,454,458,50,22,Indigo);
            ui.Words(M.Boots[M.Shoe(code)],1059,503,455,49,22,Indigo);
            ui.Box(1061,573,453,89,Ink,8);
            ui.Words("“"+GearTalk[index/4]+"”",1072,575,431,82,23,Sun);
            ui.Words("같은 조합은 한 번만 세. 보스전 뒤에 기록돼.",1056,674,464,51,19,DeepSea);
            Button("nightSealPlayGear","한 턴 시연    /    기록 제외",1063,749,448,69,Sun,24);
        }
    }
}
