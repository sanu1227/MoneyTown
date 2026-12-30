using System;
using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        string StrikeValue(Impact h)
        {
            if(h.Delta!=0) return Plus(h.Delta);
            if(Cancelled(h)) return "상쇄!";
            if(h.Blocked>0) return "방어!";
            if(h.Overflow>0) return "가득!";
            return h.Raw<0?"무효":"발동";
        }

        void NightArena()
        {
            var s=game;
            var n=s.Night;
            float tick=Present;
            var beat=DrawArenaAction(tick,out float wind);
            recordRect=default;
            PlayerLabels(true,tick);
            DrawSlip(beat,wind);
            FinalPortraits(beat);
            if(beat.Recap) ReplayFrame();
            ui.NextGroup();

            if(TurnFight) { TurnBattle(beat,wind); return; }
            if(SimpleFinish) { LastExchange(beat,wind); return; }
            if(Street) StreetProgress();
            else {
                ui.Badge(21,19,355,59,Ink);
                ui.Words((n.IsRehearsal?"연습":(n.Leg+1)+"구역")+"  /  "+C.Zone[n.Zone],43,21,305,52,24,Sun,Left);
                if(beat.Recap) ReplayTag(beat);
                else {
                    ui.Badge(28,84,282,41,Ink,9);
                    ui.Words("보스   ·   표 "+TicketDisplay+"장",44,84,249,39,19,White,Left);
                }
                NightBar(428,24,744,58,true,beat);
            }
            Button("pause","메뉴",1454,21,123,55,Milk,21);
            Button("nightSheet",(Replay?"Tab":historyKey)+"   장비",1226,21,218,55,Milk,21);
            string opponent=StatLine(n.On(-1));
            if(opponent!="") {
                ui.Box(1195,89,375,40,Ink,8,.9f);
                ui.Words(opponent,1207,89,349,39,19,Aqua);
            }
            NightContact(beat,wind);
            ui.Box(0,797,1600,103,Ink);
            ui.Box(0,797,1600,5,Milk);
            NightBar(13,812,338,42,false,beat);
            ui.Words("합동기",26,855,82,38,19,Aqua,Left);
            for(int i=0;i<s.Capacity;i++) {
                float step=232f/s.Capacity;
                ui.Box(104+i*step,866,step-5,16,i<beat.Charge?Sun:Indigo,4);
            }
            ShortNames();
#if FESTIVAL_PROBE
            repairHelper=repairMoment=-1;
#endif
            for(int i=0;i<s.Count;i++) NightFriend(beat,i);
            if(!Replay && (coaching || (s.Roll<3 && n.Key==0))) {
                ui.Box(20,724,581,66,Ink,9,.88f);
                ui.Words(fightHelp,39,726,543,30,18,White,Left);
                ui.Words(cheerHelp,39,754,546,30,17,Slate,Left);
            }
        }

        void NightContact(HitBeat beat,float wind)
        {
            bool clearBanner=Street && StreetBanner(beat);
            // A finishing bonus enters Replay immediately. Preserve the same
            // sealed bag and impact for its live frames before the rewind.
            if(!(Street && BandBanner(beat)) && !clearBanner && !ScratchBanner(beat) && !TuneBanner(beat) && !KickBanner(beat) && !DodgeBanner(beat) && !CharmBanner(beat) && !DrinkBanner(beat) && !RescueBanner(beat) && !BonusBanner(beat)) NightCallout(beat,wind);
        }

        void NightBar(float x,float y,float w,float h,bool enemy,HitBeat beat)
        {
            int value=enemy?beat.Enemy:beat.Team;
            int max=enemy?game.MaxEnemy:game.MaxTeam;
            int change=TurnFight && game.Turn.Step==TurnStep.Showing?
                (enemy?game.Turn.FoeChange:game.Turn.TeamChange):0;
            float fill=value;
            if(change!=0 && feedback>0) {
                var t=game.Turn;
                float age=Present-t.At-OpeningTick(t.Kind);
                if(age<0) {
                    // No trail, warning colour or final number before the reveal.
                    value-=change;
                    fill=value;
                    change=0;
                } else fill-=change*(1-Smooth((age-2)/14));
            }
            float step=(w-29)/max;
            int delta=beat.MeterChange(game,enemy);
            float trail=beat.MeterTrail(delta);
            bool danger=!enemy && value>0 && value*4<=max;
            ui.Badge(x,y,w,h,danger?Sun:Milk,14);
            ui.Box(x+12,y+8,w-24,h-16,Ink,9);
            if(delta<0 && trail>0)
                ui.Box(x+14,y+9,step*Mathf.Min(max,value-delta*trail),h-18,0xff914b,6);
            if(change!=0 && feedback>0 && fill!=value)
                ui.Box(x+14,y+9,step*Mathf.Max(value,value-change),h-18,change>0?Mint:Coral,6);
            if(fill>0) {
                ui.Box(x+14,y+9,step*fill,h-18,enemy?Chili:0x08baab,6);
                ui.Box(x+15,y+10,step*fill,5,White,4,.44f);
            }
            if(delta>0 && feedback>0 && trail>0) {
                float gain=step*Mathf.Min(value,delta);
                ui.Box(x+14+step*value-gain,y+9,gain,h-18,0xbaff60,Mathf.Min(6,gain*.4f),trail);
            }
            bool combined=!enemy && beat.Caption && delta!=(beat.Hit.To<0?0:beat.Hit.Delta);
            if(combined) {
                // The strike still says e.g. -4 and the source says +3.
                // Put the actual -1 next to team health, even with motion off.
                ui.Box(x+w-75,y+7,56,h-14,Ink,6);
                ui.Words(Plus(delta),x+w-72,y+3,50,h-7,22,delta==0?Milk:delta>0?Mint:Coral);
            } else if(feedback>0 && trail>0) MeterMark(x+w-43,y,h,beat,delta,trail);
#if FESTIVAL_PROBE
            if(enemy) shownFoeDelta=delta;
            else {
                shownTeamDelta=delta; dangerVisible=danger;
                netCaption=combined?ui.LastDropText:null;
            }
#endif
            string label=enemy?NameOf(-1):danger?"팀 위기!":"팀 체력";
            ui.Words(label+"    "+value+" / "+max,x+78,y,w-156,h-2,enemy?26:21,danger?Sun:White,TextAnchor.MiddleCenter,2);
#if FESTIVAL_PROBE
            if(!enemy) healthCaption=ui.LastDropText;
#endif
        }

        void NightFriend(HitBeat beat,int i)
        {
            var kit=Trip.Kits[i];
            var p=game.Players[i];
            float step=1230f/game.Count,x=364+step*i;
            bool hot=Area("nightSeat"+i,x,805,step-6,91);
            var hit=beat.LatestBy(game,i);
            bool novel=!Replay && kit.Last>=0 && (hit==null || kit.At>hit.At) && Present>=kit.At+HitBeat.Flight;
            bool live=novel?Present-kit.At<12:hit!=null && hit==beat.Hit && beat.Age<11;
            int code=novel?kit.Last:hit!=null && hit.Source>0?hit.Source-1:kit.Items[1];
            int color=Colors[p.Hero];
            ui.Box(x,807,step-7,88,hot?Milk:live?Indigo:Ink,5);
            ui.Box(x+4,811,7,77,color,2);
            if(live) ui.Oval(x+53,851,69,69,Sun);
            if(IsMachineCode(code)) ui.RepairUnit(Trip.Machine,x+52,851,live?79:65,7);
            else if(NightKick.Is(code)) ui.KickBoot(code-NightKick.Start,x+52,851,live?81:68,6);
            else if(NightDodge.Is(code)) ui.CourtBall(code-NightDodge.Start,x+52,851,live?81:68,6);
            else if(NightCharm.Is(code)) CharmPin(code-NightCharm.Start,x+52,851,live?81:68,6);
            else if(NightFizz.Is(code)) ui.SodaCup(code-NightFizz.Start,x+52,851,live?81:68,live?1:0,6);
            else if(NightRescue.Is(code)) ui.RescueRing(code-NightRescue.Start,x+52,851,live?81:68,live?1:0,6);
            else if(NightBonus.Is(code)) ui.LuckyBag(code-NightBonus.Start,x+52,851,live?81:68,live?1:0,6);
            else if(NightTransfer.Is(code)) ui.Tram(code-NightTransfer.Start+NightTransfer.Eject,x+52,851,live?87:71);
            else if(NightRecipe.Is(code)) ui.Item(code,x+52,851,live?64:55);
            else if(NightHabit.Is(code)) ui.HabitPin(HabitArt(code),x+52,851,live?65:55);
            else if(code<C.MachineBase) ItemIcon(code,x+52,851,live?63:52);
            else ui.Portrait(true,p.Hero,x+17,815,70,false);
            float body=step-119;
            string who=(i==me?"나 · ":"")+NameOf(i);
            // Finishing repairs use the replay strip, even during the live
            // impact. Credit the mechanic without charging the damage twice.
            bool helped=!novel && hit!=null && NightTune.Is(code) && HitBeat.PartnerOf(game,hit)==i;
            string desc=helped?"수리 도움  ›  "+smallName[hit.From]:novel?C.Label(code):hit==null?C.Family[kit.Main]+"  /  "+C.Label(kit.Items[1]):
                DamageLabel(hit)+"   ›   "+StrikeTarget(hit)+" "+StrikeValue(hit);
            string effects=StatLine(Trip.On(i));
#if FESTIVAL_PROBE
            if(helped && live) { repairHelper=i; repairMoment=hit.At; }
#endif
            bool error=!helped && hit!=null && hit.Blunder && !novel;
            ui.Words(who,x+94,809,body,33,20,hot?Ink:i==me?Sun:White,Left);
            ui.Words(desc,x+94,840,body,31,19,hot?Indigo:error?0xff968b:Aqua,Left);
            if(effects!="") ui.Words(effects,x+94,869,body,24,15,hot?DeepSea:Slate,Left);
            else if(hit!=null || novel) ui.Words(C.Family[kit.Main]+"  ·  "+C.Label(kit.Items[1]),x+94,869,body,24,15,hot?Indigo:Slate,Left);
        }

        void NightCallout(HitBeat beat,float wind)
        {
            var h=beat.Hit;
            var n=Trip;
            string line=null;
            int accent=Sun;
            if(game.Turn!=null && !beat.Recap) {
                if(beat.Caption) { HitHeadline(beat); return; }
                if(ShowPlunger(beat,wind)) return;
                if(h!=null && !beat.Landed) return;
            }
            if(beat.Recap) {
                // Wait for the deciding contact. The replay starts on the
                // previous HP totals, before a time-limit ruling has landed.
                if(game.Turn!=null && n.Boss && (!beat.Finisher || !beat.Landed)) {
                    ReplayRuling(beat);
                    return;
                }
                if(!n.IsRehearsal && game.Turn!=null && n.Boss) {
                    var row=NightFinish.Read(game);
                    int tone=row.Won?Aqua:Coral;
                    ui.Badge(420,88,760,62,Ink,10);
                    ui.Box(428,96,247,46,tone,6);
                    ui.Words(StopScore(row),435,95,233,45,23,Ink);
                    ui.Words(Ruling(row)?Reason(h):StopHeadline(row),692,91,465,54,24,White);
                    return;
                }
                if(n.IsStreetTrial) line=game.Enemy==0?"길을 열었어!":"팀 체력 소진!";
                else if(n.IsRehearsal) line=game.Enemy==0?"보스 연습 성공!":"연습 끝! 또 뽑아 볼까?";
                else if(n.Final) line=game.Enemy==0?"최종 보스전 승리":"최종 보스전 패배";
                else if(n.Boss) line=game.Enemy==0?"보스전 승리   ·   승차권 +1":"보스전 패배   ·   다음 구역으로";
                else line=game.Enemy==0?"보스전 시작 체력 +"+(game.Count*2):"팀 체력 소진! 보스전으로 직행";
            } else if(beat.Caption && (h.Order>0 || h.Source>0 || h.Double || h.Blunder || h.Partner>=0)) {
                string from=h.Partner>=0?Pair(h.From,h.Partner):SideName(h,true);
                string what=h.Combo>0?DamageLabel(h):h.Double?"두 배":DamageLabel(h);
                line=(h.Order>0?(h.Order+1)+"연쇄    ":"")+from+"   "+what+"   ›   "+SideName(h)+" "+StrikeValue(h);
                if(Street && n.Pack.Trail[beat.Index].Spill!=0)
                    line=from+"    "+(h.Partner>=0?"합동기":h.Double?"두 배":"줄폭죽")+"   ·   "+
                        (C.Bits(n.Pack.Trail[beat.Index].Spill)+1)+"마리    총 피해 "+(-h.Delta);
                accent=h.Blunder?0xff9481:Aqua;
            } else if(!Replay && wind>0 && game.Streak==0 && game.Cause!=Technique.Overtime &&
                ClauseTicket.Is(game.Turn?.Stub??0) && game.Turn.Step==TurnStep.Acting) {
                string issuer=Street && game.Actor<0 && n.Pack.Acting>=0?StreetTarget(n.Pack.Acting):NameOf(game.Actor);
                line=issuer+"   /   "+ClauseTicket.Names[game.Turn.Stub-ClauseTicket.First]+" 결재 중";
                accent=ClauseHues[game.Turn.Stub-ClauseTicket.First];
            } else if(!Replay && game.Spotlight && wind>0) {
                if(TurnFight && game.Cause==Technique.Overtime) return;
                if(game.Cause==Technique.NightSpecial) { MoveWindup(wind); return; }
                line=game.Partner>=0?Pair(game.Actor,game.Partner)+"    합동기!":
                    game.Cause==Technique.Overtime?"시간 종료   ·   무작위 판정":
                    (Street && game.Actor<0 && n.Pack.Acting>=0?StreetTarget(n.Pack.Acting):NameOf(game.Actor))+
                    "    "+SpotlightMove();
            } else if(!Replay && n.LastCode>=0 && Present-n.LastAt>=2 && Present-n.LastAt<16 && n.LastOwner>=0) {
                line=NameOf(n.LastOwner)+"    "+C.Label(n.LastCode)+" 발동";
                accent=Aqua;
            }
            if(line==null) return;
            ui.Badge(471,88,658,57,Ink,10);
            ui.Words(line,498,90,605,50,23,accent);
        }

        // Follow the recorded effect. The card drawn after an ordinary hit
        // cannot be the projectile that caused it.
        void NightProjectile(HitBeat beat,Vector2 from,Vector2 to)
        {
            var h=beat.Hit;
#if FESTIVAL_PROBE
            flyingHit=h;
            flyingGear=flyingTape=-1;
#endif
            if(feedback==0 || beat.Age>=1.2f || beat.FlightProgress<=0) return;
            if(ClauseHit(h)) { FlyStamp(beat,from,to); return; }
            if(h.From<0) {
                int move=MoveArt(h);
                if(move>=0) FlyMove(move,beat,from,to);
                return;
            }
            if(BroadcastHit(h)) { ThrowBroadcast(beat,from,to); return; }
            if(HasPair(h)) { FlyClapper(beat,from,to); return; }
            if(h.Source<=0 && h.Tape<=0) return;
            int code=h.Source-1;
            if(NightTune.Is(code)) { FlyMachine(beat,to); return; }
            if(NightKick.Is(code)) { FlyShoe(beat,to); return; }
            if(NightDodge.Is(code)) { FlyBall(beat,to); return; }
            if(NightCharm.Is(code)) { FlyPendant(beat,to); return; }
            if(NightFizz.Is(code)) { ThrowCup(beat,to); return; }
            if(NightRescue.Is(code)) { FlyRing(beat,to); return; }
            if(NightBonus.Is(code)) { FlyBonus(beat,to); return; }
            if(NightTransfer.Is(code)) { FlyTram(beat,code,from,to); return; }
            if(NightRecipe.Is(code)) { TossMenu(beat,code,from,to); return; }
            if(NightHabit.Is(code)) { FlyHabit(beat,code,from,to); return; }
            if(NightCarry.Is(code)) { FlyCase(beat,to); return; }
            if(NightMix.Is(code)) { FlyingBoot(beat,to); return; }
            if(code>=C.MachineBase) return;
            float t=beat.FlightProgress;
            float fade=beat.Landed?.54f*(1-beat.Age/1.2f):1;
            float size=(beat.Heavy?76:57)*(1+.16f*beat.Shock);
            var p=Vector2.Lerp(from,to,t)+Vector2.down*(PathBend(beat,from,to)*Hop(t)*.5f);
            float side=from.x<to.x?-1:1;
            // A self hit has no path. Let the item orbit beside the actor.
            if(h.From==h.To) {
                var f=Body(h.To);
                side=f.Ground.x>800?-1:1;
                p.x=f.Ground.x+side*(f.Size*.44f+size*.46f);
                p.y=f.Chest.y-39*Hop(t);
            }
            if(h.Tape>0) {
                // Tape modifies the primary action itself. Keep the face hidden in flight.
                int face=beat.Landed?TapeResult(h):0;
                ui.TapeIcon(face,p.x,p.y,size,fade,side*t*188);
#if FESTIVAL_PROBE
                flyingTape=face;
#endif
                return;
            }
            int family=PartImpact.Family(code);
            int art=code<C.SuitBase?code:family*C.PerFamily+10;
            ui.Oval(p.x,p.y,size*1.1f,size*1.1f,Ink,0,fade*.91f);
            ui.Oval(p.x,p.y,size,size,Tints[family],0,fade);
            ui.Item(art,p.x,p.y,size,fade,(from.x<to.x?1:-1)*(t*48-31));
#if FESTIVAL_PROBE
            flyingGear=code;
#endif
        }
    }
}
