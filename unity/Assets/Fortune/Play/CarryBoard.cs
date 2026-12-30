using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using Bag=Sillyeok.NightCarry;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int caseView=-1;
        bool HasCarry => OnNight && Trip.Carries;
        static readonly int[] ParcelPaint={Sun,Aqua,0xffaa83,0xd5afff,0xff8aa4};
        static readonly string[] ParcelLines={
            "곰이 내 월급보다 커.","당첨금은 병원비로.","귀부터 빼라니까!","말이 왜 날아와?","핀볼 기계는 어디 가고?",
            "꽉 잡아! 오리 말고!","숨은 쉬어져?","이거 구명환 맞아?","여름까지 안 녹겠네.","반대쪽은 당신이 신어.",
            "봉지는 제가 먹나요?","유통기한 봤어?","축하할 일이 없는데.","배달비 네가 내.","국물은 다 샜어.",
            "뒤에 너 또 있어.","왜 얘만 자는데?","예고편이 이 정도야?","나 깨우려고 그랬어?","한 병 더 생겼다!",
            "내 귀 아직 붙어 있어?","실내 금지라고!","그 얘기도 나갔어?","볼륨 좀 내려 줘.","바람만 넣었는데!"
        };
        string EmployeeName(int seat) => Roster.Names[game.Players[seat].Hero];
        string CaseChange(int to,int amount) => (to<0?"적":EmployeeName(to))+" "+(amount>0?"+":"")+amount;
        string ParcelReply(Outtake cut)
        {
            var c=Trip.Cases[cut.Round/4-1];
            if(c.Delta==0) return "완충재만 한 상자.";
            if(c.To<0 && c.Delta>0) return "저쪽도 직원 할인돼?";
            if(c.To>=0 && cut.Left==0 && c.Delta<0) return "서명은 누가 해?";
            if(c.To!=c.Aim) return "제 이름 아닌데요.";
            return ParcelLines[cut.Parcel-1];
        }
        int DefaultCase => Mathf.Clamp(Trip.Leg-(Trip.Boss && Trip.Settled>Trip.Leg?0:1),0,4);

        void CarryNotice()
        {
            int z=Trip.Origin;
            int by=Trip.Incoming.Sender;
            bool hot=Area("nightCarry",403,147,777,46);
            ui.Box(403,147,777,46,hot?Sun:Ink,10,.97f);
            ui.Words("F10    "+EmployeeName(by)+"의 "+Bag.Names[z]+"   ·   다른 팀원이 일반 행동을 하면 열립니다",
                413,146,758,45,21,hot?Ink:ParcelPaint[z/5]);
        }

        void InspectCases()
        {
            var n=Trip;
            int leg=caseView<0?DefaultCase:caseView, z=n.Zones[leg];
            var item=leg<n.Cases.Length?n.Cases[leg]:null;
            bool used=item?.Opened==true;
            int hue=ParcelPaint[leg];
            int sent=n.Cases.Length;
            Paper(45,205,585,633,Ink,12);
            ui.Words("인계 대장",78,218,251,64,34,Sun,Left);
            ui.Words("개봉  "+n.OpenedCases+"   /   발송  "+sent,321,226,277,53,23,Aqua,Right);
            for(int i=0;i<5;i++) {
                float y=295+i*103;
                int home=n.Zones[i];
                var note=i<sent?n.Cases[i]:null;
                bool hit=Area("nightCase"+i,68,y,540,94);
                int fg=i==leg || hit?Ink:Milk, back=i==leg?ParcelPaint[i]:hit?Milk:Indigo;
                ui.Box(68,y,540,94,back,8);
                ui.Oval(118,y+47,71,71,Ink);
                ui.Words((i+1)+"→"+(i+2),82,y+12,72,70,21,ParcelPaint[i]);
                ui.Words(Bag.Names[home],171,y+5,280,43,25,fg,Left);
                string where=C.Zone[home]+"  →  "+C.Zone[n.Zones[i+1]];
                ui.Words(where,171,y+48,419,35,18,fg,Left);
                string status=note==null?n.Leg<i?"예정":"포장 전":note.Opened?
                    CaseChange(note.To,note.Delta):n.Leg>i+1 || n.Leg==i+1 && n.Boss?"미개봉":"이동 중";
                ui.Words(status,405,y+5,179,42,20,fg,Right);
            }
            Paper(647,205,907,633,Milk,13);
            ui.Box(667,220,867,111,Ink,8);
            ui.Oval(735,276,94,94,hue);
            ui.Rival(4*z+3,735,318,97,87,false,1,-5,rim:2);
            ui.Words(C.Zone[z]+"   /   "+Bag.Names[z],811,223,679,55,28,hue,Left);
            string facts=item==null?"보스전에서 마지막으로 행동한 직원이 다음 구역에 보내.":
                "기본 1   +   부업 "+n.Earned(leg)+"   +   보스 승리 "+n.WinnerAt(leg*4+3)+"      /      "+NightStunt.MotorText(z);
            ui.Words(facts,812,275,677,46,20,Milk,Left);
            if(item==null) {
                ui.Words("다음 구역에 도착하면",690,351,798,62,33,Berry,Left);
                ui.Words("보낸 직원은 이 짐을 직접 열 수 없어.\n세 길 중 다른 직원이 보통 표로 행동하면 한 번 열려.\n놀이기구에 탄 차례나 금박이 붙은 카드는 지나가.",
                    692,410,813,124,23,Ink,Left);
                ui.Words("위력은 기본 1에 부업 도장, 보스 승리, 받는 직원의 합작 단계와\n출발지 보너스를 더해. 첫 타에 승부가 나면 다음 길까지 기다려.",
                    692,540,805,109,21,Indigo,Left);
            } else {
                int sender=item.Sender, aim=Bag.Aim(n.Kits[sender]);
                ui.Portrait(true,game.Players[sender].Hero,694,341,84,false);
                ui.Words("보낸 직원   "+EmployeeName(sender)+"   /   "+NightWork.Dept[aim],795,340,492,44,23,Indigo,Left);
                ui.Words("기질로 정한 주소    ›    "+Bag.Address[aim],795,380,697,43,25,Ink,Left);
                if(used) {
                    int seat=item.Opener, e=Bag.Effect(n.Kits[seat]);
                    ui.Portrait(item.Helpful,game.Players[seat].Hero,694,435,84,false);
                    ui.Words("받은 직원   "+EmployeeName(seat)+"   /   "+NightWork.Dept[e],795,434,512,44,23,Indigo,Left);
                    ui.Words("보조 계열의 효과    ›    "+Bag.Filling[e],795,474,650,43,24,Ink,Left);
                    int rank=Bag.RankAt(n.Kits[seat],item.Key), bonus=NightStunt.Bonus(z,n.Kits[seat]);
                    ui.Words("가방 "+Bag.Base(n,leg)+"   +   합작 "+rank+"   +   출발지 "+bonus+"   =   위력 "+Bag.Power(n,leg,seat,item.Key),
                        694,528,818,50,21,Indigo,Left);
                    ui.Box(686,584,828,59,item.Trouble?0xffb099:Mint,7);
                    ui.Words((item.Key%4+1)+"길   /   "+Bag.Stamp(z,item.Face)+"     추첨 "+CaseChange(item.Aim,item.Raw)+"    →    실제 "+CaseChange(item.To,item.Delta),
                        694,583,812,59,22,Ink);
                } else {
                    bool expired=n.Leg>leg+1 || n.Leg==leg+1 && n.Boss;
                    int at=Math.Max(n.Key,(leg+1)*4);
                    ui.Words(expired?"세 길이 끝나서 개봉하지 못했어.":"다음 일반전에서 열 수 있는 동료    /    지금 가진 장비 기준",700,433,806,43,21,Berry,Left);
                    if(!expired) {
                        int r=0;
                        for(int j=0;j<game.Count;j++) if(j!=sender) {
                            int effect=Bag.Effect(n.Kits[j]);
                            float y=485+r++*55;
                            ui.Box(689,y,825,49,DeptColor[effect],8);
                            ui.Words(EmployeeName(j)+"   ·   "+NightWork.Dept[effect],712,y,283,49,22,Ink,Left);
                            ui.Words(Bag.Filling[effect],992,y,330,49,21,Ink,Left);
                            ui.Words("위력 "+Bag.Power(n,leg,j,at),1323,y,165,49,22,Ink,Right);
                        }
                    } else ui.Words("보스전에는 따라오지 않아. 다음 구역에는 새 짐이 와.",
                        702,498,797,90,22,Indigo,Left);
                }
            }
            Dashes(689,661,822,Indigo);
            for(int i=0;i<4;i++) {
                float x=692+410*(i%2),y=671+66*(i/2);
                bool lit=used && Bag.Kind(item.Face)==i;
                ui.Box(x,y,402,60,lit?hue:0xdde3f3,6);
                ui.Words(Bag.Rates[i]+"   "+(i==3?Bag.Burst[leg]:Bag.Type[i]),x+14,y,376,30,18,Ink,Left);
                ui.Words(Bag.RuleAt(z,i),x+14,y+28,376,30,18,Indigo,Left);
            }
            ui.Words("짐을 연 뒤 장비와 방어막이 적용돼.   F10   닫기",692,801,810,29,16,Indigo,Right);
        }
    }
}
