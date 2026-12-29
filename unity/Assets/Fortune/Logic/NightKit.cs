using System;

namespace Sillyeok
{
    public static partial class NightCatalog
    {
        public const int Families=16, PerFamily=14, Slots=12, Legs=6, Choices=5;
        public const int FormBase=Families*PerFamily, SuitBase=FormBase+32, MachineBase=SuitBase+32;
        public const int Rival=MachineBase+5, Launch=Rival+1, Spark=Launch+1, Zap=Spark+1, Pop=Zap+1,
            Delay=Pop+1, Guard=Delay+1, Frost=Guard+1, Pull=Frost+1, Salt=Pull+1, Sweet=Salt+1, Fare=Sweet+1;
        public static readonly string[] SlotName={"기질","무기","스킬 1","스킬 2","특성 1","특성 2","특성 3",
            "머리","작업복","신발","궁극기","친구 유물"};
        public static readonly string[] Machine={"캔 자판기","영수증 복사기","반품함","고장 난 선풍기","전자레인지"};
        public static readonly string[] MachineRule={
            "아군과 상대 중 반반으로 한쪽을 2 회복한다.","같은 대상에게 피해나 회복을 2만큼 더 준다.",
            "맞은 대상은 2 회복하고, 회복한 대상은 피해 2를 받는다.","다른 한 명에게도 피해나 회복을 2만큼 준다.",
            "한쪽을 반반으로 뽑아 회복 4 또는 피해 4를 준다."};
        static readonly string[] Events={"고유기","급출발","폭발","방전","풍선 추락","예약 도착","대신 맞기",
            "서리 파괴","자석","소금","설탕","야간 할증"};
        static readonly int[] Kinds={0,1,3,3,6,6,6,9,10,11,12,13};
        static readonly int[] Steps={0,0,0,7,3,11,16,4,8,15,12,20};
        public static int RewardAt(int slot) => Steps[slot];
        public static int RewardCount(int step) {
            int count=0;
            for(int i=0;i<Slots;i++) if(Steps[i]<=step) count++;
            return count;
        }
        public static int Kind(int slot) => Kinds[slot];
        public static int Variants(int slot) => slot==1?2:slot>=2 && slot<=6?3:1;
        public static bool Fits(int slot,int item) => (uint)slot<Slots && (uint)item<FormBase &&
            item%PerFamily>=Kinds[slot] && item%PerFamily<Kinds[slot]+Variants(slot);
        public static string Label(int code)
        {
            if(code<0) return "첫 타";
            if(code<FormBase) return Part[code];
            if(code<SuitBase) return Form[code-FormBase];
            if(code<MachineBase) return Suit[(code-SuitBase)/2]+(code%2==0?" 2세트":" 3세트");
            if(code<Rival) return Machine[code-MachineBase];
            if(NightDodge.Is(code)) return NightDodge.Label(code-NightDodge.Start);
            if(NightScratch.Is(code)) return NightScratch.Label(code);
            if(NightTune.Is(code)) return NightTune.Label(code);
            if(NightKick.Is(code)) return NightKick.Label(code-NightKick.Start);
            if(NightCharm.Is(code)) return NightCharm.Names[code-NightCharm.Start];
            if(NightFizz.Is(code)) return NightFizz.Label(code-NightFizz.Start);
            if(NightRescue.Is(code)) return NightRescue.Label(code-NightRescue.Start);
            if(NightBonus.Is(code)) return NightBonus.Label(code-NightBonus.Start);
            if(NightTransfer.Is(code)) return NightTransfer.Label(code);
            if(NightRecipe.Is(code)) return NightRecipe.Label(code);
            if(NightHabit.Is(code)) return NightHabit.Label(code);
            if(NightCarry.Is(code)) return NightCarry.Names[code-NightCarry.Start];
            if(NightMix.Is(code)) return NightMix.Label(code);
            return code<=Fare?Events[code-Rival]:"";
        }
        public static string Info(int code)
        {
            if(NightDodge.Is(code)) return NightDodge.Detail(code-NightDodge.Start);
            if(NightScratch.Is(code)) return NightScratch.Detail(code);
            if(NightTune.Is(code)) return NightTune.Detail(code);
            if(NightKick.Is(code)) return NightKick.Detail(code-NightKick.Start);
            if(NightCharm.Is(code)) return NightCharm.Effects[code-NightCharm.Start];
            if(NightFizz.Is(code)) return NightFizz.Detail(code-NightFizz.Start);
            if(NightRescue.Is(code)) return NightRescue.Detail(code-NightRescue.Start);
            if(NightBonus.Is(code)) return NightBonus.Detail(code-NightBonus.Start);
            if(NightTransfer.Is(code)) return (code==NightTransfer.Start?"적":"나")+"에게 피해 "+NightTransfer.Force+".";
            if(NightRecipe.Is(code)) return NightRecipe.Detail(code);
            if(NightHabit.Is(code)) return NightHabit.Detail(code);
            if(NightCarry.Is(code)) return NightCarry.Bonus[(code-NightCarry.Start)/5];
            if(NightMix.Is(code)) return NightMix.Detail(code);
            if(code<0 || code>=Rival) return "";
            if(code<FormBase) return Effect[code];
            if(code<SuitBase) return FormEffect[code-FormBase];
            if(code<MachineBase) return (code%2==0?Two:Three)[(code-SuitBase)/2];
            return MachineRule[code-MachineBase];
        }
        public static int Bits(int mask) {
            int count=0;
            for(;mask!=0;mask&=mask-1) count++;
            return count;
        }
        internal static int PickBit(DrawBag draw,int mask)
        {
            int skip=draw.Pick(Bits(mask));
            for(int i=0;i<32;i++) if((mask&(1<<i))!=0 && skip--==0) return i;
            throw new ArgumentOutOfRangeException(nameof(mask));
        }
    }

    // The public bag is a set of remaining cards. There is no presampled next card
    // for a client to reveal. Adding a skill simply adds a new equally likely card.
    [Serializable]
    public sealed class NightKit
    {
        public int[] Items=new int[NightCatalog.Slots];
        public int[] Gifts=new int[3];
        public int Support, Giver=-1, Wish, Bag, Unwrapped=-1;
        public int TapeLog;
        public HabitNote Habit;
        public int Used, Fired, Last=-1, At=-1, Target=-2, Delta, BadgeAt=-1, BadgeStage=-1;
        public int GiftStage=-1, GiftTarget=-2, GiftDelta, GiftAt=-1;
        public int MixFace, MixAt, MixTarget, MixDelta, MixRaw, MixOriginal, MixCount, MixAnchor, MixChange, MixHP;
        public const int FormFlag=1<<12, PairFlag=1<<13, TripleFlag=1<<14;
        public int Main => Items[0]/14;
        public int Weapon => Items[1]/14;
        public int Size => Items[3]<0?2:3;
        public int Hand => Bag==0?(Size==2?6:14):Bag;
        public int FormSlot {
            get {
                for(int i=2;i<=3;i++) if(Items[i]>=0 && (Items[i]/14==Weapon ||
                    Items[i]/14==NightCatalog.Partners[Weapon])) return i;
                return -1;
            }
        }
        public int Form {
            get {
                int slot=FormSlot;
                return slot<0?-1:Weapon*2+(Items[slot]/14==Weapon?0:1);
            }
        }
        public int Suit {
            get {
                for(int i=7;i<=8;i++) if(Items[i]>=0)
                    for(int j=i+1;j<=9;j++) if(Items[j]>=0 && Items[i]/14==Items[j]/14) return Items[i]/14;
                return -1;
            }
        }
        public int Pieces {
            get {
                int family=Suit;
                return family<0?0:Items[7]>=0 && Items[8]>=0 && Items[9]>=0 &&
                    Items[7]/14==family && Items[8]/14==family && Items[9]/14==family?3:2;
            }
        }
        public int Slot(int code) => Array.IndexOf(Items,code);
        public bool Has(int code) => code>=0 && Slot(code)>=0;
        public bool Ready(int code) {
            int slot=Slot(code);
            return slot>=0 && (Used&(1<<slot))==0;
        }
        public bool FiredSlot(int slot) => (Fired&(1<<slot))!=0;
        public int Weight(int family) => family==Main?35:family==Support?21:1;
        public bool CanPlay(int slot) => slot>=1 && slot<=3 && (Hand&(1<<slot))!=0;

        // Public options, never the next random draw. A double attack bypasses
        // the boss opener, and the opener itself leaves the ordinary bag intact.
        public int Cards(bool boss,bool doubled=false) => !doubled && Ultimate(boss)?1<<10:Hand;
        public int CardCode(int slot,bool recipes)
        {
            if(slot==3 && recipes && (Used&NightRecipe.Flag)==0) {
                int recipe=NightRecipe.Id(this);
                if(recipe>=0) return NightRecipe.Start+recipe;
            }
            return slot>=2 && slot<=3 && slot==FormSlot && (Used&FormFlag)==0?
                NightCatalog.FormBase+Form:Items[slot];
        }

        internal bool HasPlayed(int code,bool boss,bool doubled)
        {
            if(NightRecipe.Is(code))
                return NightRecipe.Id(this)==code-NightRecipe.Start && (Used&NightRecipe.Flag)!=0;
            if(code>=NightCatalog.FormBase)
                return Form>=0 && code==NightCatalog.FormBase+Form && (Used&FormFlag)!=0;
            int slot=Slot(code);
            return (slot>=1 && slot<=3 || slot==10 && boss && !doubled) && (Used&(1<<slot))!=0;
        }
        public bool Ultimate(bool boss) => boss && Items[10]>=0 && (Used&(1<<10))==0;
        internal static int Other(DrawBag rng,int a,int b=-1)
        {
            int mask=(1<<NightCatalog.Families)-1;
            mask&=~(1<<a);
            if(b>=0) mask&=~(1<<b);
            return NightCatalog.PickBit(rng,mask);
        }
        internal void Deal(DrawBag draw)
        {
            for(int i=0;i<Items.Length;i++) Items[i]=-1;
            Items[0]=draw.Pick(NightCatalog.Families)*14;
            Items[1]=draw.Pick(NightCatalog.Families)*14+1+draw.Pick(2);
            StartSkill(draw);
        }
        void StartSkill(DrawBag draw)
        {
            Support=Weapon==Main?Other(draw,Main):Weapon;
            Bag=2;
            Items[2]=-1;
            Add(2,draw);
        }
        // A shared opening is still legal. Reroll each repeated family once,
        // in random seat order. The variant stays on the weapon. Only the
        // opening bag is consumed, never a combat or later reward draw.
        internal static void Spread(NightKit[] crew,DrawBag draw)
        {
            var order=draw.SeatOrder(crew.Length);
            SpreadRoles(crew,draw,order);
            SpreadVariants(crew,draw,order,2);
        }

        internal static void SpreadRoles(NightKit[] crew,DrawBag draw,int[] order)
        {
            int mains=0,weapons=0;
            foreach(int seat in order) {
                var kit=crew[seat];
                bool main=(mains&(1<<kit.Main))!=0,weapon=(weapons&(1<<kit.Weapon))!=0;
                if(main || weapon) {
                    if(main) kit.Items[0]=draw.Pick(NightCatalog.Families)*14;
                    if(weapon) kit.Items[1]=draw.Pick(NightCatalog.Families)*14+kit.Items[1]%14;
                    kit.StartSkill(draw);
                }
                mains|=1<<kit.Main;
                weapons|=1<<kit.Weapon;
            }
        }
        // Compare only simultaneous draws from identical pools. If someone
        // already owns a different variant, even a matching roll must stand:
        // rerolling it would bias that seat's remaining choices.
        internal static void SpreadVariants(NightKit[] crew,DrawBag draw,int[] order,int slot)
        {
            for(int i=1;i<order.Length;i++) {
                var kit=crew[order[i]];
                int item=kit.Items[slot];
                for(int j=0;j<i;j++) {
                    var earlier=crew[order[j]];
                    if(earlier.Items[slot]!=item) continue;
                    int first=item-item%NightCatalog.PerFamily+NightCatalog.Kind(slot);
                    int pool=kit.Candidates(slot,first);
                    if(NightCatalog.Bits(pool)<2) break;
                    if(earlier.Candidates(slot,first)!=pool) continue;
                    kit.Items[slot]=first+NightCatalog.PickBit(draw,pool);
                    break;
                }
            }
        }

        // Ignore this slot so the same calculation also works after dealing.
        int Candidates(int slot,int first)
        {
            int mask=0;
            for(int k=0;k<NightCatalog.Variants(slot);k++)
                if(Items[slot]==first+k || !Has(first+k)) mask|=1<<k;
            return mask;
        }

        internal void Add(int slot,DrawBag draw)
        {
            if(Items[slot]>=0) throw new InvalidOperationException("duplicate reward");
            if(slot==11) {
                Items[slot]=Unwrapped>=0?Unwrapped:Gifts[draw.Pick(3)];
                return;
            }
            int roll=draw.Pick(70);
            int family=roll<35?Main:roll<56?Support:Other(draw,Main,Support);
            int first=14*family+NightCatalog.Kind(slot);
            Items[slot]=first+NightCatalog.PickBit(draw,Candidates(slot,first));
            if((slot==2 || slot==3) && Bag!=0) Bag|=1<<slot;
        }
        internal void Invite(DrawBag draw,int friend,int family)
        {
            Giver=friend;
            int second=family==Main?Support:family;
            Gifts[0]=Main*14+13;
            Gifts[1]=second*14+13;
            Gifts[2]=Other(draw,Main,second)*14+13;
            for(int i=2;i>0;i--) {
                int j=draw.Pick(i+1),temp=Gifts[i];
                Gifts[i]=Gifts[j];
                Gifts[j]=temp;
            }
        }
        internal int Play(DrawBag draw,bool boss,bool doubled)
        {
            int mask=Cards(boss,doubled);
            if(mask==(1<<10)) return 10;
            int slot=NightCatalog.PickBit(draw,mask);
            Bag=mask&~(1<<slot);
            return slot;
        }
        internal NightKit Copy()
        {
            var copy=(NightKit)MemberwiseClone();
            copy.Items=(int[])Items.Clone();
            copy.Gifts=(int[])Gifts.Clone();
            return copy;
        }
    }

    public sealed class NightRoutes
    {
        readonly DrawBag draw;
        readonly int[] remaining=new int[6], last=new int[6];
        public NightRoutes(uint seed)
        {
            draw=new DrawBag(seed);
            for(int i=0;i<6;i++) last[i]=-1;
        }
        public int[] Next()
        {
            var route=new int[6];
            for(int leg=0;leg<6;leg++) {
                bool refill=remaining[leg]==0;
                if(refill) remaining[leg]=31;
                int pool=remaining[leg];
                if(refill && last[leg]>=0) pool&=~(1<<last[leg]);
                int pick=NightCatalog.PickBit(draw,pool);
                last[leg]=pick;
                remaining[leg]&=~(1<<pick);
                route[leg]=5*leg+pick;
            }
            return route;
        }
        public static bool Valid(int[] route)
        {
            if(route==null || route.Length!=6) return false;
            for(int i=0;i<6;i++) if(route[i]<5*i || route[i]>=5*i+5) return false;
            return true;
        }
    }
}
