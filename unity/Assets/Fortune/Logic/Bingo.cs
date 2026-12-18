using System;

namespace Sillyeok
{
    // A shared ticket lasts the whole tournament. At == 0 is an empty square.
    [Serializable]
    public struct BingoStamp
    {
        public int Kind,At,Stage,From,Partner,To,Delta;

        internal int Find(Moment scene)
        {
            if(At<=0 || scene.Stage!=Stage) return -1;
            for(int i=0;i<scene.Hits.Count;i++) {
                var h=scene.Hits[i];
                if(h.At==At && h.From==From && h.Partner==Partner && h.To==To && h.Delta==Delta) return i;
            }
            return -1;
        }
    }

    public static class Bingo
    {
        public const int Count=9;
        public const int Friend=0,Self=1,Doctor=2,Four=3,Counter=4,
            Double=5,DuetFinish=6,DuetHeal=7,Drums=8,Gift=9,Full=10,
            RivalFinish=11,Flowers=12,SealFinish=13;

        public static readonly string[] Names={
            "친구 오발","내 발등","상대 치료","4연쇄","도장 반격",
            "곱빼기 사고","합동 막타","합동 회복","두 번 맞기","상대의 선물","체력 가득",
            "상대 자멸","꽃값 환불","도장 막타"
        };
        public static readonly string[] Clues={
            "다른 팀원에게 피해","자기 자신에게 피해","상대 체력을 회복","한 패에서 네 번 발동","도장으로 상대에게 피해",
            "곱빼기로 아군 피해나 상대 회복","합동기로 상대를 쓰러뜨리기","합동기로 어느 쪽이든 회복",
            "첫 북과 뒷북을 같은 이가 맞기","상대가 우리 팀을 회복","회복으로 팀 체력이 다시 가득",
            "상대가 스스로 쓰러지기","범장원이 우리에게 꽃으로 회복","도장으로 상대를 쓰러뜨리기"
        };

        // Choose three common, four intermediate and two rare events, then shuffle
        // their locations. This stream is never used by the combat or prize draws.
        internal static BingoStamp[] Deal(uint seed)
        {
            var random=new DrawBag(seed^0x629ac38du);
            var card=new BingoStamp[Count];
            int n=0;
            void Pick(int first,int end,int take)
            {
                for(int i=first;i<end && take>0;i++) {
                    if(random.Pick(end-i)>=take) continue;
                    int swap=random.Pick(n+1);
                    card[n++]=card[swap];
                    card[swap].Kind=i;
                    take--;
                }
            }
            Pick(Friend,Double,3);
            Pick(Double,RivalFinish,4);
            Pick(RivalFinish,Names.Length,2);
            return card;
        }

        // Resolve only real, capped HP changes. A single contact can earn several
        // squares. The first witness for a square stays on the card after reconnects.
        internal static bool Record(Frame s,Impact hit)
        {
            int earned=0;
            bool fighter=hit.From>=0,ally=hit.To>=0,damage=hit.Delta<0,heal=hit.Delta>0;
            bool seal=Technique.IsSeal(hit.Cause);
            if(fighter && ally && damage) earned|=1<<(hit.From==hit.To?Self:Friend);
            if(fighter && !ally && heal) earned|=1<<Doctor;
            if(hit.Order==3) earned|=1<<Four;
            if(seal && !ally && damage) earned|=1<<Counter;
            if(hit.Double && hit.Blunder) earned|=1<<Double;
            if(hit.Partner>=0 && heal) earned|=1<<DuetHeal;
            if(hit.Cause==Technique.Echo && s.Hits.Count>=2) {
                var first=s.Hits[s.Hits.Count-2];
                if(first.Root==hit.Root && first.Cause==Technique.Drum && first.To==hit.To)
                    earned|=1<<Drums;
            }
            if(ally && heal) {
                if(!fighter) earned|=1<<Gift;
                if(s.Team==s.MaxTeam) earned|=1<<Full;
                if(hit.Cause==Technique.Bloom) earned|=1<<Flowers;
            }
            if(!ally && damage && s.Enemy==0) {
                if(hit.Partner>=0) earned|=1<<DuetFinish;
                if(!fighter && hit.Cause!=Technique.Overtime) earned|=1<<RivalFinish;
                if(seal) earned|=1<<SealFinish;
            }
            if(earned==0) return false;
            bool added=false;
            for(int i=0;i<Count;i++) {
                ref var cell=ref s.Bingo[i];
                if(cell.At!=0 || (earned&(1<<cell.Kind))==0) continue;
                added=true;
                cell.At=hit.At;
                cell.Stage=s.Stage;
                cell.From=hit.From;
                cell.Partner=hit.Partner;
                cell.To=hit.To;
                cell.Delta=hit.Delta;
            }
            return added;
        }

        public static Moment Replay(Frame s,int square,out int hit)
        {
            hit=-1;
            if(s.Phase!=Phase.Result || s.Bingo==null || (uint)square>=s.Bingo.Length) return null;
            var stamp=s.Bingo[square];
            if(stamp.At==0) return null;
            var clip=s.Moments[stamp.Stage];
            if((hit=stamp.Find(clip))>=0) return clip;
            if(s.Incidents!=null)
                foreach(var other in s.Incidents)
                    if((hit=stamp.Find(other))>=0) return other;
            return null;
        }

        public static bool Valid(Frame s)
        {
            // Older protocol 3 rooms do not send this optional spectator data.
            var card=s.Bingo;
            if(card==null || card.Length==0) return true;
            if(card.Length!=Count) return false;
            int seen=0;
            foreach(var cell in card) {
                if((uint)cell.Kind>=Names.Length || (seen&(1<<cell.Kind))!=0) return false;
                seen|=1<<cell.Kind;
                if(cell.At<0 || cell.At>s.Now || cell.Stage<0 || cell.Stage>s.Stage ||
                   cell.From< -1 || cell.From>=s.Count || cell.Partner< -1 || cell.Partner>=s.Count ||
                   cell.To< -1 || cell.To>=s.Count || cell.Delta< -80 || cell.Delta>80) return false;
                if(cell.At>0 && (cell.Partner>=0 && (cell.From<0 || cell.Partner==cell.From) ||
                   (s.Phase==Phase.Draw && cell.Stage==s.Stage))) return false;
            }
            return true;
        }
    }

    public readonly struct BingoView
    {
        static readonly int[] Lines={7,56,448,73,146,292,273,84};
        public readonly int Marked,Complete,Total,LastAt,LastMask,NewLines;
        public bool Has(int i) => (Marked&(1<<i))!=0;
        public bool InLine(int i) => (Complete&(1<<i))!=0;
        public bool Recent(int i) => (LastMask&(1<<i))!=0;
        public int Gain(int i)
        {
            if((uint)i>=Bingo.Count || Has(i)) return 0;
            int add=0;
            foreach(int line in Lines)
                if((line & ~Marked)==(1<<i)) add++;
            return add;
        }

        // A client's cutoff is the last visible impact, not the latest server tick.
        public BingoView(BingoStamp[] card,int through=int.MaxValue)
        {
            Marked=Complete=Total=LastAt=LastMask=NewLines=0;
            if(card==null || card.Length!=Bingo.Count) return;
            for(int i=0;i<card.Length;i++) {
                int at=card[i].At;
                if(at<=0 || at>through) continue;
                Marked|=1<<i;
                if(at>LastAt) { LastAt=at; LastMask=0; }
                if(at==LastAt) LastMask|=1<<i;
            }
            foreach(int line in Lines) if((Marked&line)==line) {
                Complete|=line;
                Total++;
                if((LastMask&line)!=0) NewLines++;
            }
        }
    }
}
