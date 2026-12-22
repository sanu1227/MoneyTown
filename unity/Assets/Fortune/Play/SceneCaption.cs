using System;
using C=Sillyeok.NightCatalog;
using S=Sillyeok.TurnSample;

namespace Sillyeok
{
    // Look up the same words the player sees on each reel. No replay,
    // preparation round, collection check or random draw is needed to search.
    internal readonly struct SceneCaption
    {
        internal static readonly string[] SpecialOrders={
            "적이 맞았다", "내가 맞았다",
            "세 번 같은 면", "뒷면 둘",
            "적에게 약값 청구", "팀에게 약값 청구"
        };
        internal static readonly string[] BandPairs={
            "배달 완료","옆집 배달","빈 배터리","급속 충전","대신 막기","3만 막음",
            "셀프 연장","동반 야근","택배 도착","체력 1","축하합니다","진짜 생일"
        };
        internal static readonly string[] BroadcastPairs={
            "마지막 출근","인수인계","비밀 채팅","스피커폰","오발 주의","배송 완료",
            "구조 성공","VIP 손님","전석 매진","피날레","만기 해지","잔액 부족"
        };
        internal static readonly string[] ClausePairs={
            "선 퇴근","단체 도장","첫 반장","대타 투입","정산 성공","환불 폭탄",
            "진료 완료","오진","복사 성공","급지 오류","산 증인","전원 무죄"
        };
        internal static readonly string[] TramCases={
            "첫 스킬 한 번 더","둘째 스킬 한 번 더","첫째, 둘째 순서로 발동",
            "다른 직원이 스킬 사용","적에게 기본 피해 40","나에게 기본 피해 40"
        };

        internal readonly string Title,Line,Words;
        internal readonly int Icon;
        SceneCaption(string title,string line,string words="",int icon=-1)
        {
            Title=title; Line=line; Words=words; Icon=icon;
        }

        internal static SceneCaption At(int index)
        {
            var reel=SceneRack.At(index);
            int n=index-SceneRack.Get(reel).Start;
            int id,face,code,zone;
            string name,line;
            switch(reel) {
                case Reel.Rare:
                    return new SceneCaption(TurnTable.Names[n+1],TurnTable.Rules[n+1],
                        TurnTable.Categories[1+n/4]+" "+BlackTicket.Number(n+1)+" 0.5%");
                case Reel.Rides:
                    zone=n/2;
                    return new SceneCaption(TurnTable.Rides[zone],(n%2==0?"우리 편":"상대 편")+" · "+TurnTable.RideRules[zone/5*2+n%2],
                        "10% "+C.Zone[zone]);
                case Reel.Black:
                    code=BlackTicket.First+n;
                    return new SceneCaption(BlackTicket.Names[n],BlackTicket.Rules[n],
                        BlackTicket.Number(code)+" "+BlackTicket.Rate(code));
                case Reel.Gold:
                    return new SceneCaption(GoldTicket.Names[n],GoldTicket.Rules[n],GoldTicket.Number(GoldTicket.First+n));
                case Reel.Stunts:
                    return new SceneCaption(NightStunt.Names[n],NightStunt.Props[n/4]+" · "+NightStunt.Effect(n),
                        NightStunt.Lines[n]+" "+NightStunt.Rate(n));
                case Reel.Mix:
                    return new SceneCaption(NightMix.Names[n/4],NightMix.Soles[n%4]+" · "+NightMix.Coats[n/4%4],
                        NightMix.Targets[n/16]+" "+NightMix.Boots[n%4]+" 머리 작업복 신발");
                case Reel.Signals:
                    return new SceneCaption(SignalTicket.Names[n/2],BroadcastPairs[n],
                        SignalTicket.Number(SignalTicket.First+n/2)+" "+SignalTicket.Rules[n/2]);
                case Reel.Parcels:
                    return new SceneCaption(NightCarry.Names[n],C.Zone[n]+"에서 출발 · "+NightCarry.Burst[n/5],
                        "특급 개봉 "+NightCarry.Bonus[n/5]);
                case Reel.Roads:
                    zone=n/3;
                    id=NightRoad.Effect(zone,n%3);
                    return new SceneCaption(NightRoad.Vehicles[zone],(n%3+1)+"길 · "+(n%3==0?"안전판":NightRoad.Reactions[id]),
                        C.Zone[zone]+" "+NightRoad.Rules[id]);
                case Reel.Clauses:
                    return new SceneCaption(ClauseTicket.Names[n/2],ClausePairs[n],
                        ClauseTicket.Number(ClauseTicket.First+n/2)+" "+ClauseTicket.Rules[n/2]);
                case Reel.Bands:
                    id=S.BandLevel(n);
                    name=n>=10?"꽃가루와 케이크":n>=8?"시한폭탄":NightBand.Jobs[id];
                    return new SceneCaption(name,Shift.Names[id]+" · "+BandPairs[n],NightBand.Jobs[id]);
                case Reel.Tape:
                    id=TapeRecipe(n);
                    face=n-NightTape.Clip(id,0);
                    return new SceneCaption(NightTape.Names[id],
                        NightTape.Results[face]+" · "+NightTape.Actions[id/4],
                        "테이프 "+NightTape.Parts[id%4]+" "+NightWork.Dept[id/4],face);
                case Reel.Visitors:
                    code=VisitorTicket.First+n;
                    return new SceneCaption(VisitorTicket.Names[n],VisitorTicket.Visitors[VisitorTicket.Guest(code)],
                        VisitorTicket.Rules[n]+" "+VisitorTicket.Number(code)+" "+VisitorTicket.Rate(code));
                case Reel.Habits:
                    return new SceneCaption(NightHabit.Names[n],NightHabit.First[n/4]+" · "+NightHabit.Replies[n%4],
                        NightWork.Dept[n%4]+" "+NightHabit.Impressions[n/4]);
                case Reel.Recipes:
                    id=S.Dish(n);
                    name=C.Part[NightRecipe.First(id)]+" + "+C.Part[NightRecipe.Second(id)];
                    line=n<NightRecipe.Count?name:"특별 주문 · "+SpecialOrders[n-NightRecipe.Count];
                    return new SceneCaption(NightRecipe.Names[id],line,C.Family[id/3]+" "+name+" "+NightRecipe.Details[id],
                        NightRecipe.Start+id);
                case Reel.Masks:
                    code=MaskTicket.First+n;
                    return new SceneCaption(MaskTicket.Name(code),MaskTicket.Rule(code),
                        MaskTicket.Number(code)+" "+MaskTicket.Tag(MaskTicket.Suit(code)),MaskTicket.Boss(MaskTicket.Suit(code)));
                case Reel.Ribbons:
                    id=S.RibbonId(n); face=S.RibbonResult(n);
                    name=NightRibbon.Names[id];
                    line=NightRibbon.Color[id%4]+" 리본 · "+C.Part[id/4*C.PerFamily+12];
                    return new SceneCaption(n<NightRibbon.Count?name:NightRibbon.Events[face],
                        n<NightRibbon.Count?line:"같은 팔찌 · "+name,
                        line+" "+NightRibbon.Rule[id%4]+" "+NightRibbon.Events[face]+" "+NightRibbon.Rates[face]);
                case Reel.Transfers:
                    return new SceneCaption(NightTransfer.Names[n],TramCases[n],"막차 "+NightTransfer.Rates[n],n);
                case Reel.Tandems:
                    id=S.ScenePair(n); face=S.SceneEffect(n);
                    return new SceneCaption(NightTandem.Names[id],Roster.Names[S.SceneMate(n)]+" 합류 · "+NightTandem.Outcomes[face],
                        NightTandem.Targets[id/4]+" "+NightTandem.Effects[id%4]+" "+NightTandem.Rate(face),id);
                case Reel.Bonuses:
                    id=S.BonusItem(n); face=S.BonusOutcome(n);
                    return new SceneCaption(NightBonus.Label(id),NightBonus.Places[NightBonus.Place(id)]+" · "+NightBonus.Result(id,face),
                        "2+1 "+NightBonus.Detail(id)+" "+NightBonus.Rate(face),id);
                case Reel.Rescues:
                    id=S.Uniform(n); face=S.Response(n);
                    name=n==20?"오발 재방송":n==21?"적 회복 재방송":NightRescue.Result(id,face);
                    return new SceneCaption(name,Roster.Names[S.Caller(n)]+" 사고 · "+NightRescue.Rule(id,face),
                        NightRescue.Label(id)+" "+NightRescue.Result(id,face)+" "+NightRescue.Rate(face),id);
                case Reel.Cups:
                    return new SceneCaption(NightFizz.Label(n)+" · "+NightFizz.Cups[NightFizz.Cup(n)],
                        NightFizz.Effects[NightFizz.Flavor(n)]+"   ›   "+NightFizz.LidRules[NightFizz.Cup(n)],
                        "리필 "+NightFizz.Lids[NightFizz.Cup(n)]+" "+C.Family[NightFizz.Flavor(n)]+" "+NightFizz.Rate(NightFizz.Lid),n);
                case Reel.Drinks:
                    id=S.OrderId(n); face=S.FlavorRoll(n);
                    name=n==20?"얼음만 한 컵":n==21?"얼음 방어":NightFizz.Outcome(id,face);
                    return new SceneCaption(name,NightFizz.Cups[NightFizz.Cup(id)]+" · "+NightFizz.Rule(id,face),
                        NightFizz.Label(id)+" "+NightFizz.Outcome(id,face)+" "+NightFizz.Rate(face),id);
                case Reel.Tunes:
                    id=S.TuneId(n); face=S.TuneFace(n);
                    name=NightTune.Outcome(id,face)+" · "+NightWork.Dept[NightTune.Dept(id)];
                    line=NightTune.Cap(id)+"  ×  "+Roster.Names[S.TuneMate(n)]+"    /    "+C.Machine[NightTune.Device(id)];
                    return new SceneCaption(name,line,NightTune.Jobs[face]+" "+NightTune.Rule(id,face)+" "+
                        C.Family[NightTune.Head(id)]+" "+NightTune.Rate(id,face),id);
                case Reel.Kicks:
                    id=S.KickId(n); face=S.KickFace(n);
                    name=face==NightKick.Aisle?NightKick.Label(id)+" · "+NightKick.Paths[NightKick.Dept(id)]:
                        NightKick.Outcome(id,face)+" · "+NightKick.Distance[face];
                    line=NightWork.Dept[NightKick.Dept(id)]+"   ·   "+NightKick.Rule(id,face);
                    return new SceneCaption(name,line,NightKick.Label(id)+" "+NightKick.Distance[face]+" "+
                        NightKick.Names[face]+" "+NightKick.Detail(id)+" "+C.Family[NightKick.Shoe(id)]+" "+
                        NightKick.Rate(id,face),id);
                case Reel.Dodges:
                    id=S.CourtId(n); face=S.CourtFace(n);
                    name=face==NightDodge.Return?NightDodge.Label(id)+" · "+NightDodge.Outcome(id,face):
                        face==NightDodge.Bank?NightDodge.Names[face]+" · "+NightDodge.Throws[NightDodge.Coat(id)]:NightDodge.Names[face];
                    line=Roster.Names[S.Thrower(n)]+" → "+Roster.Names[S.Performer(index)]+"   ·   "+
                        NightWork.Dept[NightDodge.Coat(id)]+(NightDodge.Match(id)?" 한 팀":"");
                    return new SceneCaption(name,line,NightDodge.Label(id)+" "+NightDodge.Detail(id)+" "+
                        NightDodge.Rules[face]+" "+NightDodge.Rate(face,NightDodge.Match(id))+" "+C.Family[NightDodge.Ball(id)],id);
                case Reel.Charms:
                    zone=S.Pendant(n); id=S.Clasp(n); face=S.CharmFace(n);
                    name=CharmTitle(n);
                    return new SceneCaption(name,C.Stage[NightCharm.Art(zone)]+" · "+NightCharm.FacesText[face],
                        NightCharm.Names[zone]+" "+C.Family[id]+" "+NightCharm.Engravings[id]+" "+
                        NightCharm.Rules[face]+" "+NightCharm.Rate(S.WonCharm(n),face),zone);
                default: throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        // Rate of the scheduled effect itself. Never present a conditional
        // follow-up as the chance of that entire clip happening in one turn.
        internal string Odds(int index)
        {
            var reel=SceneRack.At(index);
            int n=index-SceneRack.Get(reel).Start;
            switch(reel) {
                case Reel.Rare: return "턴마다   0.5%";
                case Reel.Black: return "턴마다   "+BlackTicket.Rate(BlackTicket.First+n);
                case Reel.Gold: return "턴마다   "+GoldTicket.Rate;
                // These odds belong to each ticket type in a regular
                // expedition. Two posters may show different endings.
                case Reel.Signals: return "정규 원정 턴당   "+SignalTicket.Rate;
                case Reel.Clauses: return "정규 원정 턴당   "+ClauseTicket.Rate;
                case Reel.Visitors: return "턴마다   "+VisitorTicket.Rate(VisitorTicket.First+n);
                case Reel.Masks: return "턴마다   "+MaskTicket.Rates[n%MaskTicket.Fits];
                case Reel.Rides: return "턴마다   10%";
                case Reel.Stunts: return "탑승 한 번에   "+NightStunt.Rate(n);
                case Reel.Recipes:
                    if(n>=48 && n<=49) return "메뉴 발동 시   1/128";
                    break;
                case Reel.Tape: return "개조 한 번에   "+NightTape.Rate(TapeRecipe(n),Icon);
                case Reel.Ribbons: return "리본 발동 시   "+NightRibbon.Rates[S.RibbonResult(n)];
                case Reel.Transfers: return "환승 중   "+NightTransfer.Rates[n];
                case Reel.Tandems: return "콤비 발동 시   "+NightTandem.Rate(S.SceneEffect(n));
                case Reel.Bonuses: return "사은품 개봉 시   "+NightBonus.Rate(S.BonusOutcome(n));
                case Reel.Rescues: return "수습반 출동 시   "+NightRescue.Rate(S.Response(n));
                case Reel.Cups: return "리필 한 번에   "+NightFizz.Rate(NightFizz.Lid);
                case Reel.Drinks: return "리필 한 번에   "+NightFizz.Rate(S.FlavorRoll(n));
                case Reel.Tunes: return "수리 한 번에   "+NightTune.Rate(S.TuneId(n),S.TuneFace(n));
                case Reel.Kicks: return "퇴근 슛 한 번에   "+NightKick.Rate(S.KickId(n),S.KickFace(n));
                case Reel.Dodges: return "피구 한 번에   "+NightDodge.Rate(S.CourtFace(n),NightDodge.Match(S.CourtId(n)));
                case Reel.Charms: return "키링 한 번에   "+NightCharm.Rate(S.WonCharm(n),S.CharmFace(n));
            }
            return "";
        }

        static int TapeRecipe(int n)
        {
            for(int id=0;id<NightTape.Count;id++)
                for(int face=0;face<3;face++)
                    if(NightTape.Weight(id,face)>0 && NightTape.Clip(id,face)==n) return id;
            throw new InvalidOperationException("Missing tape scene "+n);
        }

        internal static string CharmTitle(int item)
        {
            int face=S.CharmFace(item);
            return face==NightCharm.Forward?NightCharm.Names[S.Pendant(item)]:item==25?"적 체력 충전":
                item==26?"나한테 왜 그래":item==28?"보스 대 보스":item==29?"뒤끝 있는 보스":NightCharm.FacesText[face];
        }
    }
}
