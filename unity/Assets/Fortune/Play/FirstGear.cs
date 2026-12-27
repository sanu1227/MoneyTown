using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Only a scored expedition starts with this exact two-card hand.
        // The ordinary street and boss rehearsals keep their own controls.
        bool OpeningHand => game?.Night!=null && game.Phase==Phase.Draw && game.Turn!=null &&
            Trip.Key==0 && !Trip.IsRehearsal;
        bool teamGear;
        int gearSeat;
        bool OwnGear => OpeningHand && !teamGear && !nightMore && !comparing;

        void SwitchGear()
        {
            if(!OpeningHand || nightMore || comparing || ReadingNight) return;
            teamGear=!teamGear;
            gearSeat=me;
            buffered=focus=0;
            ClearChoices(options);
        }

        // Explain the two visible cards. Even in a live room this reads
        // only the public family weights, never a future reward.
        static string OpeningLink(NightKit k,int slot,bool recipes,out string order)
        {
            order="한 장씩 자동 발동, 다음엔 남은 한 장";
            if(slot==0) return "기질   "+C.Part[k.Items[0]]+"      ·      주력   "+C.Family[k.Main];
            if(k.FormSlot==2) {
                string original=C.Part[k.Items[2]];
                order="매 경기 첫 발동 뒤엔   "+original;
                return C.Part[k.Items[1]]+" + "+original+"  →  "+C.Form[k.Form];
            }
            if(slot==2 && recipes) {
                int family=k.Items[2]/C.PerFamily;
                return "비밀 메뉴 "+Pct(k.Weight(family),NightOutlook.Tickets)+"   ·   두 번째 스킬도 "+C.Family[family]+"일 때";
            }
            int other=C.Partners[k.Weapon];
            return "스킬 변형 "+Pct(new NightOutlook(k).Form,NightOutlook.Tickets)+
                "   ·   두 번째 스킬이 "+C.Family[k.Weapon]+" 또는 "+C.Family[other]+"일 때";
        }

        void FirstGear()
        {
            int count=game.Count;
            float step=292f/count;
            for(int i=0;i<count;i++) {
                int seat=PreviewSeat(i);
                if(Area("nightSeat"+seat,1223,442+i*step,331,step-4)) gearSeat=seat;
            }
            if((uint)gearSeat>=count) gearSeat=me;
            var k=Trip.Kits[gearSeat];
            ui.Box(443,376,857,59,Ink,6,.94f);
            ui.Box(451,385,9,41,Colors[game.Players[gearSeat].Hero]);
            ui.Words(gearSeat==me?"내 장비":NameOf(gearSeat)+"의 장비",475,376,323,58,29,Sun,Left);
#if FESTIVAL_PROBE
            firstKitOwner=ui.LastDropText;
#endif
            Button("nightTeamGear","V   모두 보기",1317,380,228,49,Indigo,22);

            int slot=GearOption(k,1,443)?1:0;
            if(GearOption(k,2,829)) slot=2;
            bool detail=slot!=0;
            string pairing=OpeningLink(k,slot,Trip.Recipes,out string order);
            ui.Words(order,795,377,483,56,24,Milk,Right);
#if FESTIVAL_PROBE
            firstKitOrder=ui.LastDropText;
#endif
            for(int i=0;i<count;i++) {
                int seat=PreviewSeat(i),hero=game.Players[seat].Hero;
                bool active=seat==gearSeat,ready=network && Readers.Ready(seat);
                bool away=network && !room.Seats[seat].Online;
                float y=442+step*i,h=step-4,cy=y+h*.5f;
                ui.Box(1223,y,331,h,active?Sun:Ink,7,.98f);
                float face=Mathf.Min(h-8,100);
                ui.Box(1231,cy-face*.5f,face,face,Colors[hero],4);
                ui.Portrait(true,hero,1231,cy-face*.5f,face,hero==3);
                float left=1242+face;
                ui.Words((seat==me?"나  ·  ":"")+NameOf(seat),left,cy-27,1531-left-(away||ready?56:22),54,24,
                    active?Ink:Milk,Left);
                if(away) ui.Words("비움",1472,cy-24,69,48,20,active?Ink:Slate);
                else if(ready) CheckMark(1517,cy,32,active?Ink:Aqua);
                else ui.Words("›",1506,cy-28,36,54,30,active?Ink:Slate);
            }
            bool study=Area("nightGearOdds",444,739,759,43);
            ui.Box(444,739,759,43,study?Sun:Ink,6,.96f);
            string weights=study?"다음 특성    "+C.Family[k.Main]+" "+FamilyOdds(k.Weight(k.Main))+
                "    "+C.Family[k.Support]+" "+FamilyOdds(k.Weight(k.Support))+
                "    기타 "+FamilyOdds(70-k.Weight(k.Main)-k.Weight(k.Support)):pairing;
            ui.Words(weights,462,739,547,42,22,study?Ink:detail?Sun:Milk,Left);
#if FESTIVAL_PROBE
            firstKitWeight=ui.LastDropText;
#endif
            ui.Words("조합 확률   ›",1012,739,166,42,22,study?Ink:Aqua,Right);
            string hint=detail?(focusMouse?"클릭   직원증 열기":"Enter   직원증 열기"):"장비를 가리키면 전체 설명";
            ui.Words(hint,1217,742,332,38,21,detail?Sun:Milk,Right,2);
        }

        bool GearOption(NightKit kit,int slot,float x)
        {
            int code=kit.CardCode(slot,Trip.Recipes);
            bool form=code>=C.FormBase;
            int family=PartImpact.Family(code);
            int color=Tints[family];
            bool hot=Area(slot==1?"nightGearWeapon":"nightGearSkill",x,442,375,288);
            Paper(x,442,375,288,hot?Sun:Milk,8);
            ui.Box(x+10,451,355,51,Ink,7);
            ui.Words(slot==1?"무기":form?"변형 스킬":"스킬",x+24,451,154,49,26,form?Sun:Milk,Left);
            ui.Words("먼저",x+198,452,60,48,21,Milk,Right);
            ui.Words("50%",x+246,450,100,50,31,Aqua,Right);
            ui.Box(x+12,508,351,82,color,6,.21f);
            float hop=feedback==0?0:Hop((game.Age-slot*2)/13f);
            ItemIcon(code,x+56,548-3*hop,76+4*hop,false,-4-5*hop);
            ui.Words(C.Label(code),x+103,508,250,80,29,Ink,Left);
#if FESTIVAL_PROBE
            firstKitNames[slot-1]=ui.LastDropText;
#endif
            var tip=GearTip.For(code);
            if(hot || tip.First==null) {
                ui.Words(C.Info(code),x+22,592,331,127,24,Ink,Left);
#if FESTIVAL_PROBE
                firstKitEffects[slot-1]=ui.LastDropText;
                firstKitNext[slot-1]=null;
#endif
            } else {
                ui.Words(tip.First,x+22,602,331,52,27,Ink,Left);
#if FESTIVAL_PROBE
                firstKitEffects[slot-1]=ui.LastDropText;
#endif
                ui.Words(tip.Second,x+22,653,331,49,25,Indigo,Left);
#if FESTIVAL_PROBE
                firstKitNext[slot-1]=ui.LastDropText;
#endif
            }
            return hot;
        }

        void InspectGear(int slot)
        {
            // A friend may still be highlighted on the detailed page. The
            // folded forecast always shows this client's own two items.
            int seat=ShortPreview?me:gearSeat;
            if(!OwnGear || ReadingNight || (uint)seat>=game.Count) return;
            NightSheet(true);
            SeatInSheet(seat);
            if(slot==0) nightTab=3;
            else nightSlot=slot;
        }
    }
}
