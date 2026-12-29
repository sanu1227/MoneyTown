using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Slot IDs also travel over the wire. Only the reading order changes.
        static readonly int[] GearOrder={1,2,3, 4,5,6, 7,8,9, 0,10,11};

        // The regular draw is public. Never inspect or advance the random bag.
        int OpenCards(NightKit k) => game.Phase==Phase.Draw || game.Picking?k.Cards(Trip.Boss):0;

        string GearNote(NightKit k,int i,int code)
        {
            if(game.Phase==Phase.Result && !Trip.IsRehearsal) {
                if(i==3 && Trip.Recipes && NightRecipe.Id(k)>=0) return (k.Fired&NightRecipe.Flag)!=0?
                    "비밀 메뉴 발동":k.FiredSlot(i)?"기본 스킬 발동":"비밀 메뉴 미발동";
                if(i==k.FormSlot) return (k.Fired&NightKit.FormFlag)!=0?"변형 발동":k.FiredSlot(i)?"기본 스킬 발동":"변형 미발동";
            }
            if(i==3 && Trip.Recipes) {
                if(NightRecipe.Id(k)>=0) return (k.Used&NightRecipe.Flag)==0?"비밀 메뉴 대기":"비밀 메뉴 사용";
                if(Trip.Transfers && NightTransfer.Paired(k)) {
                    var note=Trip.Transfer(nightSeat);
                    if(note.Seen && Present>=note.At+HitBeat.Flight) return "환승  "+NightTransfer.Names[note.Result];
                    return k.Hand==2?"환승  무기만 남음":"환승 대기";
                }
            }
            if(i==k.FormSlot && (k.Used&NightKit.FormFlag)==0) return "첫 발동에 변형";
            if(HasTape && (i==2 || i==3) && NightTape.Available(k,Trip.Leg)) return "개조 대기";
            if(i==11 && Trip.Ribbons) return RibbonLanded(Trip.Tie(nightSeat))?"리본 발동":NightRibbon.Color[NightRibbon.Id(k)%4]+" 리본";
            if(i>=7 && i<=9) {
                if(k.Suit==code/C.PerFamily) return C.Family[k.Suit]+"  "+k.Pieces+"세트";
                if(BonusPiece(k,i)) return "사은품 후보";
                if(HasMix && NightMix.Code(k)>=0) return "짝짝이";
            }
            if(i==10 && k.Ultimate(Trip.Boss) && game.Phase!=Phase.Result) return "일반 행동 우선";
            if(i==10 && !Trip.Boss && game.Phase!=Phase.Result) return "보스전 전용";
            if(i==0) return C.Family[k.Main]+" 계열";
            if((i>=1 && i<=3) && !k.CanPlay(i) && game.Phase!=Phase.Result) return "사용한 패";
            return "";
        }

        bool BonusPiece(NightKit kit,int slot) => slot>=7 && slot<=9 && Trip.Bonuses &&
            NightBonus.Id(kit)>=0 && kit.Items[slot]/C.PerFamily!=kit.Suit;

        void GearTick(float x,float y)
        {
            ui.Oval(x,y,30,30,DeepSea);
            ui.Line(new Vector2(x-8,y-1),new Vector2(x-2,y+6),4,White);
            ui.Line(new Vector2(x-3,y+6),new Vector2(x+8,y-6),4,White);
        }

        string FirstDrawRule(NightKit k,int slot,int flag)
        {
            if((k.Used&flag)!=0) return "사용 완료   ·   다음은 기본 스킬";
            int mask=OpenCards(k);
            return (mask&(1<<slot))!=0?"다음 일반 행동   "+DrawStatus(C.Bits(mask)):"전투마다 첫 발동";
        }

        void FormDetails(NightKit k)
        {
            int f=k.Form;
            string rule=FirstDrawRule(k,k.FormSlot,NightKit.FormFlag);
            int code=C.FormBase+f;
            ItemIcon(code,1060,652,85);
            ui.Words("변형   /   "+rule,1122,607,387,37,19,DeepSea,Left);
            ui.Words(C.Form[f],1122,643,387,53,27,Berry,Left);
            ui.Words(C.Label(k.Items[1])+"  +  "+C.Label(k.Items[k.FormSlot]),1015,696,490,40,20,Ink,Left);
            ui.Words(C.FormEffect[f],1015,738,490,89,21,Indigo,Left);
#if FESTIVAL_PROBE
            gearDescription=ui.LastDropText;
#endif
        }

        static Vector2 GearCorner(int pos) => new Vector2(47+pos%3*304,292+pos/3*122);

        void GearCell(NightKit k,int pos,int mask)
        {
            int i=GearOrder[pos],code=k.Items[i];
            var corner=GearCorner(pos);
            float x=corner.x,y=corner.y;
            bool chosen=nightSlot==i,hot=Area("nightSlot"+i,x,y,293,112);
            bool empty=code<0,active=chosen || hot;
            bool next=(mask&(1<<i))!=0;
            int paper=chosen?Sun:hot?Aqua:empty?0x202047:next?0xd5fff5:Milk;
            int color=empty && !active?Slate:Ink;
            ui.Box(x,y,293,112,paper,7);
            if(empty) {
                // Repeated ? marks used to compete with every unlocked item.
                ui.Words(C.SlotName[i],x+19,y+27,93,58,22,color,Left);
                ui.Words(Arrival(C.RewardAt(i)),x+111,y+27,162,58,21,active?Indigo:Slate,Right);
                return;
            }
            // The odds badge describes the card that can actually be drawn.
            // Leave the owned part and its acquisition odds on the right.
            int card=next?k.CardCode(i,Trip.Recipes):code;
            bool changed=card!=code,menuCard=NightRecipe.Is(card);
            int family=PartImpact.Family(card);
            ui.Box(x+8,y+4,75,6,Tints[family]);
            ItemIcon(card,x+52,y+56,77);
            if(!changed && HasTape && (i==2 || i==3) && NightTape.Available(k,Trip.Leg))
                ui.TapeIcon(0,x+69,y+87,43);
            if(i==11 && Trip.Ribbons) Bow(NightRibbon.Id(k),x+75,y+83,41);
            if(!changed && i==3 && Trip.Transfers && NightTransfer.Paired(k)) {
                var a=Trip.Transfer(nightSeat);
                if(a.Seen && Present>=a.At+HitBeat.Flight) ui.Tram(a.Result,x+68,y+82,54);
            }
            // Once the draw is over, the ticks already mark what fired.
            // Leave a single explanation on the selected piece.
            string note=changed?"기본  "+C.Label(code):
                !chosen && game.Phase==Phase.Result?"":GearNote(k,i,code);
            bool fired=game.Phase==Phase.Result && !Trip.IsRehearsal?Sillyeok.GearReceipt.Played(k,i)>=0:
                changed?(k.Fired&(menuCard?NightRecipe.Flag:NightKit.FormFlag))!=0:k.FiredSlot(i);
            string title=changed?(menuCard?"비밀 메뉴":"변형 스킬"):C.SlotName[i];
            ui.Words(title,x+100,y+7,next?82:138,30,21,DeepSea,Left);
            if(next) {
                ui.Box(x+184,y+6,96,32,Ink,4);
                ui.Words(DrawStatus(C.Bits(mask)),x+185,y+4,94,35,21,Aqua);
#if FESTIVAL_PROBE
                gearOdds[i]=ui.LastDropText;
#endif
            }
            if(fired) {
                if(next) GearTick(x+22,y+91);
                else GearTick(x+263,y+21);
            }
            ui.Words(C.Label(card),x+99,y+35,182,note!=""?42:62,26,Ink,Left);
#if FESTIVAL_PROBE
            gearNames[i]=ui.LastDropText;
#endif
            if(note!="") ui.Words(note,x+100,y+75,182,30,20,Indigo,Left);
#if FESTIVAL_PROBE
            gearBases[i]=changed?ui.LastDropText:null;
#endif
        }

        // Match the ingredient cards to the divider in the open detail.
        // Keep the draw odds, check mark and item name visible.
        void GearLink(float x,float y)
        {
            ui.Oval(x-9,y+2,17,17,Sun,4);
            ui.Oval(x+9,y-2,17,17,Sun,4);
            ui.Line(new Vector2(x-8,y+2),new Vector2(x+8,y-2),4,Sun);
        }

        void GearIngredients(NightKit k,int parts)
        {
#if FESTIVAL_PROBE
            gearLinks=0; gearLinkedNames=null;
#endif
            if(parts==0) return;
            for(int i=0;i<C.Slots;i++) if(k.Items[i]<0) parts&=~(1<<i);
            int count=C.Bits(parts);
            if(count<2) return;

            string names=null;
            for(int pos=0;pos<GearOrder.Length;pos++) {
                int slot=GearOrder[pos];
                if((parts&(1<<slot))==0) continue;
                names=names==null?C.SlotName[slot]:names+" + "+C.SlotName[slot];
                var pin=GearCorner(pos)+new Vector2(69,7);
                ui.Box(pin.x-25,pin.y-14,50,28,Ink,4);
                GearLink(pin.x,pin.y);
            }

            float w=count==2?232:316, left=1259-w/2;
            ui.Box(left,574,w,29,Ink,5);
            GearLink(left+30,589);
            ui.Words(names,left+51,571,w-62,36,20,Milk);
#if FESTIVAL_PROBE
            gearLinks=parts; gearLinkedNames=ui.LastDropText;
#endif
        }

        void InspectGear()
        {
            InspectSeats();
            var k=Trip.Kits[nightSeat];
            int mask=OpenCards(k);
#if FESTIVAL_PROBE
            System.Array.Clear(gearOdds,0,gearOdds.Length);
            System.Array.Clear(gearNames,0,gearNames.Length);
            System.Array.Clear(gearBases,0,gearBases.Length);
#endif
            for(int pos=0;pos<GearOrder.Length;pos++) GearCell(k,pos,mask);
            bool done=game.Phase==Phase.Result;
            ui.Box(47,784,899,68,Ink,7);
            if(mask!=0 && nightSlot!=0) {
                bool opener=(mask&1024)!=0;
                ui.Box(59,792,196,52,Aqua,6);
                ui.Words("다음 일반 행동",60,792,194,50,22,Ink);
                ui.Words(opener?"궁극기 먼저! 두 배 공격은 일반 패를 뽑아.":
                    C.Bits(mask)==1?"마지막 한 장 확정! 쓰고 나면 다시 섞어.":
                    "남은 "+C.Bits(mask)+"장 중 무작위로 1장. 다 쓰면 다시 섞어.",268,787,467,61,22,White,Left);
            } else {
                ui.Words(done?"최종 장비":"장비 계열 확률",67,789,195,57,23,Sun,Left);
                string info=done?"장비를 눌러 효과와 확률을 확인해 봐.":
                    C.Family[k.Main]+" 50%    "+C.Family[k.Support]+" 30%    나머지 20%";
                if(done && !Trip.IsRehearsal) {
                    var r=new GearReceipt(Trip,nightSeat);
                    if(r.Slot==nightSlot && r.Slot>=0)
                        info=C.Label(r.Item)+"   ·   "+(r.HasHit?ScoreLabel(r.Column)+" "+r.Amount:"이번 원정에서 발동");
                }
                ui.Words(info,268,789,465,57,22,White,Left);
            }
            GearTick(761,817);
            ui.Words("발동한 장비",790,789,143,57,20,Milk,Left);
            GearIngredients(k,InspectPart(k));
        }
    }
}
