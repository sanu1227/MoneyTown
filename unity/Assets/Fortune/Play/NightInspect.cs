using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        string DamageLabel(Impact h)
        {
            if(h==null) return "";
            int move=MoveArt(h);
            if(move>=0) return C.StageMove[move];
            if(h.Tape>0) return NightTape.Names[NightTape.Id(h.Tape)];
            if(h.Combo>0) return NightWork.Names[h.Combo-1];
            if(NightScratch.Is(h.Source-1)) return NightScratch.Label(h.Source-1);
            if(NightTune.Is(h.Source-1)) {
                var repair=OpenTune(Trip.Leg);
                return repair.Matches(h)?TuneName(repair):NightTune.Title;
            }
            if(NightKick.Is(h.Source-1)) {
                var boot=OpenKickNote(Trip.Leg);
                return boot.Matches(h)?KickName(boot):NightKick.Title;
            }
            if(NightDodge.Is(h.Source-1)) {
                var note=OpenDodgeNote(Trip.Leg);
                return note.Matches(h)?DodgeName(note):NightDodge.Title;
            }
            if(NightCharm.Is(h.Source-1)) {
                var note=OpenCharmNote(Trip.Leg);
                return note.Matches(h)?CharmName(note):NightCharm.Title;
            }
            if(NightFizz.Is(h.Source-1)) {
                var drink=Trip.DrinkAt(Trip.Leg);
                return drink.Seen && Present>=drink.At+HitBeat.Flight?SodaName(drink.Id,drink.Result):NightFizz.Title;
            }
            if(NightRescue.Is(h.Source-1)) {
                var a=Trip.RescueAt(Trip.Leg);
                return a.Matches(h) && Present>=a.At+HitBeat.Flight?NightRescue.Result(a.Id,a.Result):NightRescue.Title;
            }
            if(HasPair(h)) return PairLabel(Trip.TandemAt(Trip.Leg));
            return h.Source>0?C.Label(h.Source-1):h.Cause==Technique.Duet?"합동기":
                h.Cause==Technique.Overtime?"연장전":h.From<0?"상대 행동":"기본 행동";
        }
        static string StatLine(NightStatus st)
        {
            string result="";
            if(st.Shield>0) result+="  방어막 "+st.Shield;
            if(st.Spark) result+="  불씨";
            if(st.Charge) result+="  전하";
            if(st.Ice) result+="  서리";
            if(st.Magnet) result+="  자석";
            if(st.Salt) result+="  소금";
            if(st.Sugar) result+="  설탕";
            if(st.Balloons>0) result+="  풍선 "+st.Balloons;
            if(st.Pending>0) result+="  예약 "+st.Pending;
            if(st.Summons>0) result+="  소환 "+st.Summons;
            return result.TrimStart();
        }
        void InspectNight()
        {
            if(Street) DrawRoad();
            else ui.Art(Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.8f);
            SheetHeader();
            if(nightTab==0) InspectGear();
            if(nightTab==1) InspectRoute();
            if(nightTab==2) InspectStrikes();
            if(nightTab==3) InspectOutlook();
            if(nightTab==4 && HasWork) InspectWork();
            if(nightTab==5 && HasStunts) InspectRides();
            if(nightTab==6 && HasMix) {
                if(tunePanel && HaveTools) RepairSheet();
                else if(kickPanel && HaveShoes) ShoeSheet();
                else if(dodgePanel && HaveCourt) CourtSheet();
                else if(charmPanel && HavePendants) CharmPanel();
                else if(drinkPanel && Trip.Drinks) DrinkPanel();
                else InspectMix();
            }
            if(nightTab==7 && HasCarry) InspectCases();
            if(nightTab==8 && HasTraffic) InspectRoads();
            if(nightTab==9 && HasHabits) InspectHabit();
        }

        void InspectSeats()
        {
            int count=game.Count;
            float w=1516f/count;
            for(int i=0;i<count;i++) {
                float x=46+w*i;
                bool hot=Area("nightSeat"+i,x,195,w-13,77);
                int hero=game.Players[i].Hero;
                bool veteran=network?room.Seats[i].Veteran:i==me && Notes.Shifts>=72;
                bool chosen=nightSeat==i;
                ui.Box(x,197,w-12,74,veteran?Sun:Colors[hero],9);
                ui.Box(x+6,202,w-24,63,chosen?Milk:hot?Aqua:Ink,7);
                ui.Portrait(true,hero,x+13,195,73,false);
                ui.Words((i+1)+"   "+(i==me?"나  ·  ":"")+NameOf(i),x+95,202,w-128,62,25,hot||chosen?Ink:White,Left);
            }
        }

        void InspectGear()
        {
            InspectSeats();
            var k=Trip.Kits[nightSeat];
            for(int i=0;i<12;i++) {
                int code=k.Items[i];
                float x=47+i%3*304,y=292+i/3*122;
                bool selectedCell=nightSlot==i,hot=Area("nightSlot"+i,x,y,293,112);
                bool bright=selectedCell||hot||code>=0;
                int color=selectedCell?Sun:hot?Aqua:code>=0?Milk:Indigo;
                ui.Box(x,y,293,112,color,7);
                if(code>=0) {
                    ItemIcon(code,x+53,y+56,75);
                    ui.Box(x+8,y+4,72,6,Tints[code/14]);
                } else ui.Words("?",x+11,y+8,75,89,43,hot||selectedCell?Ink:Slate);
                ui.Words(C.SlotName[i],x+101,y+6,174,29,18,bright?DeepSea:Slate,Left);
                ui.Words(code<0?Arrival(C.RewardAt(i)):C.Label(code),x+101,y+33,176,44,22,bright?Ink:White,Left);
                string state=code<0?"자동 지급":k.FormSlot==i && (k.Used&NightKit.FormFlag)==0?
                    (k.CanPlay(i)?"현재 손패 · 변형":"변형 대기"):k.CanPlay(i)?"현재 손패":
                    i==10 && k.Ultimate(Trip.Boss)?"발동 대기":k.FiredSlot(i)?"발동 기록 있음":"장착";
                if(HasTape && code>=0 && (i==2 || i==3) && NightTape.Available(k,Trip.Leg)) {
                    ui.TapeIcon(0,x+69,y+87,43);
                    state=k.CanPlay(i)?"현재 손패 · 개조":"개조 대기";
                }
                if(i==11 && Trip.Ribbons && code>=0) {
                    int ribbon=NightRibbon.Id(k);
                    Bow(ribbon,x+78,y+82,46);
                    state=Trip.Tie(nightSeat).Seen?"리본 발동 기록":NightRibbon.Color[ribbon%4]+" 리본";
                }
                if(i==3 && Trip.Recipes) {
                    if(code<0) state="비밀 메뉴 "+FamilyOdds(k.Weight(k.Items[2]/C.PerFamily));
                    else if(NightRecipe.Id(k)>=0)
                        state=(k.Used&NightRecipe.Flag)==0?"비밀 메뉴 대기":"비밀 메뉴 사용";
                    else if(Trip.Transfers && NightTransfer.Paired(k)) {
                        var a=Trip.Transfer(nightSeat);
                        if(a.Seen && Present>=a.At+HitBeat.Flight) {
                            state="환승   "+NightTransfer.Names[a.Result];
                            ui.Tram(a.Result,x+68,y+82,54);
                        } else state=k.Hand==2?"환승   무기만 남음":"환승   확률 보기";
                    }
                }
                ui.Words(state,x+101,y+76,173,27,16,bright?Berry:Slate,Left);
            }
            ui.Words(NextHand(k),56,786,408,64,23,Sun,Left);
            ui.Words("기질 "+C.Family[k.Main]+" 50%  ·  보조 "+C.Family[k.Support]+" 30%  ·  그 외 20%",406,781,532,71,20,White,Right);
            InspectPart(k);
        }

        void InspectPart(NightKit k)
        {
            int slot=nightSlot,code=k.Items[slot];
            Paper(973,288,579,561,Milk);
            ui.Words(C.SlotName[slot]+(code>=0?"   /   "+C.Family[code/14]:""),1015,312,286,43,22,DeepSea,Left);
            if(code>=0) {
                DrawBadge(k,slot);
                ItemIcon(code,1074,425,113,false,-4);
                ui.Words(C.Label(code),1152,369,359,68,31,Ink,Left);
                string detail=slot==11?"준 사람   "+NameOf(k.Giver):slot==3 && Trip.Recipes && NightRecipe.Id(k)>=0?
                    "두 번째 발동부터 기본 스킬":k.FormSlot==slot?
                    ((k.Used&NightKit.FormFlag)==0?"첫 발동 때 변형":"이번 전투 변형 사용함"):
                    HasMix && slot>=7 && slot<=9?GearLine(k):
                    k.FiredSlot(slot)?"이번 원정에서 발동":"아직 발동 전";
                if(slot==3 && Trip.Transfers && NightTransfer.Paired(k)) TransferSwitch(k);
                else ui.Words(detail,1154,427,350,53,21,Berry,Left);
                ui.Words(C.Info(code),1016,489,488,87,22,Indigo,Left);
            } else {
                ui.Words(Arrival(C.RewardAt(slot))+" 때 지급",1013,367,489,82,32,Ink,Left);
                ui.Words(slot==3 && Trip.Transfers?
                    "다른 계열이면 환승   "+FamilyOdds(70-k.Weight(k.Items[2]/C.PerFamily))+"\n같은 계열이면 비밀 메뉴   "+FamilyOdds(k.Weight(k.Items[2]/C.PerFamily)):
                    slot==11?"친구가 열어 주는 선물 셋 중 하나. 각각 1/3이야.":
                    "기질과 보조 계열이 나올 확률은 합쳐서 80%. 나머지 14계열은 각각 약 1.43%야.",
                    1016,461,487,105,22,Indigo,Left);
            }
            Dashes(1011,593,496,Ink);
            int f=k.Form,gear=k.Suit;
            bool outfit=slot>=7 && slot<=9;
            if(Trip.Ribbons && (slot==10 || slot==11)) RibbonDetails(k);
            else if(Trip.Recipes && slot==3 && code<0) MenuCandidates(k);
            else if(Trip.Recipes && slot==3 && NightRecipe.Id(k)>=0) MenuDetails(k);
            else if(Trip.Transfers && slot==3 && NightTransfer.Paired(k) && !baseSkillView) TransferDetails(k);
            else if(HasHabits && slot>=4 && slot<=6) TraitLink(k,slot-4);
            else if(f<0 && HasTape && slot>=1 && slot<=3 && code>=0) {
                TapePanel(k,slot);
            } else if(outfit && gear>=0) {
                string next=Trip.Rescues && k.Pieces==3?"수습반":Trip.Bonuses && NightBonus.Id(k)>=0?"사은품":null;
                ui.Words(C.Suit[gear]+"   /   "+k.Pieces+"세트",1013,611,next!=null?306:492,46,24,Berry,Left);
                if(next!=null) Button("nightClothes","F8   "+next,1327,604,172,53,Sun,21);
                ui.Words("2개    "+C.Two[gear],1015,661,489,67,20,DeepSea,Left);
                ui.Words("3개    "+C.Three[gear],1015,735,489,73,20,k.Pieces==3?DeepSea:Indigo,Left);
            } else if(outfit && HasMix) {
                int mix=NightMix.Code(k);
                ui.Words(mix<0?"겹치면 세트, 다르면 짝짝이":NightMix.Label(mix)+"   /   "+NightMix.Soles[NightMix.Shoe(mix)],1016,604,488,48,24,Berry,Left);
                ui.Words(mix<0?"머리·작업복·신발의 계열이 전부 다르면\n장비 세 개가 모여 추가타를 만들어.":NightMix.Detail(mix),
                    1016,656,488,74,21,Ink,Left);
                Button("nightClothes",drinkPanel?"장비 조합 보기":"F8   장비 조합 보기",1016,750,482,61,Sun,23);
            } else if(outfit) {
                ui.Words("세트 효과",1016,611,488,47,25,Berry,Left);
                ui.Words(code<0?"같은 계열의 방어구가 두 개면 세트 효과가 붙어. 세 개면 효과가 하나 더 생겨.":
                    "2개    "+C.Two[code/14]+"\n3개    "+C.Three[code/14],1014,661,485,131,20,Indigo,Left);
            } else {
                string combo=f<0?"아직 맞는 스킬이 없어":C.Form[f];
                ui.Words("변형   /   "+combo,1017,610,493,53,24,Berry,Left);
                ui.Words(f<0?"궁합이 맞으면 전투마다 첫 발동이 변형돼.\n"+Pairing(k.Weapon,0)+"\n"+Pairing(k.Weapon,1):
                    Pairing(k.Weapon,f%2)+"\n전투당 첫 발동   "+C.FormEffect[f],1017,668,488,131,21,Indigo,Left);
            }
        }

        // A visit is recorded on entry. It has no result until the last
        // hit lands. A road skipped after a knockout remains unplayed.
        int RouteOutcome(int key) => key==Trip.Key && (game.Phase==Phase.Draw || InFight || BeforeLanding)?-1:Trip.WinnerAt(key);

        void InspectPracticeRoute()
        {
            var n=Trip;
            for(int i=0;i<3;i++) {
                float x=49+i*509;
                int stage=4*n.Zone+i,goal=(int)n.GoalAt(n.Leg,i);
                int win=RouteOutcome(4*n.Leg+i);
                bool current=n.Round==i;
                Paper(x,213,480,495,current?Sun:Milk,9);
                ui.Words((i+1)+"    "+C.StreetNames[goal],x+22,225,287,58,27,Ink,Left);
                ui.Badge(x+316,234,137,42,win==1?DeepSea:win==0?Berry:Indigo,8);
                ui.Words(n.SingleStreet && i<n.Round?"준비 완료":n.SingleStreet && i>n.Round?"연습 제외":win==1?"통과":win==0?"실패":current?"지금":game.Phase==Phase.Result?"미도전":"다음",x+318,232,133,45,21);
                RoadPreview(stage,x+16,294,448,189,(StreetGoal)goal);
                ui.Words(C.Orders[goal],x+21,488,438,66,23,Ink);
                Dashes(x+32,557,414,Indigo);
                ui.MoveStamp(stage,x+52,587,49);
                ui.Words(C.Stage[stage]+"   ·   "+C.StageMove[stage],x+83,566,373,42,21,Berry,Left);
                ui.Words(C.StageRule[stage],x+28,608,424,81,21,Indigo);
            }
            ui.Words(RoadNote+(n.Parade!=0?"     /     첫길 퍼레이드 한 경기만 연습해. 기록은 남지 않아.":n.Booth!=0?"     /     첫길을 통과한 상태로 부스 한 경기만 연습해. 기록은 남지 않아.":n.Detour!=0?"     /     첫 두 길을 통과한 상태로 시작해. 기록은 남지 않아.":"     /     팀 체력은 세 길에서 이어져. 연습 결과는 수첩에 남지 않아."),
                66,731,1467,81,25,Aqua);
        }

        void InspectRoute()
        {
            var n=Trip;
            if(n.IsStreetTrial) { InspectPracticeRoute(); return; }
            for(int i=0;i<6;i++) RouteCard(i);
            RouteFooter();
            if(HasStop(stopKey)) { StopPanel(stopHistory[stopKey]); return; }
            Paper(47,634,1504,201,Indigo);
            ui.Words((n.IsRehearsal?"앞의 다섯 구간은 자동 진행   /   자해 확률   ":"급출발   /   마지막 보스가 자신을 칠 확률   ")+(n.CrashChance-12*(n.Tickets-TicketDisplay))+"%",90,651,775,63,28,Sun,Left);
            ui.Words("보스전 시작 체력은 1인당 14. 일반전 승리당 2씩 더해.\n구역 보스 승리마다 승차권 한 장과 급출발 자해 확률 +12%p.",91,723,777,78,22,White,Left);
            ui.Words(C.Machine[n.Machine]+"   /   "+(n.Dispensed?"사용함":"첫 합동기 때 발동"),902,651,603,63,25,Aqua,Left);
            ui.Words(C.MachineRule[n.Machine],902,721,594,81,23,White,Left);
        }

        string ImpactInfo(Impact h)
        {
            string info=h.Original==h.To?"":NameOf(h.Original)+" 대신  ";
            if(h.Tape>0) info+=TapeNumbers(h)+"  ";
            if(NightScratch.Is(h.Source-1)) {
                var stub=Trip.Scratch;
                if(stub.Matches(h)) info+=ScratchRate(stub)+"  "+RepairPair(stub.Owner,stub.Mate)+"  ";
            }
            if(NightTune.Is(h.Source-1)) {
                var fix=OpenTune(Trip.Leg);
                if(fix.Matches(h)) info+=TuneRate(fix)+"  "+TuneNumbers(fix)+"  ";
            }
            if(NightKick.Is(h.Source-1)) {
                var boot=OpenKickNote(Trip.Leg);
                if(boot.Matches(h)) info+=NightKick.Title+" "+KickOdds(boot)+"  "+NightKick.Distance[boot.Result]+"  ";
            }
            if(NightDodge.Is(h.Source-1)) {
                var note=OpenDodgeNote(Trip.Leg);
                if(note.Matches(h)) info+=NightDodge.Title+" "+DodgeRate(note)+"  "+ThrowPair(note.Pitcher,note.Owner)+"  ";
            }
            if(NightCharm.Is(h.Source-1)) {
                var note=OpenCharmNote(Trip.Leg);
                if(note.Matches(h)) info+=NightCharm.Title+" "+CharmRate(note)+"  할증 −"+note.Fee+"  ";
            }
            if(NightFizz.Is(h.Source-1)) {
                var drink=Trip.DrinkAt(Trip.Leg);
                if(drink.Seen && Present>=drink.At+HitBeat.Flight)
                    info+=NightFizz.Title+" "+NightFizz.Rate(drink.Result)+MeterChange(drink.Gain)+"  ";
            }
            if(NightRescue.Is(h.Source-1)) info+=NightRescue.Title+" "+NightRescue.Rate(Trip.RescueAt(Trip.Leg).Result)+"  ";
            if(HasPair(h)) info+=ActRate(Trip.TandemAt(Trip.Leg))+"  ";
            if(HasTram(h)) info+="환승   "+NightTransfer.Names[Trip.Transfer(h.From).Result]+"  ";
            if(HasRibbon(h)) info+="리본 "+RibbonRoute(Trip.Tie(h.From),Trip.Kits[h.From])+"  ";
            if(h.Aid>0) info+="선회복 "+h.Aid+"  ";
            if(h.Blocked>0) info+="방어 "+h.Blocked+"  ";
            if(h.Overflow>0) info+="초과 "+h.Overflow;
            if(Street) {
                int extra=C.Bits(Trip.Pack.Trail[game.Hits.IndexOf(h)].Spill);
                if(extra>0) return (HasPair(h)?ActRate(Trip.TandemAt(Trip.Leg))+"  /  ":"")+"주 표적 "+Plus(h.Delta+extra)+"  ·  다른 "+extra+"마리 각 −1";
            }
            if(info=="") info=h.Raw==h.Delta?"":"기본값 "+Plus(h.Raw);
            return info;
        }
        void InspectStrikes()
        {
            var hits=game.Hits;
            int shown=hits.Count-(BeforeLanding?1:0);
            ui.Words("최근 12타   /   위가 최신",62,193,539,58,25,Sun,Left);
            ui.Words(BeforeLanding?"타격 중":(Street?"무리 공통     ":"상대 상태     ")+EmptyStatus(Trip.On(-1)),612,193,909,58,21,Aqua,Right);
            if(shown==0) {
                ui.Words("첫 타가 들어오면 여기에 표시돼.",180,329,1240,159,34,Milk);
                if(Street) for(int i=0;i<Trip.Front;i++)
                    ui.Rival(Trip.UnitArt(i),800+(i-(Trip.Front-1)*.5f)*238,683,211,173);
                else ui.Rival(Trip.Enemy,800,750,424,250);
                return;
            }
            for(int i=0;i<shown;i++) {
                var h=hits[shown-i-1];
                float y=257+i*49;
                ui.Box(48,y,1501,46,i%2==0?Milk:0xdde6fb,7);
                ui.Words(h.Root+"-"+(h.Order+1),72,y,113,45,19,Indigo,Left);
                ui.Words(h.Partner>=0?Pair(h.From,h.Partner):SideName(h,true),189,y,281,45,21,Ink,Left);
                int move=MoveArt(h);
                if(move>=0) ui.MoveStamp(move,509,y+22,43);
                else if(HasPair(h)) ui.Clapper(Trip.TandemAt(Trip.Leg).Roles,509,y+20,52);
                else if(IsMachineCode(h.Source-1)) ui.RepairUnit(Trip.Machine,509,y+21,48);
                else if(NightKick.Is(h.Source-1)) ui.KickBoot(h.Source-1-NightKick.Start,509,y+21,50);
                else if(NightDodge.Is(h.Source-1)) ui.CourtBall(h.Source-1-NightDodge.Start,509,y+21,50);
                else if(NightCharm.Is(h.Source-1)) CharmPin(h.Source-1-NightCharm.Start,509,y+21,50);
                else if(NightFizz.Is(h.Source-1)) ui.SodaCup(h.Source-1-NightFizz.Start,509,y+21,50);
                else if(NightRescue.Is(h.Source-1)) ui.RescueRing(h.Source-1-NightRescue.Start,509,y+21,50);
                else if(NightBonus.Is(h.Source-1)) ui.LuckyBag(h.Source-1-NightBonus.Start,509,y+21,50);
                else if(NightRecipe.Is(h.Source-1)) ui.Item(h.Source-1,509,y+22,39);
                else if(NightHabit.Is(h.Source-1)) ui.HabitPin(HabitArt(h.Source-1),509,y+22,39);
                else if(h.Source>0 && h.Source<=C.MachineBase) ItemIcon(h.Source-1,509,y+22,39);
                ui.Words(DamageLabel(h),551,y,231,45,21,Indigo,Left);
                ui.Words("›   "+SideName(h),793,y,214,45,21,Ink,Left);
                ui.Words(Plus(h.Delta),1015,y,83,45,24,h.Delta<0?Berry:DeepSea,Right);
                ui.Words(ImpactInfo(h),1118,y,405,45,19,Indigo,Right);
            }
        }
        static string EmptyStatus(NightStatus st)
        {
            string status=StatLine(st);
            return status.Length==0?"없음":status;
        }
    }
}
