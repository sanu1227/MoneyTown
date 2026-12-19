using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A package goes to the next district, never the next turn. The sender
    // picks the address, the other worker's support family picks the contents.
    public static class NightCarry
    {
        public const int Start=NightMix.End+1, Count=25, End=Start+Count-1, Faces=8, Windup=25;
        public static readonly string[] Names={
            "왕곰 인형","잭팟 동전","용수철 토끼","회전 목마","강철 핀볼",
            "오리 튜브","잠수 헬멧","해적 구명환","물개 얼음","오리발 한 짝",
            "야식 봉지","주인 없는 빵","반품 케이크","착불 도시락","어제의 스프",
            "거꾸로 거울","졸린 유령","저주받은 필름","멈춘 알람","복제 약병",
            "행진 나팔","축포 뭉치","속보 마이크","앵콜 스피커","터질 풍선"
        };
        public static readonly string[] Address={"적","받는 직원","첫 타 표적","보낸 직원"};
        public static readonly string[] Filling={"피해","회복","첫 타와 같은 효과","첫 타와 반대 효과"};
        public static readonly string[] Type={"정상 배송","주소 뒤바뀜","내용물 반대","특급 개봉"};
        public static readonly string[] Rates={"50%","25%","12.5%","12.5%"};
        public static readonly string[] Rule={"주소와 내용 그대로","적이면 받는 직원, 우리 편이면 적","피해와 회복이 뒤바뀜","출발지의 특급 효과"};
        public static readonly string[] Burst={"경품 세 배","구조 성공","적 야식","귀신 반송","폭죽 직격"};
        public static readonly string[] Bonus={"원래 효과 ×3","보낸 직원 회복 ×2","적 회복 ×2","보낸 직원 피해 ×2","적 피해 ×3"};
        public static bool Is(int code) => (uint)(code-Start)<Count;
        public static int Kind(int face) => (uint)face>=Faces?throw new ArgumentOutOfRangeException(nameof(face)):
            face<4?0:face<6?1:face-4;
        public static string Stamp(int zone,int face) => Kind(face)==3?Burst[zone/5]:Type[Kind(face)];
        public static string RuleAt(int zone,int kind) => kind==3?Bonus[zone/5]:Rule[kind];
        public static int Aim(NightKit k) => NightWork.Department(k.Main);
        public static int Effect(NightKit k) => NightWork.Department(k.Support);
        public static int Base(NightState n,int from) => 1+n.Earned(from)+n.WinnerAt(4*from+3);
        public static int Power(NightState n,int from,int seat,int key) =>
            Base(n,from)+RankAt(n.Kits[seat],key)+NightStunt.Bonus(n.Zones[from],n.Kits[seat]);

        // An earlier receipt cannot profit from a skill or coat drawn later.
        public static int RankAt(NightKit k,int key)
        {
            int slot=k.FormSlot;
            int rank=slot>=0 && C.RewardAt(slot)<=key?2:1;
            int family=k.Suit;
            if(family>=0) {
                int pieces=0;
                for(int i=7;i<=9;i++) if(k.Items[i]>=0 && C.RewardAt(i)<=key && k.Items[i]/14==family) pieces++;
                rank+=Math.Max(0,pieces-1);
            }
            return rank;
        }

        public static void Roll(int zone,int sender,int opener,int aim,int effect,int power,int face,
            int anchor,bool heal,out int target,out int value)
        {
            target=aim==0?-1:aim==1?opener:aim==2?anchor:sender;
            bool good=effect==0?false:effect==1?true:effect==2?heal:!heal;
            value=good?power:-power;
            switch(Kind(face)) {
                case 1: target=target<0?opener:-1; break;
                case 2: value=-value; break;
                case 3:
                    switch(zone/5) {
                        case 0: value*=3; break;
                        case 1: target=sender; value=2*power; break;
                        case 2: target=-1; value=2*power; break;
                        case 3: target=sender; value=-2*power; break;
                        case 4: target=-1; value=-3*power; break;
                    }
                    break;
            }
        }

        internal static int LastWorker(Frame s)
        {
            for(int i=s.Hits.Count-1;i>=0;i--) if(s.Hits[i].From>=0) return s.Hits[i].From;
            // A boss can go down before a single employee has acted.
            foreach(int seat in s.Turn.Order) if(seat>=0) return seat;
            throw new InvalidOperationException("missing employee");
        }
    }

    // Only resolved impacts get a receipt. Opening a forecast makes deep copies.
    [Serializable]
    public sealed class CarryNote
    {
        public int Sender, Key, At, Root, Order, Opener, Face, FirstTo, FirstRaw, Aim, Raw, To, Delta;
        public bool Opened => At>0;
        public bool Helpful => To<0?Delta<0:Delta>0;
        public bool Trouble => Delta!=0 && !Helpful;
        internal CarryNote Copy() => (CarryNote)MemberwiseClone();
        public bool Matches(Impact h) => Opened && h!=null && h.At==At && h.Root==Root && h.Order==Order &&
            h.From==Opener && h.Original==Aim && h.Raw==Raw && h.To==To && h.Delta==Delta && h.Cause==Technique.NightEffect;
        internal bool Valid(NightState n,Frame s,int from)
        {
            if((uint)Sender>=s.Count) return false;
            if(!Opened) return At==0 && Key==0 && Root==0 && Order==0 && Opener==0 && Face==0 &&
                FirstTo==0 && FirstRaw==0 && Aim==0 && Raw==0 && To==0 && Delta==0;
            if(Key/4!=from+1 || Key>n.Key || Key%4==3 || (n.Visited&(1<<Key))==0 || At>s.Now ||
                Root<1 || Root>s.Roll || (uint)(Order-1)>=2 || (uint)Opener>=s.Count || Opener==Sender ||
                (uint)Face>=NightCarry.Faces || FirstTo< -1 || FirstTo>=s.Count || FirstRaw< -512 || FirstRaw>512 ||
                To< -1 || To>=s.Count || Delta< -s.MaxTeam || Delta>s.MaxTeam) return false;
            int power=NightCarry.Power(n,from,Opener,Key);
            NightCarry.Roll(n.Zones[from],Sender,Opener,NightCarry.Aim(n.Kits[Sender]),NightCarry.Effect(n.Kits[Opener]),
                power,Face,FirstTo,FirstRaw>0,out int target,out int amount);
            return Aim==target && Raw==amount;
        }
    }

    public sealed partial class NightState
    {
        public bool Carries;
        public CarryNote[] Cases=Array.Empty<CarryNote>();
        public int CaseRoll, CaseBy, CaseAt;
        public CarryNote Incoming => Carries && Leg>0?Cases[Leg-1]:null;
        public int Origin => Leg>0?Zones[Leg-1]:-1;
        public bool CanDeliver => Carries && Leg>0 && !Boss && !Incoming.Opened;
        public bool InFlight(Frame s) => CaseRoll>0 && !Incoming.Opened && s.Roll==CaseRoll && s.Phase==Phase.Fight;
        public int OpenedCases {
            get {
                int total=0;
                if(Carries) foreach(var note in Cases) if(note.Opened) total++;
                return total;
            }
        }
        internal void SendCase(Frame s)
        {
            if(!Carries || Final) return;
            Array.Resize(ref Cases,Leg+1);
            Cases[Leg]=new CarryNote { Sender=NightCarry.LastWorker(s) };
        }
        internal bool ValidCarry(Frame s)
        {
            if(!Carries) return CaseRoll==0 && CaseBy==0 && CaseAt==0 && (Cases==null || Cases.Length==0);
            if(!Signals || Cases==null || Cases.Length!=Math.Min(5,Settled)) return false;
            int last=0;
            for(int i=0;i<Cases.Length;i++) {
                var note=Cases[i];
                if(note==null || !note.Valid(this,s,i)) return false;
                if(note.Opened) {
                    if(note.At<=last) return false;
                    last=note.At;
                }
                if(i==Leg && note.Sender!=NightCarry.LastWorker(s)) return false;
            }
            // The HUD and each worker's last effect can refer to an opening
            // only in the street where the matching parcel landed.
            if(NightCarry.Is(LastCode) && (CaseRoll==0 || Leg==0 || Boss ||
                LastCode!=NightCarry.Start+Origin || Incoming.Key!=Key || LastAt!=Incoming.At ||
                LastOwner!=Incoming.Opener || LastTarget!=Incoming.To)) return false;
            for(int i=0;i<Kits.Length;i++) {
                var k=Kits[i];
                if(NightCarry.Is(k.Last) && (CaseRoll==0 || Leg==0 || Boss || k.Last!=NightCarry.Start+Origin ||
                    Incoming.Key!=Key || i!=Incoming.Opener || k.At!=Incoming.At ||
                    k.Target!=Incoming.To || k.Delta!=Incoming.Delta)) return false;
            }
            if(Leg==0 || Boss) return CaseRoll==0 && CaseBy==0 && CaseAt==0;
            var current=Incoming;
            if(CaseRoll==0) return CaseBy==0 && CaseAt==0 && current.Key!=Key;
            if((uint)CaseRoll>s.Roll || (uint)CaseBy>=s.Count || CaseBy==current.Sender ||
                CaseAt<=0 || CaseAt>s.Now || s.Phase==Phase.Draw) return false;
            if(!current.Opened) return InFlight(s) && !s.Between && s.Cause==Technique.NightEffect && s.Actor==CaseBy &&
                s.Streak>=1 && s.Streak<=2 && !s.Healing && s.TargetAt-s.PhaseTicks<=NightCarry.Windup &&
                s.Latest!=null && s.Latest.At==CaseAt && s.Latest.From==CaseBy &&
                s.Latest.Root==CaseRoll && s.Latest.Order==s.Streak-1;
            if(current.Opener!=CaseBy || current.Root!=CaseRoll || current.Key!=Key || current.At<=CaseAt) return false;
            bool expected=false;
            foreach(var h in s.Hits) {
                if(h.Root!=CaseRoll) continue;
                if(h.Order==0 && (h.From!=CaseBy || h.Raw!=current.FirstRaw || h.To!=current.FirstTo)) return false;
                if(h.Order==current.Order-1 && (h.At!=CaseAt || h.From!=CaseBy ||
                    h.Order==1 && !NightMix.Is(h.Source-1))) return false;
                if(h.At==current.At && current.Matches(h) && h.Source==1+NightCarry.Start+Origin) expected=true;
            }
            return expected || s.Hits.Count==12 && s.Hits[0].At>current.At;
        }
    }

    internal sealed partial class NightCombat
    {
        int caseTarget,caseRaw;

        void QueueCase(Impact h)
        {
            if(!n.CanDeliver || h.From==n.Incoming.Sender || n.Mounted(h) ||
                s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn)) return;
            // The opening card has landed. If the shoes have already booked
            // contact two, deliver right after them. A knockout cancels the
            // queue without spending the package or revealing its address.
            int owner=n.Incoming.Sender,opener=h.From,face=Pick(NightCarry.Faces);
            caseTarget=h.To; caseRaw=h.Raw;
            NightCarry.Roll(n.Origin,owner,opener,NightCarry.Aim(K(owner)),NightCarry.Effect(K(opener)),
                NightCarry.Power(n,n.Leg-1,opener,n.Key),face,caseTarget,caseRaw>0,out int to,out int amount);
            priority=-1;
            Hit(opener,to,amount,NightCarry.Start+n.Origin,0,face);
            priority=0;
        }

        void LandCase(Impact h)
        {
            if(!NightCarry.Is(current.Code)) return;
            var note=n.Incoming;
            note.Key=n.Key; note.At=h.At; note.Root=h.Root; note.Order=h.Order;
            note.Opener=h.From; note.Face=current.Extra;
            note.FirstTo=caseTarget; note.FirstRaw=caseRaw;
            note.Aim=h.Original; note.Raw=h.Raw; note.To=h.To; note.Delta=h.Delta;
        }
    }
}
