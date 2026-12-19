using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void Announce()
        {
            var s=game;
            string label=Technique.Name(s.Cause),detail;
            switch(s.Cause) {
                case Technique.Coin: detail="앞면은 우리, 뒷면은 꿀꺽통!"; break;
                case Technique.Drum: detail="두 번째는 누가 맞을까?"; break;
                case Technique.Bite: detail="누구 사탕을 뺏어 갈까?"; break;
                case Technique.Duet:
                    int id=DuoId(s.Actor,s.Partner);
                    Broadcast(Duo.Call(id),Pair(s.Actor,s.Partner),true,crest:id);
                    return;
                case Technique.Opener: detail=s.Healing?"첫 회복이 세 배!":"첫 타가 세 배!"; break;
                case Technique.Overtime: detail="한쪽이 쓰러진다!"; break;
                default:
                    label=s.Double?"더블 찬스  ×2":NameOf(s.Actor)+"의 한 수";
                    detail=s.Double?(s.Healing?"이번엔 누굴 살릴까?":"누가 두 배로 맞을까?"):"결과는 잠시 후!";
                    break;
            }
            Broadcast(label,detail,true);
        }

        void ChargeMeter(HitBeat beat)
        {
            int n=game.Capacity;
            bool full=beat.Charge==n;
            string label=full?(game.Partner>=0?"합동 발동!":"합동 준비!"):chargeText.Show("합동기",beat.Charge,n,"  ");
            ui.Words(label,581,861,141,36,19,full?Sun:White);
            float w=332f/n;
            for(int i=0;i<n;i++) {
                float x=725+i*w;
                ui.Box(x,871,w-5,15,0x444569,6);
                if(i>=beat.Charge) continue;
                bool added=beat.Landed && i>=beat.Hit.ChargeBefore;
                float pop=feedback>0 && added?Hop(beat.Age/6):0;
                ui.Box(x,871-3*pop,w-5,15+6*pop,full?Sun:Aqua,6);
                ui.Box(x+5,872-3*pop,w-13,4,Milk,2,.6f);
            }
        }

        // Do not show the destination of an in-flight link, including on a freshly joined client.
        int VisibleChainEnd(HitBeat beat,float tick)
        {
            if(ShowingHistory || beat.Recap) return -1;
            int last=beat.Index-(beat.Landed?0:1);
            if(last<0) return -1;
            var h=game.Hits[last];
            bool building=game.Streak>0 && h.Root==game.Roll && game.Phase==Phase.Fight;
            return (building || h.Order>0) && tick-h.At<39 ? last:-1;
        }

        static readonly string[] shortSeals={"반사","치료","과충전","나눔","보상","사과"};
        static readonly string[] beatNames={"1타","2타","3타","4타"};
        static readonly string[] beatDigits={"1","2","3","4"};
        readonly (int Mask,int Actor,int Cause,SealCue Cue,string Note)[] chainHelp=
            new (int,int,int,SealCue,string)[4];

        string CauseAt(int index)
        {
            var h=game.Hits[index];
            int mask=ChainNotes.Sources(game.Hits,index);
            if(mask==0) return Reason(h);
            ref var last=ref chainHelp[h.Order];
            if(last.Mask!=mask || last.Actor!=h.From || last.Cause!=h.Cause || last.Cue!=h.Cue)
                last=(mask,h.From,h.Cause,h.Cue,ChainNotes.Explain(h,mask));
            return last.Note??Reason(h);
        }

        // Let a pair of six-letter aliases share a wider first cell.
        static float StripWidth(int count) => Mathf.Min(681,count*226);
        static float FirstBonus(Impact first,int count) =>
            count==4 && first.Partner>=0?51:0;

        // The upper line is the person who acted. The lower one is the
        // result. Highlight only the actions that could open the next seal.
        void LinkCell(Impact h,float x,float width,bool current,bool source,bool hot,bool marked,bool shown)
        {
            int header=hot?Aqua:current?Sun:source?Aqua:Indigo;
            float inner=width-4;
            ui.Box(x,95,inner,54,Ink,6,.97f);
            if(!shown) {
                ui.Words(beatNames[h.Order]+(current?"  ·  추첨 중":""),x+6,94,inner-12,54,21,
                    hot || current?header:Slate);
                if(hot || current) ui.Box(x+8,95,inner-16,4,header,2);
            } else {
                bool lit=hot || current || source;
                ui.Box(x+2,96,inner-4,24,header,4);
                ui.Box(x+6,96,25,24,lit?Ink:Slate,3);
                ui.Words(beatDigits[h.Order],x+6,94,24,26,18,lit?header:Ink);
                ref var label=ref Caption(h);
                int hue=h.Delta==0?Milk:h.Delta<0?(h.To<0?Sun:0xff9380):0xa9ff86;
                string lead=label.Lead.Length*14>inner-37?label.ShortLead:label.Lead;
                ui.Words(lead,x+32,94,inner-37,26,19,lit?Ink:Milk);
                ui.Words(label.Link,x+6,118,inner-12,30,21,hue);
            }
            if(marked) ui.Box(x+9,146,inner-18,5,Chili,3);
        }

        void ChainStrip(int last)
        {
            var hits=game.Hits;
            int count=hits[last].Order+1;
            int start=last-count+1;
            if(start<0 || hits[start].Root!=hits[last].Root) return;
            int sources=ChainNotes.Sources(hits,last);
            float width=StripWidth(count);
            float extra=FirstBonus(hits[start],count);
            float cell=(width-extra)/count;
            float x=802-width*.5f;
            for(int i=start;i<=last;i++) {
                float w=cell+(i==start?extra:0);
                bool source=(sources&(1<<hits[i].Order))!=0;
                LinkCell(hits[i],x,w,i==last,source,false,false,true);
                x+=w;
            }
        }
    }
}
