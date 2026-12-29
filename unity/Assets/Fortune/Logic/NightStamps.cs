using System;

namespace Sillyeok
{
    // Local, cosmetic records. A hero's kit has one main/support pair
    // throughout the trip. No title, discovery or old save is sent to a room.
    [Serializable]
    public sealed class NightStamps
    {
        public NightFindings Discoveries;
        public int Black, Gold, Broadcasts, Clauses, Title;
        public int[] Jobs, Contracts, Trips, Exits, Bosses, SelfGear, PeerGear;

        public static NightStamps Blank() => new NightStamps {
            Discoveries=NightFindings.Blank(),
            Jobs=new int[30],Contracts=new int[16],Trips=new int[Shift.Count],
            Exits=new int[Shift.Count],Bosses=new int[Shift.Count],SelfGear=new int[4],PeerGear=new int[4]
        };

        internal NightStamps StorageCopy()
        {
            var copy=(NightStamps)MemberwiseClone();
            copy.Discoveries=Discoveries.StorageCopy();
            return copy;
        }

        public const int Titles=84;
        public static readonly string[] Names={
            "고양이 손","도시락 원정대","칼퇴의 정석","시계 도둑","내일의 나","염라의 단골",
            "일당백","파도랜드 지박령","합작의 달인","과잉 전력","문어발 경영","전 구역 순경",
            "짝짝이 신입","신발 수거반","사고 목격자","분실물 센터장",
            "붙이면 장땡","한 롤 순삭","단골 얼굴 도장","마지막 손님",
            "버릇 나왔다","일인삼역","폐장조 관찰자","사고 백과사전",
            "첫 주문","한 입만","저도 같은 걸로","비밀 단골",
            "오리 불꽃단","약국 문지기","복수 대행","벼락 예약",
            "공짜 앵콜","행운 나눔회","냉장고 자석","하늘 매점",
            "오늘의 대타","뒤통수도 얼굴","공기 반 사람 반","일인 삼탈","순회 공연","탈의실 열쇠",
            "풀면 내 거","택배 구경꾼","우리 커플이야?","네 가지 포장","단골 수취인","분실물 없는 날",
            "얼떨결에 데뷔","대본 분실","순회 듀엣","배역 다 해봄",
            "덤이 본품","교환은 셀프","머리부터 발끝","사은품 담당",
            "제가 갈게요","사고 한 번 더","전 부서 출동","뒷수습 반장",
            "얼음 빼고요","뚜껑 어디 갔어","단골 손님","한 상자 포장",
            "가방이 무거워","뒤집어 달아","고리 수집가","매점 옆 기념품점",
            "공 받아!","벽도 우리 편","단체 체육복","체육관 열쇠",
            "짝짝이로 퇴근","내 발등","사방팔방","신발 한 줄","신발장 만석","막차 스트라이커",
            "뚜껑은 열었어","전선 반대로","출장비 별도","다 같이 고장","수리 접수처","백 가지 고장"
        };
        public static readonly string[] Quips={
            "오늘 처음 나왔는데요?", "일단 먹고 놀자.", "정시 퇴근도 실력입니다.",
            "저 시계는 고장 났어요.", "다음 근무자가 저예요.", "거기서도 출근 찍었어요.",
            "다른 부서 일도 제 거예요?", "여기서 산다고요? 어떻게 아셨어요?",
            "저쪽이 먼저 하자고 했어요.", "전원은 누가 뽑죠?", "팔은 두 갠데 일은 왜 열여섯 개죠?",
            "쟤랑도 아는 사이예요.",
            "세트로 입으라곤 안 했잖아요.", "신발이 또 왜 저기 있지?",
            "손님, 제가 다 봤습니다.", "두 짝 다 있는 신발은 처음 봐요.",
            "테이프로 붙이면 되죠?","이거 원래 일회용이에요?","손님, 또 오셨네요.","저희 문 닫았는데요!",
            "저도 모르게 손이 그만.","저 셋 다 출근 찍어 줘요.","쟤 저럴 줄 알았어.","사고요? 몇 쪽인데요?",
            "저기요, 메뉴판엔 없던데요.","한 입씩만 먹어도 배불러요.","쟤 시키는 거 보고 골랐어요.",
            "네, 안 적힌 것도 다 먹어 봤어요.","깃털에 불붙었어! 물!","처방전 없으면 돌아가세요.",
            "저 대신 한 대만 쳐 줄래요?","내일 맞을 거 미리 맞았어요.","환불은 받았고 한 곡 더요!",
            "당첨금은 반씩, 벌금은 네가.","붙여 둔 쿠폰 어디 갔지?","다 먹으면 접시 좀 잡아 줘요.",
            "오늘은 웃기만 하면 된댔는데.","눈구멍이 왜 뒤에 있죠?","나 좀 빼 줘. 문에 걸렸어.",
            "분명 같은 탈인데요.","다음 공연은 어디예요?","사장님 빼고 다 해 봤어요.",
            "풀기도 전에 터졌어.","나도 뜯는 소리만 들을게.","같은 거 받았다고 소문내지 마.",
            "색깔마다 사고가 달라요.","이름 안 써도 제 거예요.","빠진 건 제 주말뿐입니다.",
            "쟤 손 잡고 어디로 가요?","난 반대로 들었는데?","우리 또 같이 일하네.","오늘은 제가 대포예요?",
            "제가 산 건 어디 갔죠?","뜯고 나니 다른 건데요.","이 중에 제 건 없나요?","제 사물함 좀 비워 주세요.",
            "다들 비켜 봐요. 어, 거긴 말고.","이게 왜 한 번 더 돼?","이제 전화 그만 받아도 돼요?","제 사고는 누가 수습하죠?",
            "저기요, 이거 제 피인데요.","천장에 붙은 게 네 거야?","말 안 해도 큰 걸로 줘요.","마실 사람은 따로 있어요.",
            "분명 작은 걸로 골랐는데.","아, 이쪽이 앞이네.","가방보다 고리가 비싸.","지난번에 잡은 애들 다 왔네.",
            "치료해 줬더니 던지냐?","벽 맞고 온 건 반칙이지!","등번호는 누가 골랐어?","공 좀 빼고 잠가 줘요.",
            "한 짝은 먼저 보냈어.","어디로 찼냐고? 여기.","사방을 다 막으면 난 어디 가?",
            "신발만 줄을 잘 서네.","제 발은 두 갠데요.","골대도 좀 갖다 놔.",
            "나머진 네가 해.","어쩐지 불이 거꾸로 켜지더라.","여기까지 오라고요?",
            "네 부서가 왔다 갔는데 왜 이래?","신발은 옆 창구예요.","같은 데가 또 고장 났네."
        };
        // Each page has one head, four coats and four shoes. The two
        // disjoint roles may both have worn the same recipe in one trip.
        public int MyGear => Total(SelfGear);
        public int FriendsGear => Total(PeerGear);
        public int Combined(int head) => SelfGear[head]|PeerGear[head];
        public int GearCount {
            get { int n=0; for(int i=0;i<4;i++) n+=NightCatalog.Bits(Combined(i)); return n; }
        }
        public int ShoeTypes {
            get {
                int bits=0;
                for(int i=0;i<4;i++) bits|=Combined(i);
                bits|=bits>>8; bits|=bits>>4;
                return NightCatalog.Bits(bits&15);
            }
        }
        public bool SeenGear(int id,bool self) => ((self?SelfGear:PeerGear)[id/16]&(1<<(id%16)))!=0;
        public int JobsDone => Total(Jobs);
        public int Types => Filled(Contracts);
        public int Levels => Total(Contracts);
        public int FullPower {
            get { int count=0; foreach(int bits in Contracts) if((bits&8)!=0) count++; return count; }
        }
        public int Stages {
            get { int bits=0; foreach(int map in Bosses) bits|=map; return NightCatalog.Bits(bits); }
        }
        public int ClearedShifts => Filled(Exits);
        public int AllTrips { get { int sum=0; foreach(int n in Trips) sum+=n; return sum; } }
        static int Total(int[] masks)
        {
            int count=0;
            foreach(int n in masks) count+=NightCatalog.Bits(n);
            return count;
        }
        static int Filled(int[] pages)
        {
            int count=0;
            foreach(int n in pages) if(n!=0) count++;
            return count;
        }
        public static string Goal(int i)
        {
            if(i<Shift.Count) return Shift.Names[Shift.Order[i]]+" 난이도에서 최종 승리";
            switch(i) {
                case 6: return "부업 12칸 달성";
                case 7: return "부업 90칸 달성";
                case 8: return "합작기 4종 발동";
                case 9: return "합작기 4단계 발동";
                case 10: return "합작기 16종 발동";
                case 12: return "직접 짝짝이 발동";
                case 13: return "신발 4종 목격";
                case 14: return "짝짝이 16종 목격";
                case 15: return "짝짝이 64종 목격";
                case 16: return "내 개조 첫 발동";
                case 17: return "한 롤 다! 3종";
                case 18: return "손님 6명 만나기";
                case 19: return "손님 D 결말 목격";
                case 20: return "내 직업병 첫 발동";
                case 21: return "직업병 세 결말 목격";
                case 22: return "직업병 24종 목격";
                case 23: return "개조·손님·직업병 88칸";
                case 24: return "내 비밀 메뉴 첫 발동";
                case 25: return "동료 메뉴 4종 목격";
                case 26: return "나와 동료 같은 메뉴";
                case 27: return "비밀 메뉴 48종 목격";
                case 28: case 29: case 30: case 31:
                case 32: case 33: case 34: case 35:
                    int first=2*(i-28);
                    return NightCatalog.Family[first]+"·"+NightCatalog.Family[first+1]+" 메뉴 6종";
                case 36: return "탈 대타 첫 목격";
                case 37: return "앞뒤 반대 탈 3종";
                case 38: return "공기 과다 첫 목격";
                case 39: return "같은 탈 기본 결말 3개";
                case 40: return "탈 6묶음에서 한 종씩";
                case 41: return "탈 30종 목격";
                case 42: return "내 리본 첫 발동";
                case 43: return "동료 리본 4종 목격";
                case 44: return "나와 동료 같은 리본";
                case 45: return "리본 네 색 목격";
                case 46: return "궁극기별 리본 한 종씩";
                case 47: return "리본 64종 목격";
                case 48: return "직접 콤비 첫 출연";
                case 49: return "콤비 반대로 첫 목격";
                case 50: return "콤비 8종 목격";
                case 51: return "콤비 16종 목격";
                case 52: return "내 사은품 첫 개봉";
                case 53: return "사은품 교환 3종 목격";
                case 54: return "사은품 세 부위 목격";
                case 55: return "사은품 32종 목격";
                case 56: return "직접 수습반 첫 출동";
                case 57: return "사고 재방송 첫 목격";
                case 58: return "수습반 네 부서 목격";
                case 59: return "수습반 8종 목격";
                case 60: return "내 리필 첫 주문";
                case 61: return "컵 발동 4종 목격";
                case 62: return "리필 16조합 목격";
                case 63: return "리필 24조합 목격";
                case 64: return "내 키링 첫 출동";
                case 65: return "뒤집힌 키링 3종";
                case 66: return "키링 고리 32조합";
                case 67: return "키링 25종 목격";
                case 68: return "직접 피구 첫 참가";
                case 69: return "벽 맞고 4종 목격";
                case 70: return "피구 16조합 목격";
                case 71: return "피구 32조합 목격";
                case 72: return "직접 퇴근 슛 발동";
                case 73: return "내 발등 결말 첫 목격";
                case 74: return "네 부서의 슛 모두 목격";
                case 75: return "퇴근 슛 8조합 목격";
                case 76: return "신발 16종의 슛 목격";
                case 77: return "퇴근 슛 24조합 목격";
                case 78: return "직접 야매 수리에 참여";
                case 79: return "역접속 첫 목격";
                case 80: return "기계 5종의 수리 목격";
                case 81: return "한 기계·모자에 네 부서";
                case 82: return "수리 40조합 목격";
                case 83: return "수리 100조합 목격";
                default: return "보스 30종 격파";
            }
        }
        public int Current(int i)
        {
            if(i<Shift.Count) return Exits[Shift.Order[i]];
            switch(i) {
                case 6: case 7: return JobsDone;
                case 8: case 10: return Types;
                case 9: return FullPower;
                case 12: return MyGear;
                case 13: return ShoeTypes;
                case 14: case 15: return GearCount;
                case 16: return Discoveries.MineCount;
                case 17: return Discoveries.JackpotCount;
                case 18: return Discoveries.People;
                case 19: return Discoveries.LastCases;
                case 20: return NightCatalog.Bits(Discoveries.Self);
                case 21: return Discoveries.Endings;
                case 22: return Discoveries.HabitCount;
                case 23: return Discoveries.OriginalCount;
                case 24: return NightFindings.Sum(Discoveries.SelfMenus);
                case 25: return NightFindings.Sum(Discoveries.PeerMenus);
                case 26: return Discoveries.Matched;
                case 27: return Discoveries.MenuCount;
                case 36: case 41: return Discoveries.CostumeCount;
                case 37: return NightCatalog.Bits(Discoveries.Costumes[MaskTicket.Backwards]);
                case 38: return NightCatalog.Bits(Discoveries.Costumes[MaskTicket.Giant]);
                case 39: return Discoveries.TripleCount;
                case 40: return Discoveries.VisitedGroups;
                case 42: return Discoveries.RibbonTypes(RibbonMemory.Mine);
                case 43: return Discoveries.RibbonTypes(RibbonMemory.Others);
                case 44: return Discoveries.RibbonTypes(RibbonMemory.Mine|RibbonMemory.Others);
                case 45: return Discoveries.RibbonGroups(true);
                case 46: return Discoveries.RibbonGroups(false);
                case 47: return Discoveries.RibbonCount;
                case 48: return Discoveries.CrewCount(CrewMemory.Pair,CrewMemory.Mine);
                case 49: return Discoveries.CrewEndings(CrewMemory.Pair,NightTandem.Reverse);
                case 50: case 51: return Discoveries.CrewCount(CrewMemory.Pair);
                case 52: return Discoveries.CrewCount(CrewMemory.Parcel,CrewMemory.Mine);
                case 53: return Discoveries.CrewEndings(CrewMemory.Parcel,NightBonus.Exchange);
                case 54: return Discoveries.ParcelPlaces;
                case 55: return Discoveries.CrewCount(CrewMemory.Parcel);
                case 56: return Discoveries.CrewCount(CrewMemory.Rescue,CrewMemory.Mine);
                case 57: return Discoveries.CrewEndings(CrewMemory.Rescue,NightRescue.Again);
                case 58: return Discoveries.Departments;
                case 59: return Discoveries.CrewCount(CrewMemory.Rescue);
                case 60: case 64: case 68: return Discoveries.CrewCount(CrewMemory.Refill+(i-60)/4,CrewMemory.Mine);
                case 61: return Discoveries.CrewEndings(CrewMemory.Refill,NightFizz.Lid);
                case 62: case 63: return Discoveries.CrewCount(CrewMemory.Refill);
                case 65: return Discoveries.CrewEndings(CrewMemory.Charm,NightCharm.Reverse);
                case 66: return Discoveries.Clasps;
                case 67: return Discoveries.CrewCount(CrewMemory.Charm);
                case 69: return Discoveries.CrewEndings(CrewMemory.Dodge,NightDodge.Bank);
                case 70: case 71: return Discoveries.CrewCount(CrewMemory.Dodge);
                case 72: return Discoveries.CrewCount(CrewMemory.Kick,CrewMemory.Mine);
                case 73: return Discoveries.CrewEndings(CrewMemory.Kick,NightKick.Toe);
                case 74: case 76: return Discoveries.KickKinds(i==76);
                case 75: case 77: return Discoveries.CrewCount(CrewMemory.Kick);
                case 78: return Discoveries.CrewCount(CrewMemory.Tune,CrewMemory.Mine);
                case 79: return Discoveries.CrewEndings(CrewMemory.Tune,NightTune.Cross);
                case 80: return Discoveries.Machines;
                case 81: return Discoveries.AllDepartments;
                case 82: case 83: return Discoveries.RepairTeams;
                default: return i>=28 && i<36?Discoveries.Orders(i-28):Stages;
            }
        }
        public static int Need(int i) => i==6?12:i==7?90:i==8 || i==13?4:i==10 || i==14?16:i==11?30:i==15?64:
            i==17 || i==21?3:i==18?VisitorTicket.Guests:i==22?NightHabit.Count:i==23?NightFindings.Original:
            i==25?4:i==27?NightRecipe.Count:i>=28 && i<36?NightFindings.MenuPageSize:
            i==37?3:i==40?MaskTicket.Groups:i==41?MaskTicket.Suits:i==43 || i==45?4:
            i==46?NightCatalog.Families:i==47?NightRibbon.Count:i==50?8:i==51?NightTandem.Count:
            i==53 || i==54?3:i==55?32:i==58?4:i==59?8:
            i==61 || i==69?4:i==62 || i==70?16:i==63?24:i==66 || i==71?32:i==65?3:i==67?NightCharm.Count:
            i==74?4:i==75?8:i==76?16:i==77?24:i==80?5:i==82?40:i==83?100:1;
        public bool Unlocked(int i) => (uint)i<Titles && Current(i)>=Need(i);
        public bool MayWear(int title) => title==0 || Unlocked(title-1);
        public int UnlockedCount {
            get { int n=0; for(int i=0;i<Titles;i++) if(Unlocked(i)) n++; return n; }
        }

        internal bool Valid(NightBook b)
        {
            if(Jobs?.Length!=30 || Contracts?.Length!=16 || Trips?.Length!=Shift.Count ||
                Exits?.Length!=Shift.Count || Bosses?.Length!=Shift.Count ||
                (uint)Clauses>ClauseTicket.All || (uint)Broadcasts>SignalTicket.All || (uint)Gold>=(1<<GoldTicket.Count) || (uint)Black>=(1<<BlackTicket.Count)) return false;
            if(Discoveries==null || !Discoveries.Valid(b.Shifts,b.Completed)) return false;
            if(SelfGear?.Length!=4 || PeerGear?.Length!=4) return false;
            for(int head=0;head<4;head++) if((uint)Combined(head)>65535) return false;
            // One loadout per seat and run. No one has shoes before boss four.
            if(MyGear>b.Shifts/4 || FriendsGear>(b.Shifts/4)*3) return false;
            int known=0;
            for(int i=0;i<30;i++) {
                if((uint)Jobs[i]>=8 || (Jobs[i]&~b.Visits[i])!=0) return false;
                if((b.Wins[i]&8)!=0) known|=1<<i;
            }
            foreach(int ranks in Contracts) if((uint)ranks>=16) return false;
            int complete=0,escaped=0,missed=0;
            for(int i=0;i<Shift.Count;i++) {
                if((uint)Trips[i]>b.Completed || (uint)Exits[i]>Trips[i] || (Bosses[i]&~known)!=0 ||
                    (Exits[i]>0)!=((Bosses[i]>>25)!=0)) return false;
                complete+=Trips[i]; escaped+=Exits[i]; missed+=Trips[i]-Exits[i];
            }
            return complete<=b.Completed && escaped<=b.Escaped && missed<=b.Completed-b.Escaped &&
                (b.Shifts>0 || (Black==0 && Broadcasts==0 && Gold==0 && Levels==0)) && Levels<=b.Shifts*3 && MayWear(Title);
        }

        internal void Record(Frame s,int seat,int paid)
        {
            Discoveries.Record(s,seat,paid);
            var n=s.Night;
            int level=s.Turn.Level;
            for(int leg=paid;leg<n.Settled;leg++) {
                int zone=n.Zones[leg];
                Jobs[zone]|=(n.WorkDone>>(leg*4))&7;
                if((n.Victories&(8<<(leg*4)))!=0) Bosses[level]|=1<<zone;
            }
            Contracts[NightWork.Combo(n.Kits[seat])]|=n.SignedRanks(seat);
            for(int i=0;i<n.Kits.Length;i++) if((n.PaidMix&(1<<i))!=0) {
                int id=NightMix.Code(n.Kits[i])-NightMix.Start;
                var page=i==seat?SelfGear:PeerGear;
                page[id/16]|=1<<(id%16);
            }
            // A 0.19 host can only show us the exact black mask at settlement.
            Black|=n.Settled>n.Leg?s.Turn.BlackMask:n.PaidBlack;
            Gold|=n.PaidGold;
            Broadcasts|=n.PaidSignals;
            Clauses|=n.PaidClauses;
            if(n.Settled==6) {
                Trips[level]++;
                if((n.Victories&(1<<23))!=0) Exits[level]++;
            }
        }
    }
}
