using UnityEngine;
using C=Sillyeok.NightCatalog;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int hoveredHand=-1;
        bool ShiftFree => keys.Owner(KeyCode.LeftShift)<0;
        bool PreviewHandOpen => OnNight && game.Picking && !menu && !turnGuide && !ReadingNight &&
            !ComicOpen && !turnJournal.Pinned && sample==null && !ShowingHistory;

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
        static int CardFamily(int code) => NightRecipe.Is(code)?(code-NightRecipe.Start)/3:code>=C.FormBase?(code-C.FormBase)/2:code/C.PerFamily;
        string PocketLine(NightKit k)
        {
            if(k.Ultimate(Trip.Boss)) return "다음   궁극기";
            int count=C.Bits(k.Hand);
            if(count!=1) return "손패 "+count+"장   ·   각 "+DrawRate(count);
            return "다음   "+C.Label(k.CardCode(k.CanPlay(1)?1:k.CanPlay(2)?2:3,Trip.Recipes));
        }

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
            ui.Oval(cx,cy,size+2,size+2,Tints[CardFamily(code)]);
            ui.Item(code,cx,cy,size,1,-9+pop*17);
        }

        int PreviewSeat(bool held) => hoveredHand>=0?hoveredHand:held?me:-1;

        void HandPopup(HitBeat beat,bool held)
        {
#if FESTIVAL_PROBE
            shownHand=-1;
#endif
            if(!PreviewHandOpen) return;
            int seat=PreviewSeat(held);
            if(seat<0 || seat>=game.Count) return;
            var k=Trip.Kits[seat];
            int mask=k.Cards(Trip.Boss),count=C.Bits(mask);
            bool ultimate=(mask&1024)!=0;
#if FESTIVAL_PROBE
            shownHand=seat; shownMask=mask;
#endif
            float stride=count==1?824:count==2?557:476;
            float span=stride*count;
            float left=(1600-span)*.5f;
            var last=LastCard(seat,beat);
            string history=last==null || !showHands?"":"직전 발동   "+C.Label(last.Drawn-1);
            ui.NextGroup();
            ui.Box(left-14,212,span+28,358,Ink,11,.98f);
            ui.Box(left-3,222,9,45,Colors[game.Players[seat].Hero],3);
            ui.Words((seat==me?"나  ·  ":"")+NameOf(seat),left+21,220,223,47,26,Sun,Left);
            ui.Words(ultimate?"보스 첫 일반 행동":count==1?"다음 일반 행동   /   마지막 한 장":"다음 일반 행동   /   "+count+"장 중 한 장",left+270,220,span-536,47,24,White);
            ui.Words(history,left+span-263,220,244,47,20,Aqua,Right);
            int col=0;
            for(int slot=1;slot<=10;slot++) if((mask&(1<<slot))!=0) {
                float x=left+stride*col++,w=stride-10;
                int code=k.CardCode(slot,Trip.Recipes),family=CardFamily(code);
                bool form=code>=C.FormBase;
                ui.Box(x+5,276,w,237,Milk,8);
                ui.Box(x+5,276,w,7,Tints[family],2);
                ui.Oval(x+76,343,97,97,Ink);
                ui.Oval(x+76,343,87,87,Tints[family]);
                ui.Item(code,x+76,343,96,1,-6);
                ui.Words(NightRecipe.Is(code)?"비밀 메뉴   /   "+C.Family[family]:form?"변형   /   "+C.SlotName[slot]:C.SlotName[slot]+"   /   "+C.Family[family],
                    x+146,293,w-248,40,19,Indigo,Left);
                ui.Box(x+w-91,295,78,38,form?Sun:Indigo,7);
                ui.Words(DrawRate(count),x+w-88,293,72,40,21,form?Ink:Milk);
                ui.Words(C.Label(code),x+144,336,w-157,55,30,Ink,Left);
                ui.Box(x+150,398,w-166,2,Indigo);
                ui.Words(C.Info(code),x+27,405,w-45,101,21,Indigo,Left);
#if FESTIVAL_PROBE
                shownCards[col-1]=code;
                shownDetails[col-1]=ui.LastDropText;
#endif
            }
            string note=ultimate?"궁극기는 한 번만. 두 배 공격은 일반 패에서 뽑아.":
                count==1?"마지막 장을 쓰고 나면 다시 섞어.":"한 번 쓴 패는 다른 패를 다 쓸 때까지 안 나와.";
            bool transfer=!ultimate && Trip.CanTransfer(seat);
            if(transfer) note="환승   /   "+TramOrder(k);
            ui.Words(note,left+16,520,span-321,41,19,transfer?Sun:White,Left);
            ui.Words("초상화 클릭   /   직원증",left+span-286,519,269,42,19,Aqua,Right);
        }
    }
}
