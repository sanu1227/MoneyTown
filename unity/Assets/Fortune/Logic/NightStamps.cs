using System;

namespace Sillyeok
{
    // Local, cosmetic records. A hero's kit has one main/support pair
    // throughout the trip. No title, discovery or old save is sent to a room.
    [Serializable]
    public sealed class NightStamps
    {
        public int Black, Gold, Title;
        public int[] Jobs, Contracts, Trips, Exits, Bosses;

        public static NightStamps Blank() => new NightStamps {
            Jobs=new int[30],Contracts=new int[16],Trips=new int[Shift.Count],
            Exits=new int[Shift.Count],Bosses=new int[Shift.Count]
        };

        public const int Titles=12;
        public static readonly string[] Names={
            "고양이 손","도시락 원정대","칼퇴의 정석","시계 도둑","내일의 나","염라의 단골",
            "일당백","파도랜드 지박령","합작의 달인","과잉 전력","문어발 경영","전 구역 순경"
        };
        public static readonly string[] Quips={
            "오늘 처음 나왔는데요?", "일단 먹고 놀자.", "정시 퇴근도 실력입니다.",
            "저 시계는 고장 났어요.", "다음 근무자가 저예요.", "거기서도 출근 찍었어요.",
            "다른 부서 일도 제 거예요?", "여기서 산다고요? 어떻게 아셨어요?",
            "저쪽이 먼저 하자고 했어요.", "전원은 누가 뽑죠?", "팔은 두 갠데 일은 왜 열여섯 개죠?",
            "쟤랑도 아는 사이예요."
        };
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
            if(i<Shift.Count) return Shift.Names[Shift.Order[i]]+"에서 퇴근";
            switch(i) {
                case 6: return "부업 12칸 달성";
                case 7: return "부업 90칸 달성";
                case 8: return "합작기 4종 발동";
                case 9: return "합작기 4단계 발동";
                case 10: return "합작기 16종 발동";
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
                default: return Stages;
            }
        }
        public static int Need(int i) => i==6?12:i==7?90:i==8?4:i==10?16:i==11?30:1;
        public bool Unlocked(int i) => (uint)i<Titles && Current(i)>=Need(i);
        public bool MayWear(int title) => title==0 || Unlocked(title-1);
        public int UnlockedCount {
            get { int n=0; for(int i=0;i<Titles;i++) if(Unlocked(i)) n++; return n; }
        }

        internal bool Valid(NightBook b)
        {
            if(Jobs?.Length!=30 || Contracts?.Length!=16 || Trips?.Length!=Shift.Count ||
                Exits?.Length!=Shift.Count || Bosses?.Length!=Shift.Count ||
                (uint)Gold>=(1<<GoldTicket.Count) || (uint)Black>=(1<<BlackTicket.Count)) return false;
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
                (b.Shifts>0 || (Black==0 && Gold==0 && Levels==0)) && Levels<=b.Shifts*3 && MayWear(Title);
        }

        internal void Record(Frame s,int seat,int paid)
        {
            var n=s.Night;
            int level=s.Turn.Level;
            for(int leg=paid;leg<n.Settled;leg++) {
                int zone=n.Zones[leg];
                Jobs[zone]|=(n.WorkDone>>(leg*4))&7;
                if((n.Victories&(8<<(leg*4)))!=0) Bosses[level]|=1<<zone;
            }
            Contracts[NightWork.Combo(n.Kits[seat])]|=n.SignedRanks(seat);
            // A 0.19 host can only show us the exact black mask at settlement.
            Black|=n.Settled>n.Leg?s.Turn.BlackMask:n.PaidBlack;
            Gold|=n.PaidGold;
            if(n.Settled==6) {
                Trips[level]++;
                if((n.Victories&(1<<23))!=0) Exits[level]++;
            }
        }
    }
}
