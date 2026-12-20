using System;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    // A pair of matching garments and one odd item. Only a boss can
    // cash it in, and only the first eligible weapon in the whole party.
    public static class NightBonus
    {
        public const string Title="2+1 사은품";
        public const int Start=NightTransfer.End+1, Count=48, End=Start+Count-1;
        public const int Faces=100000, Windup=27, Grand=100;
        public const int Plain=0, Exchange=1, Wholesale=2, Sellout=3, Refund=4;
        public static readonly int[] Weights={75000,24000,998,1,1};
        public static readonly string[] Labels={
            "폭죽 한 통","적군 간식","또 때려요?","무상 수리",
            "자체 폭발","직원 간식","셀프 복사","반품 접수",
            "덤으로 한 방","약 한 봉지","복사본","취소 도장",
            "옆자리 뇌관","간식 나눔","쌍둥이 표","대리 반품"
        };
        public static readonly string[] TargetNames={"보스","본인","방금 맞은 쪽","다음 자리"};
        public static readonly string[] Effects={"피해 3","회복 3","직전 효과 복사","직전 효과 반대로"};
        public static readonly string[] Places={"머리","작업복","신발"};
        public static readonly string[] Extras={"주소 변경","품목 교환","하나 더"};
        public static readonly string[] Changes={"반대편에 배달","회복과 피해 교환","위력 두 배"};
        public static readonly string[] Outcomes={"정상 배송","","도매가","재고 정리","전액 환불"};
        public static bool Is(int code) => code>=Start && code<=End;
        public static int Pair(int id) => id/4%4;
        public static int Extra(int id) => id%4;
        public static int Place(int id) => id/16;
        public static string Label(int id) => Labels[id%16];
        public static string Detail(int id) => TargetNames[Pair(id)]+" · "+Effects[Extra(id)]+" · "+Changes[Place(id)]+" 24%";
        public static string Result(int id,int outcome) => outcome==Exchange?Extras[Place(id)]:Outcomes[outcome];
        public static string Rate(int outcome) => (Weights[outcome]/1000m).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture)+"%";
        public static int Id(NightKit k)
        {
            if(k.Items[7]<0 || k.Items[8]<0 || k.Items[9]<0 || k.Pieces!=2) return -1;
            int pair=k.Suit;
            for(int slot=7;slot<=9;slot++) {
                int odd=k.Items[slot]/C.PerFamily;
                if(odd!=pair) return (slot-7)*16+NightWork.Department(pair)*4+NightWork.Department(odd);
            }
            return -1;
        }
        public static int Draw(int face)
        {
            if((uint)face>=Faces) throw new ArgumentOutOfRangeException(nameof(face));
            for(int i=0;i<Weights.Length;i++) {
                if(face<Weights[i]) return i;
                face-=Weights[i];
            }
            throw new InvalidOperationException();
        }
        public static void Apply(int id,int result,int owner,int seats,int anchor,int delta,out int to,out int raw)
        {
            if((uint)id>=Count || (uint)result>=Weights.Length || seats<2 || seats>4 ||
                (uint)owner>=seats || anchor< -1 || anchor>=seats || delta==0 || delta< -80 || delta>80)
                throw new ArgumentOutOfRangeException();
            int pair=Pair(id),part=Extra(id);
            to=pair==0?-1:pair==1?owner:pair==2?anchor:(owner+1)%seats;
            int copy=Math.Max(-5,Math.Min(5,delta));
            raw=part==0?-3:part==1?3:part==2?copy:-copy;
            switch(result) {
                case Exchange:
                    if(Place(id)==0) to=to<0?owner:-1;
                    else if(Place(id)==1) raw=-raw;
                    else raw*=2;
                    break;
                case Wholesale: raw*=10; break;
                case Sellout: to=-1; raw=-Grand; break;
                case Refund: to=-1; raw=Grand; break;
            }
        }
    }

    [Serializable]
    public struct BonusNote
    {
        public int Leg,Turn,Root,At,Owner,Id,Result,Anchor,Change;
        public int Original,Raw,To,Delta,Left,Blocked,Overflow,Aid;
        public int Prior => Left-Delta;
        public int Key => Leg*4+3;
        public bool Seen => At>0;
        public bool Follows(Impact h,NightKit kit) => h!=null && h.Order==0 && h.From==Owner &&
            h.Root==Root && h.At<At && h.Cause==Technique.Basic && h.Partner==-1 && h.Source==0 &&
            h.To==Anchor && h.Delta==Change && h.Drawn==kit.Items[1]+1 && h.Combo==0 && h.Tape==0;
        public bool Matches(NightHighlight h,int seat) => Seen && Owner==seat && h.Key==Key &&
            h.At==At && h.Turn==Turn && h.Order==1 && h.To==To && h.Delta==Delta &&
            h.Source==NightBonus.Start+Id+1 && h.Ticket==0 && !h.Before;
        public bool Matches(Impact h) => Seen && h!=null && h.From==Owner && h.At==At &&
            h.Root==Root && h.Order==1 && h.Cause==Technique.NightEffect && h.Partner==-1 &&
            h.Source==NightBonus.Start+Id+1 && h.To==To && h.Delta==Delta &&
            h.Original==Original && h.Raw==Raw && h.Blocked==Blocked && h.Overflow==Overflow &&
            h.Aid==Aid && h.Combo==0 && h.Tape==0 && h.Drawn==0;
    }

    public sealed partial class NightState
    {
        public bool Bonuses;
        public int BonusRoll;
        public BonusNote[] BonusLog=Array.Empty<BonusNote>();
        public BonusNote BonusAt(int leg)
        {
            if(Bonuses && BonusLog!=null) foreach(var note in BonusLog) if(note.Leg==leg) return note;
            return default;
        }
        public bool Wrapping(Frame s) => Bonuses && BonusRoll>0 && s.Roll==BonusRoll &&
            s.Phase==Phase.Fight && !s.Between && s.Streak==1 && s.Cause==Technique.NightEffect;
        internal bool BonusSource(int code,int owner,int at)
        {
            if(!NightBonus.Is(code)) return true;
            var note=BonusAt(Leg);
            return note.Seen && note.Owner==owner && note.At==at && code==NightBonus.Start+note.Id;
        }
        internal bool ValidBonuses(Frame s)
        {
            if(!Bonuses) return BonusRoll==0 && (BonusLog==null || BonusLog.Length==0);
            if(!Tandems || s.Turn==null || BonusLog==null || BonusLog.Length>3 ||
                !BonusSource(LastCode,LastOwner,LastAt)) return false;
            for(int i=0;i<Kits.Length;i++) if(!BonusSource(Kits[i].Last,i,Kits[i].At)) return false;
            int leg=2,last=0,roll=0;
            foreach(var a in BonusLog) {
                if(a.Leg<=leg || a.Leg>Leg || a.Key>Key || WinnerAt(a.Key)<0 ||
                    a.Root<=roll || a.Root>s.Roll || a.At<=last || a.At>s.Now || a.Turn<1 || a.Turn>s.Turn.Draws ||
                    (uint)a.Owner>=s.Count || (uint)a.Id>=NightBonus.Count || a.Id!=NightBonus.Id(Kits[a.Owner]) ||
                    (uint)a.Result>=NightBonus.Weights.Length || !Actor(a.Anchor) || !Actor(a.To) ||
                    a.Change==0 || a.Change< -s.MaxTeam || a.Change>s.MaxTeam ||
                    a.Delta< -s.MaxTeam || a.Delta>s.MaxTeam || a.Aid>0 && (a.To<0 || a.Delta>0) ||
                    (uint)a.Blocked>6 || (uint)a.Overflow>512 || (uint)a.Aid>3) return false;
                NightBonus.Apply(a.Id,a.Result,a.Owner,s.Count,a.Anchor,a.Change,out int to,out int raw);
                int max=a.To<0?HealthAt(a.Key,s.Count):s.MaxTeam;
                if(a.Raw!=raw || a.Original!=to || (uint)a.Left>max || a.Prior<=0 || a.Prior>max ||
                    a.Overflow>0 && (a.Delta<0 || a.Left!=max)) return false;
                if(a.Key==Key) {
                    if(s.Phase==Phase.Draw || s.Hits.Count==0) return false;
                    bool found=false;
                    for(int i=0;i<s.Hits.Count;i++) {
                        var h=s.Hits[i];
                        if(h.At!=a.At && (h.Root!=a.Root || h.Order!=1)) continue;
                        if(!a.Matches(h) || i>0 && !a.Follows(s.Hits[i-1],Kits[a.Owner])) return false;
                        if(i==s.Hits.Count-1) {
                            // The next ticket may change both pools before
                            // anyone acts. The receipt is the earlier total.
                            int left=a.To<0?s.Enemy:s.Team;
                            var t=s.Turn;
                            if(a.At<t.At && (t.Step==TurnStep.Showing || t.Step==TurnStep.Acting))
                                left-=a.To<0?t.FoeChange:t.TeamChange;
                            if(a.Left!=left) return false;
                        }
                        found=true;
                    }
                    if(!found && a.At>=s.Hits[0].At) return false;
                }
                leg=a.Leg; last=a.At; roll=a.Root;
            }
            if(BonusRoll==0) return true;
            var first=s.Latest;
            return Boss && Leg>=3 && leg<Leg && Wrapping(s) && !s.Healing &&
                (uint)s.Actor<s.Count && NightBonus.Id(Kits[s.Actor])>=0 &&
                s.TargetAt-s.PhaseTicks<=NightBonus.Windup && first!=null && first.From==s.Actor &&
                first.Root==BonusRoll && first.Order==0 && first.Delta!=0 && first.Drawn==Kits[s.Actor].Items[1]+1 &&
                first.Cause==Technique.Basic && first.Partner==-1 && first.Combo==0 && first.Tape==0 &&
                s.Turn.Kind==Surprise.Normal && !GoldTicket.Applies(s.Turn);
        }
    }

    internal sealed partial class NightCombat
    {
        DrawBag coupons;
        internal void BonusSeed(uint seed) => coupons=new DrawBag(seed^0x591c95e3u);

        // Leave the final weapon for a transfer. A coupon claims contact
        // two, never an extra tick beyond the usual four-hit ceiling.
        void QueueBonus(int owner,Impact h)
        {
            if(!n.Bonuses || !n.Boss || n.Leg<3 || n.BonusAt(n.Leg).Seen || lastCard || playSlot!=1 ||
                h.Delta==0 || h.Combo!=0 || h.Tape!=0 || h.Cause!=Technique.Basic ||
                s.Turn.Kind!=Surprise.Normal || GoldTicket.Applies(s.Turn) || n.Mounted(h)) return;
            int id=NightBonus.Id(K(owner));
            if(id<0) return;
            n.BonusRoll=s.Roll;
            priority=-1;
            Hit(owner,owner,0,NightBonus.Start+id);
            priority=0;
        }

        // Nothing about the face, including which side it helps, exists
        // during the wind-up. Redirection and defences apply after this.
        void OpenBonus()
        {
            int seat=current.By;
            int result=NightBonus.Draw(coupons.Pick(NightBonus.Faces));
            NightBonus.Apply(current.Code-NightBonus.Start,result,seat,Count,root.To,root.Delta,out int target,out int amount);
            current=new Shot(seat,target,amount,current.Code,extra:result);
        }
        void LandBonus(Impact h)
        {
            n.BonusRoll=0;
            int index=n.BonusLog.Length;
            Array.Resize(ref n.BonusLog,index+1);
            n.BonusLog[index]=new BonusNote {
                Leg=n.Leg,Turn=s.Turn.Number,Root=h.Root,At=h.At,Owner=h.From,
                Id=current.Code-NightBonus.Start,Result=current.Extra,Anchor=root.To,Change=root.Delta,
                Original=h.Original,Raw=h.Raw,To=h.To,Delta=h.Delta,Left=h.To<0?s.Enemy:s.Team,
                Blocked=h.Blocked,Overflow=h.Overflow,Aid=h.Aid
            };
            Fire(h.From,current.Code,0,h.To);
        }
    }
}
