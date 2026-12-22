using UnityEngine;
using C=Sillyeok.NightCatalog;
using T=Sillyeok.NightTape;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly HandRecall handRecall=new HandRecall();
        int hoveredHand=-1;
        bool ShiftFree => keys.Owner(KeyCode.LeftShift)<0;
        bool PreviewHandOpen => OnNight && game.Picking && !menu && !turnGuide && !ReadingNight &&
            !ComicOpen && !turnJournal.Pinned && sample==null && !ShowingHistory;

        bool HoldingHands => PreviewHandOpen && ShiftFree && HoldHands();

        bool HoldHands()
        {
#if FESTIVAL_PROBE
            if(testHoldHands.HasValue) return testHoldHands.Value;
#endif
            return Input.GetKey(KeyCode.LeftShift);
        }

        // The local presentation journal keeps every contact already received.
        // Never reveal the newly rolled card during the flight to its target.
        Impact LastCard(int seat,HitBeat beat)
        {
            for(int i=turnJournal.Count-1;i>=0;i--) {
                var h=turnJournal[i];
                if(h==null || h.From!=seat || h.Drawn<=0 || h.Drawn>C.SuitBase && !NightRecipe.Is(h.Drawn-1)) continue;
                if(beat.Hit!=null && !beat.Landed && h.At>=beat.Hit.At) continue;
                return h;
            }
            return null;
        }

        static string DrawRate(int size) => size==1?"100%":size==2?"50%":"1/3";
        // Stamp the item beside its owner. A follow-up may be intercepted or
        // have no damage at all, so this stamp is separate from HP accounting.
        void HandPin(Impact card,float x,HitBeat beat,bool live)
        {
            int code=card.Drawn-1;
            float age=Mathf.Max(0,Present-card.At-HitBeat.Flight);
            float pop=feedback==0 || age>8?0:Hop(age/8);
            float size=(live?38:31)+pop*5;
            float cx=x+72,cy=873-pop*4;
            ui.Oval(cx,cy,size+7,size+7,Ink);
            ui.Oval(cx,cy,size+2,size+2,Tints[PartImpact.Family(code)]);
            ui.Item(code,cx,cy,size,1,-9+pop*17);
        }

        int PreviewSeat(bool held) => hoveredHand>=0?hoveredHand:held?me:-1;

        // Draw odds apply to cards. Tape odds apply only after the skill
        // qualifies. The two rolls never share a label or a denominator.
        static readonly string[,] attachmentOdds=AttachmentOdds();
        static string[,] AttachmentOdds()
        {
            var labels=new string[T.Count,3];
            for(int recipe=0;recipe<T.Count;recipe++)
                for(int result=0;result<=T.Jackpot;result++)
                    if(T.Weight(recipe,result)>0)
                        labels[recipe,result]=T.Results[result]+" "+T.Rate(recipe,result);
            return labels;
        }

        static string TapeDirection(int recipe) => recipe/4==2?"첫 타 강화":T.Actions[recipe/4];

        void AttachmentStrip(int recipe,int slot,float x,float w,bool shared)
        {
            int count=attachmentOdds[recipe,T.Jackpot]==null?2:3;
            ui.Box(x+14,447,w-18,76,Indigo,6);
            ui.TapeIcon(T.Holds,x+40,467,39);
            if(shared) ui.Words("두 스킬 중 먼저 나온 한 장만",x+w-360,448,337,37,20,Sun,Right);
            ui.Words(T.Names[recipe]+"   ·   찰싹이면 "+TapeDirection(recipe),
                x+63,448,w-(shared?440:75),37,20,Milk,Left);
#if FESTIVAL_PROBE
            handTapeRows++;
            handTapeTitle[slot]=ui.LastDropText;
#endif
            float stride=(w-26)/count;
            for(int i=0;i<count;i++) {
                float dx=x+18+stride*i;
                ui.Box(dx,485,stride-4,33,Ink,4);
                ui.Words(attachmentOdds[recipe,i],dx+1,484,stride-6,34,19,TapeColor(i));
#if FESTIVAL_PROBE
                handTapeRates[slot,i]=ui.LastDropText;
#endif
            }
        }

        // Describe the ingredients that actually produced this card. A skill
        // used earlier this round can still be part of a secret recipe.
        readonly int[] originKeys=new int[3];
        readonly string[] originLines=new string[3];
        string CardOrigin(int column,NightKit kit,int slot,int code,int family)
        {
            bool combo=code>=C.FormBase;
            int a=combo?kit.Items[NightRecipe.Is(code)?2:1]:slot;
            int b=combo?kit.Items[slot]:family;
            int key=(combo?1<<16:0)|(a<<8)|b;
            if(originKeys[column]!=key || originLines[column]==null) {
                originKeys[column]=key;
                originLines[column]=combo?C.Label(a)+" + "+C.Label(b):
                    C.SlotName[slot]+"   /   "+C.Family[family];
            }
            return originLines[column];
        }

        // The counter remembers its owner's injuries, including self-hits.
        // This is a snapshot of the turn so far, never a promised target.
        void HandRecord(HandHistory history,int owner,float x,float y,float width)
        {
            int cells=history.Known+(history.Missing>0?1:0);
            ui.Words("최근 피격",x,y,111,40,20,Sun,Left);
            float step=(width-113)/Mathf.Max(cells,1);
            for(int i=0;i<Mathf.Max(1,cells);i++) {
                float start=x+111+i*step;
                ui.Box(start,y+2,step-5,37,Indigo,5);
                string label;
                var hit=history.At(i);
                if(hit==null) {
                    label=history.Missing>0?"이전 "+history.Missing+"건 미상":"아직 안 맞음";
                    ui.Words(label,start+2,y,step-10,40,20,Milk);
                } else {
                    int from=hit.From;
                    bool foe=from<0;
                    string who=foe?"적":from==owner?"본인":from==me?"나":smallName[from];
                    if(who.Length>(cells>1?3:5)) who=(from+1)+"P";
                    label=who+"  "+hit.Delta;
                    if(!foe) ui.Portrait(false,game.Players[from].Hero,start+4,y+3,34,false);
                    float inset=foe?6:38;
                    ui.Words(label,start+inset,y,step-inset-10,40,21,foe?Coral:Milk);
                }
#if FESTIVAL_PROBE
                recordLabels[i]=ui.LastDropText;
#endif
            }
        }

        void HandPopup(HitBeat beat,bool held)
        {
#if FESTIVAL_PROBE
            shownHand=-1;
            recordDepth=0;
            System.Array.Clear(recordLabels,0,recordLabels.Length);
            shownTapeMask=handTapeRows=0;
#endif
            if(!PreviewHandOpen) return;
            int seat=PreviewSeat(held);
            if(seat<0 || seat>=game.Count) return;
            var k=Trip.Kits[seat];
            int mask=k.Cards(Trip.Boss),count=C.Bits(mask);
            bool ultimate=(mask&1024)!=0;
            const int skills=(1<<2)|(1<<3);
            bool tape=(mask&skills)!=0 && HasTape && T.Available(k,Trip.Leg);
            bool shared=tape && (mask&skills)==skills && T.Recipe(k,2)==T.Recipe(k,3);
#if FESTIVAL_PROBE
            shownHand=seat; shownMask=mask;
#endif
            float stride=count==1?824:count==2?557:476;
            float span=stride*count;
            float left=(1600-span)*.5f;
            var last=LastCard(seat,beat);
            string lastLabel=last==null || !showHands?"":last.Tape>0?
                "직전 개조   "+T.Names[T.Id(last.Tape)]:"직전 발동   "+C.Label(last.Drawn-1);
            ui.NextGroup();
            float top=tape?196:212, foot=tape?536:520;
            ui.Box(left-14,top,span+28,foot-top+50,Ink,11,.98f);
            ui.Box(left-3,top+10,9,45,Colors[game.Players[seat].Hero],3);
            ui.Words((seat==me?"나  ·  ":"")+NameOf(seat),left+21,top+8,223,47,26,Sun,Left);
            ui.Words(ultimate?"보스 첫 일반 행동":count==1?"다음 일반 행동   /   마지막 한 장":"다음 일반 행동   /   "+count+"장 중 한 장",left+270,top+8,span-536,47,24,White);
            ui.Words(lastLabel,left+span-263,top+8,244,47,20,Aqua,Right);
#if FESTIVAL_PROBE
            lastHandCaption=ui.LastDropText;
#endif
            int col=0,depth=0;
            for(int slot=1;slot<=10;slot++) if((mask&(1<<slot))!=0) {
                float x=left+stride*col++,w=stride-10;
                int code=k.CardCode(slot,Trip.Recipes),family=PartImpact.Family(code);
                depth=Mathf.Max(depth,HandHistory.Depth(code));
                bool form=code>=C.FormBase;
                int recipe=tape?T.Recipe(k,slot):-1;
                float y=top+64;
                ui.Box(x+5,y,w,foot-y-7,Milk,8);
                ui.Box(x+5,y,w,7,Tints[family],2);
                float cy=y+(tape?45:66),diameter=tape?69:94;
                float cx=x+60;
                ui.Oval(cx,cy,diameter,diameter,Ink);
                ui.Oval(cx,cy,diameter-9,diameter-9,Tints[family]);
                ui.Item(code,cx,cy,diameter-1,1,-6);
                float title=y+(tape?6:16),rule=y+(tape?85:122);
                if(form) {
                    float tag=cy+(tape?12:22);
                    ui.Box(cx-48,tag,96,26,Indigo,4);
                    ui.Words(NightRecipe.Is(code)?"비밀 메뉴":slot==2?"스킬 1 변형":"스킬 2 변형",cx-46,tag-2,92,30,18,Sun);
#if FESTIVAL_PROBE
                    handKinds[col-1]=ui.LastDropText;
#endif
                }
                ui.Words(C.Label(code),x+118,title,w-218,tape?43:54,tape?27:30,Ink,Left);
#if FESTIVAL_PROBE
                handTitles[col-1]=ui.LastDropText;
#endif
                ui.Box(x+w-91,title+(tape?3:8),78,38,form?Sun:Indigo,7);
                ui.Words(DrawRate(count),x+w-88,title+(tape?2:7),72,40,21,form?Ink:Milk);
#if FESTIVAL_PROBE
                handDrawRate[col-1]=ui.LastDropText;
#endif
                ui.Words(CardOrigin(col-1,k,slot,code,family),x+119,title+(tape?41:56),w-133,
                    tape?35:43,20,Indigo,Left);
#if FESTIVAL_PROBE
                handSources[col-1]=ui.LastDropText;
#endif
                ui.Box(x+119,rule,w-135,2,Indigo);
                ui.Words(C.Info(code),x+27,rule+6,w-45,recipe>=0?92:tape?165:101,21,Indigo,Left);
#if FESTIVAL_PROBE
                shownCards[col-1]=code;
                shownDetails[col-1]=ui.LastDropText;
#endif
                if(recipe>=0) {
                    // The same part can be attached to either skill. Join the
                    // two cards once the second background has been drawn.
                    if(!shared || slot==3)
                        AttachmentStrip(recipe,slot,shared?x-stride:x,shared?w+stride:w,shared);
#if FESTIVAL_PROBE
                    shownTapeMask|=1<<slot;
#endif
                }
            }
            string note=ultimate?"궁극기는 한 번만. 두 배 공격은 일반 패에서 뽑아.":
                count==1?"마지막 장을 쓰고 나면 다시 섞어.":"한 번 쓴 패는 다른 패를 다 쓸 때까지 안 나와.";
            bool transfer=!ultimate && Trip.CanTransfer(seat);
            if(tape) note="테이프 개조   ·   보통 표의 첫 개인 스킬에 구간당 한 번";
            if(transfer) note=(tape?(count==1?"테이프 1회":"첫 보통 스킬에 테이프 1회")+"   ·   ":"")+"환승   /   "+TramOrder(k);
            var history=new HandHistory(game,seat,depth,handRecall);
            int cells=history.Known+(history.Missing>0?1:0);
            float width=depth==0?289:cells==3?526:cells==2?420:306;
            if(cells==3) note="궁극기 1회  ·  두 배면 일반 패";
            ui.Words(note,left+16,foot,span-width-32,41,19,transfer?Sun:White,Left);
#if FESTIVAL_PROBE
            handHint=ui.LastDropText;
            recordDepth=depth;
#endif
            if(depth>0) HandRecord(history,seat,left+span-14-width,foot,width);
            else ui.Words("초상화 클릭   /   직원증",left+span-286,foot-1,269,42,19,Aqua,Right);
        }
    }
}
