using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A completely wasted heal with no scheduled follow-up can be bottled
    // once on the first three streets of either of the first two stops.
    public static class NightFizz
    {
        public const string Title="리필 사고";
        public const int Start=NightRescue.End+1,Count=64,End=Start+Count-1,Legs=2;
        public const int Regular=0,Lid=1,Ice=2,Fountain=3,Rupture=4;
        public const int Faces=1000000,Windup=25,Limit=8;
        public static readonly int[] Weights={650000,250000,99998,1,1};
        public static readonly string[] Flavors={
            "폭죽 체리","호출 오렌지","방탄 밀크","쌍화 레몬",
            "되쏘는 자몽","쌍둥이 배","찌릿 포도","예약 빙수",
            "반품 사이다","앙코르 소다","홀짝 수박","우정 딸기",
            "살얼음 매실","철분 자두","풍선껌 라임","마감 식혜"
        };
        public static readonly string[] Cups={"로켓 컵","보온병","뒤집개 컵","배달 컵"};
        public static readonly string[] Lids={"두 배 샷","내 몫으로","거꾸로","오배송"};
        public static readonly string[] LidRules={
            "위력 두 배","내가 회복으로 받기","회복과 피해 교환","상대편으로 배달"
        };
        public static readonly string[] Names={"기본 맛","컵 발동","얼음만 가득","공짜 분수","배관 파열"};
        public static readonly string[] Effects={
            "적 피해 X+2","다음 동료 회복 X+1","나 회복 X","다음 동료 회복 X×2",
            "처음 받은 쪽 피해 X","반대편 회복 X+1","적 피해 X×2","다음 동료 회복 3",
            "나 회복 X+3","적 피해 4","홀수면 내게 피해 7, 짝수면 적 피해 7","다음 동료 회복 인원×2",
            "적 피해 3","나 피해 X","다음 동료 피해 1","나 회복 2+인원"
        };
        // The cup can remix the drink, but it does not double its meter cost.
        static readonly int[] Meter={0,1,2,0,1,1,-1,2,0,1,0,1,0,2,3,2};

        public static bool Is(int code) => code>=Start && code<=End;
        public static int Id(NightKit k) => k.Main*4+NightWork.Department(k.Items[2]/14);
        public static int Flavor(int id) => id/4;
        public static int Cup(int id) => id%4;
        public static string Label(int id) => Flavors[Flavor(id)];
        public static string Outcome(int id,int result) => result==Lid?Lids[Cup(id)]:result==Regular?Label(id):Names[result];
        public static string Rate(int result) => (Weights[result]/10000m).ToString("0.####",System.Globalization.CultureInfo.InvariantCulture)+"%";
        public static string Detail(int id)
        {
            int f=Flavor(id),p=Meter[f];
            return Effects[f]+(p==0?"":" · 합동기 "+(p>0?"+":"")+p);
        }
        public static string Rule(int id,int result)
        {
            switch(result) {
                case Lid: return LidRules[Cup(id)];
                case Ice: return "나 피해 1 · 합동기 +2";
                case Fountain: return "나 회복 99 · 합동기 가득";
                case Rupture: return "나 피해 99 · 합동기 소진";
                default: return Detail(id);
            }
        }
        public static int Draw(int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            for(int i=0;i<Weights.Length;i++) {
                face-=Weights[i];
                if(face<0) return i;
            }
            throw new InvalidOperationException();
        }
        public static int Power(int id,int result,int capacity,int before)
        {
            switch(result) {
                case Fountain: return capacity-before;
                case Rupture: return -before;
                default:
                    int change=result==Ice?2:Meter[Flavor(id)];
                    return Math.Min(capacity,Math.Max(0,before+change))-before;
            }
        }

        // A side identifies a party member or the opponent. Street targeting
        // picks a living unit on contact, without reviving a departed one.
        public static void Serve(int id,int result,int owner,int seats,int anchor,int waste,out int to,out int raw)
        {
            int next=(owner+1)%seats,x=Math.Min(Limit,waste);
            to=owner;
            if(result>=Ice) {
                raw=result==Fountain?99:result==Rupture?-99:-1;
                return;
            }
            switch(Flavor(id)) {
                case 0: to=-1; raw=-x-2; break;
                case 1: to=next; raw=x+1; break;
                case 2: raw=x; break;
                case 3: to=next; raw=x*2; break;
                case 4: to=anchor; raw=-x; break;
                case 5: to=anchor<0?next:-1; raw=x+1; break;
                case 6: to=-1; raw=-x*2; break;
                case 7: to=next; raw=3; break;
                case 8: raw=x+3; break;
                case 9: to=-1; raw=-4; break;
                case 10: if((x&1)==0) to=-1; raw=-7; break;
                case 11: to=next; raw=seats*2; break;
                case 12: to=-1; raw=-3; break;
                case 13: raw=-x; break;
                case 14: to=next; raw=-1; break;
                default: raw=2+seats; break;
            }
            if(result!=Lid) return;
            switch(Cup(id)) {
                case 0: raw*=2; break;
                case 1: to=owner; raw=Math.Abs(raw); break;
                case 2: raw=-raw; break;
                case 3: to=to<0?next:-1; break;
            }
        }
    }

    [Serializable]
    public struct FizzNote
    {
        public int Key,Turn,Root,At,Owner,Anchor,Waste,Id,Result;
        public int Original,Raw,To,Delta,Unit,Spill,Left,Blocked,Overflow,Aid,Energy,Gain;
        public int Leg => Key/4;
        public bool Seen => At>0;
        public static bool Empty(Impact h) => h!=null && h.From>=0 && h.Order==0 && h.Drawn>0 &&
            h.Cause==Technique.Basic && h.Partner==-1 && h.Source==0 && h.Combo==0 && h.Tape==0 &&
            h.Overflow>0 && h.Delta==0;
        public bool Follows(Impact h) => Empty(h) && h.Root==Root && h.From==Owner &&
            h.At<At && h.To==Anchor && h.Overflow==Waste;
        public bool Matches(NightHighlight a,int seat) => Seen && a.Key==Key && a.Turn==Turn && a.At==At &&
            a.Order==1 && Owner==seat && a.To==To && a.Delta==Delta && a.Unit==Unit && a.Spill==Spill &&
            a.Source==NightFizz.Start+Id+1 && a.Ticket==0 && !a.Before;
        public bool Matches(Impact h) => Seen && h!=null && h.From==Owner && h.At==At && h.Root==Root &&
            h.Order==1 && h.Cause==Technique.NightEffect && h.Partner==-1 && !h.Double &&
            h.Source==NightFizz.Start+Id+1 && h.To==To && h.Delta==Delta && h.Original==Original &&
            h.Raw==Raw && h.Blocked==Blocked && h.Overflow==Overflow && h.Aid==Aid &&
            h.ChargeBefore==Energy && h.Combo==0 && h.Tape==0 && h.Drawn==0;
    }

    public sealed partial class NightState
    {
        public bool Drinks;
        public int FizzRoll;
        public FizzNote[] FizzLog=Array.Empty<FizzNote>();
        public FizzNote DrinkAt(int leg)
        {
            if(Drinks && FizzLog!=null) foreach(var note in FizzLog) if(note.Leg==leg) return note;
            return default;
        }
        public bool Pouring(Frame s) => Drinks && FizzRoll>0 && s.Roll==FizzRoll &&
            s.Phase==Phase.Fight && !s.Between && s.Streak==1 && s.Cause==Technique.NightEffect;
        public bool HasCup => Drinks && !Boss && Leg<NightFizz.Legs && !DrinkAt(Leg).Seen;

        bool ValidDrinkSource(int code,int owner,int at)
        {
            if(!NightFizz.Is(code)) return true;
            var note=DrinkAt(Leg);
            return note.Seen && note.Key==Key && note.Owner==owner && note.At==at && code==NightFizz.Start+note.Id;
        }
        bool ValidDrinkTrail(Frame s,FizzNote a)
        {
            if(s.Phase==Phase.Draw || s.Hits.Count==0 || a.Root==StuntRoll || a.Turn>s.Turn.Number) return false;
            for(int i=0;i<s.Hits.Count;i++) {
                var h=s.Hits[i];
                if(h.At!=a.At && (h.Root!=a.Root || h.Order!=1)) continue;
                var line=Pack.Trail[i];
                if(!a.Matches(h) || i>0 && !a.Follows(s.Hits[i-1]) || line.To+1!=a.Unit ||
                    C.Bits(line.Spill)!=a.Spill) return false;
                if(i!=s.Hits.Count-1) return true;
                int left=a.To<0?Pack.Life[a.Unit-1]:s.Team;
                var t=s.Turn;
                if(a.At<t.At && (t.Step==TurnStep.Showing || t.Step==TurnStep.Acting)) {
                    if(a.To<0 && t.FoeChange!=0) return true;
                    if(a.To>=0) left-=t.TeamChange;
                }
                return left==a.Left;
            }
            return s.Hits.Count==12 && s.Hits[0].At>a.At;
        }
        internal bool ValidDrinks(Frame s)
        {
            if(!Drinks) return FizzRoll==0 && (FizzLog==null || FizzLog.Length==0);
            if(!Rescues || s.Turn==null || FizzLog==null || FizzLog.Length>NightFizz.Legs ||
                !ValidDrinkSource(LastCode,LastOwner,LastAt)) return false;
            for(int i=0;i<Kits.Length;i++) if(!ValidDrinkSource(Kits[i].Last,i,Kits[i].At)) return false;
            int leg=-1,last=0,roll=0;
            foreach(var a in FizzLog) {
                if((uint)a.Key>Key || a.Leg<=leg || a.Leg>=NightFizz.Legs || a.Key%4==3 || WinnerAt(a.Key)<0 ||
                    a.Root<=roll || a.Root>s.Roll || a.At<=last || a.At>s.Now || a.Turn<1 || a.Turn>s.Turn.Draws ||
                    (uint)a.Owner>=s.Count || (uint)a.Id>=NightFizz.Count || a.Id!=NightFizz.Id(Kits[a.Owner]) ||
                    (uint)a.Result>=NightFizz.Weights.Length || !Actor(a.Anchor) || !Actor(a.To) || a.Waste<1 || a.Waste>512 ||
                    (uint)a.Energy>s.Capacity || a.Gain!=NightFizz.Power(a.Id,a.Result,s.Capacity,a.Energy) ||
                    a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam || a.Aid>0 && (a.To<0 || a.Delta>0) ||
                    (uint)a.Blocked>6 || (uint)a.Overflow>512 || (uint)a.Aid>3) return false;
                NightFizz.Serve(a.Id,a.Result,a.Owner,s.Count,a.Anchor,a.Waste,out int to,out int raw);
                if(a.Original!=to || a.Raw!=raw) return false;
                if(a.To<0) {
                    int count=UnitCount(GoalAt(a.Leg,a.Key%4));
                    if(a.Unit<1 || a.Unit>count || (uint)a.Spill>=count || a.Spill>0 && a.Delta>= -a.Spill) return false;
                } else if(a.Spill!=0 || a.Unit!=0) return false;
                int cap=a.To<0 && a.Key==Key?UnitHP(a.Unit-1):s.MaxTeam;
                int before=a.Left-a.Delta-a.Spill;
                if((uint)a.Left>cap || before<=a.Aid || before>cap || a.Overflow>0 &&
                    (a.Delta<0 || (a.To>=0 || a.Key==Key) && a.Left!=cap)) return false;
                if(a.Key==Key && !ValidDrinkTrail(s,a)) return false;
                leg=a.Leg; last=a.At; roll=a.Root;
            }
            if(FizzRoll==0) return true;
            var first=s.Latest;
            return HasCup && Pouring(s) && !s.Healing && FizzNote.Empty(first) && (uint)s.Actor<s.Count &&
                first.From==s.Actor && first.Root==FizzRoll && !Mounted(first) && s.TargetAt-s.PhaseTicks<=NightFizz.Windup &&
                s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn);
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag drinks;
        internal void FizzSeed(uint seed) => drinks=new DrawBag(seed^0xa395f641u);

        // Last in line. A property, a habit or an ordinary reaction already
        // waiting takes the whole slot. Never displace a teammate's reaction.
        void QueueDrink(Impact h)
        {
            if(!n.HasCup || queue.Count!=0 || !FizzNote.Empty(h) || n.Mounted(h) ||
                s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn)) return;
            n.FizzRoll=s.Roll;
            Hit(h.From,h.From,0,NightFizz.Start+NightFizz.Id(K(h.From)));
        }

        // Do not transmit a result or a target before the cup lands.
        void OpenDrink()
        {
            int seat=current.By;
            int result=NightFizz.Draw(drinks.Pick(NightFizz.Faces));
            NightFizz.Serve(current.Code-NightFizz.Start,result,seat,Count,root.To,s.Latest.Overflow,
                out int to,out int raw);
            current=new Shot(seat,to,raw,current.Code,extra:result);
        }

        void LandDrink(Impact h)
        {
            n.FizzRoll=0;
            int index=n.FizzLog.Length,id=current.Code-NightFizz.Start;
            int gain=NightFizz.Power(id,current.Extra,s.Capacity,h.ChargeBefore);
            Charge(gain);
            var line=n.Pack.Trail[n.Pack.Trail.Count-1];
            Array.Resize(ref n.FizzLog,index+1);
            n.FizzLog[index]=new FizzNote {
                Key=n.Key,Turn=s.Turn.Number,Root=h.Root,At=h.At,Owner=h.From,Anchor=root.To,
                Id=id,Result=current.Extra,Waste=s.Latest.Overflow,Energy=h.ChargeBefore,Gain=gain,
                Original=h.Original,Raw=h.Raw,To=h.To,Delta=h.Delta,Unit=line.To+1,Spill=C.Bits(line.Spill),
                Left=h.To<0?n.Pack.Life[line.To]:s.Team,Blocked=h.Blocked,Overflow=h.Overflow,Aid=h.Aid
            };
            Fire(h.From,current.Code,0,h.To);
        }
    }
}
