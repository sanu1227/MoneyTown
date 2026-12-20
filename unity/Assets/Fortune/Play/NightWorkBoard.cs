using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool HasWork => OnNight && game.Turn?.Expanded==true;
        int SheetCount => HasHabits?SheetPages.Length:HasTraffic?9:HasCarry?8:HasMix?7:HasStunts?6:HasWork?5:4;
        static readonly int[] DeptColor={0xff9e79,0x93f5cd,0xffd757,0xd8b1ff};

        string JobStatus()
        {
            var n=Trip;
            if(n.Boss) return n.PunchesLeft==0?"합작기   ·   도장 없음":"보통 카드로 합작기 "+n.PunchesLeft+"회";
            return n.TaskDone?"부업 완료    ·    도장 "+n.Earned(n.Leg)+" / 3":"부업    "+NightWork.Jobs[n.TaskIndex];
        }

        void ShowWork(HitBeat beat)
        {
            var n=Trip;
            if(sample!=null || game.Turn.Step==TurnStep.Showing) return;
            bool justEarned=n.TaskDone && Present>=n.WorkAt && Present-n.WorkAt<32;
            bool usingBonus=n.Boss && game.Streak==0 && n.WorkRoll>0 && game.Roll==n.WorkRoll &&
                game.Actor>=0 && !game.Between && game.Phase==Phase.Fight;
            bool hit=beat.Hit!=null && beat.Hit.Combo>0 && beat.Landed && beat.Age<13;
            // During the reveal the centre banner owns the action. Only a newly
            // completed job or a live combo needs a second line of feedback.
            if(!game.Picking && !justEarned && !usingBonus && !hit) return;
            if(game.Picking && HasStunts && Street) {
                bool hover=Area("nightWork",1196,90,188,52);
                ui.Box(1196,90,188,52,hover?Milk:justEarned?Sun:Ink,8,.96f);
                ui.Words("F6   부업 "+n.Earned(n.Leg)+"/3",1200,90,180,51,20,hover||justEarned?Ink:Milk);
                if(hover) {
                    ui.Box(1196,148,381,47,Ink,8,.96f);
                    ui.Words(JobStatus(),1204,148,365,46,20,Aqua);
                }
                return;
            }
            int ink=justEarned?Sun:usingBonus||hit?Aqua:Ink;
            float y=game.Picking?90:134;
            if(justEarned && feedback>0) y+=10*Hop((Present-n.WorkAt)/15);
            string caption=justEarned?(n.WorkBy<0?"상대":NameOf(n.WorkBy))+" 덕에 부업 완료!":
                usingBonus?NightWork.Names[NightWork.Combo(n.Kits[game.Actor])]:
                hit?NightWork.Names[beat.Hit.Combo-1]+" 발동":JobStatus();
            if(Area("nightWork",1196,y,381,54)) ui.Box(1191,y-4,391,62,Aqua,10);
            ui.Box(1196,y,381,54,ink,9,.96f);
            ui.Words("F6",1209,y,54,52,19,ink==Ink?Sun:Indigo);
            ui.Words(caption,1265,y,293,51,20,ink==Ink?Milk:Ink,Left);
        }

        void InspectWork()
        {
            var n=Trip;
            var k=n.Kits[nightSeat];
            InspectSeats();
            if(n.Tandems && duetSheet) { ActSheet(); return; }
            Paper(47,291,681,551,Milk);
            ui.Box(63,306,649,85,Ink,10);
            ui.Words((n.Leg+1)+"구간    "+C.Zone[n.Zone],87,310,400,75,32,Sun,Left);
            ui.Words("부업 "+n.Earned(n.Leg)+" / 3",490,315,196,64,26,Aqua,Right);
            for(int i=0;i<3;i++) {
                int task=NightWork.Task(n.Zone,i),key=n.Leg*4+i;
                bool now=n.Round==i,complete=(n.WorkDone&(1<<key))!=0;
                bool passed=n.Round>i || now && (game.Phase==Phase.Result || game.Phase==Phase.Replay);
                int color=complete?DeepSea:now&&!passed?Berry:Indigo;
                float y=410+i*96;
                ui.Box(75,y,621,88,now?0xffe092:0xdfe5f7,7);
                ui.Box(84,y+8,105,72,color,8);
                ui.Words(complete?"도장":passed?"종료":now?"진행 중":(i+1)+"길",88,y+8,97,70,22,White);
                ui.Words(NightWork.Titles[task],208,y+1,263,44,25,Ink,Left);
                ui.Words(C.StreetNames[(int)n.GoalAt(n.Leg,i)],475,y+1,197,44,20,Indigo,Right);
                ui.Words(NightWork.Jobs[task],209,y+42,464,39,21,Indigo,Left);
            }
            Dashes(80,706,607,Ink);
            ui.Words("보스전 합작기   "+n.Spent(n.Leg)+"회 사용  /  "+n.PunchesLeft+"회 남음",83,716,601,52,26,Ink,Left);
            ui.Words(n.IsStreetTrial?n.Parade!=0?"첫길 퍼레이드가 끝나면 연습 종료.":n.Booth!=0?"부스 한 경기가 끝나면 연습 종료.":n.Detour!=0?"샛길 하나가 끝나면 연습 종료.":"일반전 연습은 세 길까지만 진행해.":"이번 구역 보스전에서 보통 표가 나오면\n우리 편 행동 순서대로 한 장씩 자동 사용해.",83,770,614,61,19,Indigo,Left);

            int combo=NightWork.Combo(k),lead=combo/4,support=combo%4;
            int colorA=DeptColor[lead],colorB=DeptColor[support];
            Paper(748,291,807,551,Ink);
            ui.Box(766,307,771,120,colorA,8);
            ui.Portrait(true,game.Players[nightSeat].Hero,774,300,125,false);
            ui.Words(NightWork.Names[combo],915,312,452,67,38,Ink,Left);
            ui.Words(NameOf(nightSeat)+"    /    "+NightWork.Dept[lead]+" × "+NightWork.Dept[support],919,374,548,43,22,Indigo,Left);
            ui.Box(1385,330,126,58,Ink,7);
            ui.Words(NightWork.Rank(k)+"단계",1389,331,117,53,23,Milk);
            for(int i=0;i<2;i++) {
                int family=i==0?k.Main:k.Support;
                int dept=i==0?lead:support;
                float y=442+89*i;
                ui.Box(779,y,165,75,i==0?colorA:colorB,9);
                ui.Words(i==0?"기질":"보조",786,y,150,31,17,Ink);
                ui.Words(C.Family[family],786,y+26,150,45,25,Ink);
                ui.Words(NightWork.Dept[dept],962,y,152,74,22,i==0?colorA:colorB,Left);
                ui.Words(i==0?NightWork.Lead[dept]:NightWork.Assist[dept]+NightWork.Amount(k),
                    1104,y,402,74,22,White,Left);
            }
            Dashes(780,626,728,Slate);
            for(int i=0;i<4;i++) {
                float x=780+i*185;
                bool got=i==0 || (i==1?k.Form>=0:i==2?k.Pieces>=2:k.Pieces>=3);
                ui.Box(x,649,172,61,got?Sun:Indigo,6);
                ui.Words(i==0?"기본 1":i==1?"스킬 변형 +1":i==2?"2세트 +1":"3세트 +1",x+3,649,166,59,19,got?Ink:Slate);
            }
            string progress=(k.Form>=0?C.Form[k.Form]:"스킬 변형 대기")+"    /    "+GearLine(k);
            ui.Words(progress,782,718,719,52,22,Aqua,Left);
            if(n.Tandems) {
                ui.Clapper(1,821,790,73,1,7);
                ui.Words("일반전   ·   두 사람의 특성이 만나면?",875,770,373,49,20,Milk,Left);
                Button("nightDuet","J   즉석 콤비  ›",1261,770,253,49,Sun,22);
            } else ui.Words("원래 표적과 체력을 먼저 확인해. 다음엔 특성과 장비가 이어져.",781,770,734,46,19,Milk,Left);
        }
    }
}
