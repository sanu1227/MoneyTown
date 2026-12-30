using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        bool fullResult;
        bool ShortResult => game?.Turn!=null && game.Phase==Phase.Result && !fullResult;
        bool CanFoldResult => CanGuide && game.Phase==Phase.Result && !TicketsCovered &&
            !leavingRun && !(OnNight && ShowPeaks && (uint)peakSeat<game.Count);

        // Reuse the real result buttons, vote counts and last-hit description.
        // The short sheet never settles a run, picks an award or replays a hit.
        void ResultTicket(int feature,string trophy)
        {
            bool night=OnNight,won=game.Won;
            if(night && Trip.IsStreetTrial) DrawRoad();
            else ui.Art(night?(won?NightVenue(Trip):"Blackout"):Venue,-1,0,0,1600,900);
            ui.Box(0,0,1600,900,Ink,0,.52f);
            ui.Box(0,745,1600,155,Ink,0,.97f);
            ui.Box(0,745,1600,5,won?Sun:Coral);

            if(network) ResultVote(night);
            else Button("again",night && Trip.IsRehearsal?"다시 연습":"다시 플레이",922,779,329,79,Sun,30);
            Button("exit",network?ExitLabel:"메인 메뉴",1270,779,258,79,Indigo,26);
            Button("viewResult","/   전체 기록",1343,29,191,62,Indigo,24);
            if(!network) {
                if(night && Trip.IsRehearsal)
                    Button("nightReturn",Trip.IsStreetTrial?"구역 선택":"모험 메뉴",74,780,251,76,Milk,25);
                else Button("redraft","캐릭터 변경",74,780,251,76,Milk,25);
            }

            if(night) NightTicket(feature);
            else {
                ScoreCard(feature,trophy,-1);
                QuickTicket();
                if(Invited) Invitation(false);
                else if(Show!=null && Show.Started)
                    ui.Words(Show.Count+"명이 함께 보는 중",434,658,732,55,25,Milk,border:2);
            }
        }

        // A teammate can finish the match before the selected card is used.
        // Being a partner in a combo doesn't consume the player's own turn.
        bool EndedBeforeMyTurn()
        {
            var t=game.Turn;
            return !automatic && t.Chosen(me) && (t.TimedOut&(1<<me))==0 &&
                game.Latest!=null && game.Latest.Cause!=Technique.Overtime &&
                t.Position>=0 && t.Hits[me+1]==0 && System.Array.IndexOf(t.Order,me)>t.Position;
        }

        const string TurnSkipped="내 차례 전에 경기 종료";

        void QuickTicket()
        {
            var s=game;
            bool played=DescribeFinish(out string title,out string line,out _);
            Paper(598,168,941,383,Ink,15);
            ui.Badge(630,195,263,65,s.Won?Sun:Coral,12);
            ui.Words(RoundBadge(),644,195,235,63,28,Ink);
            ui.Words(s.Won?"남은 팀 체력   "+s.Team:"남은 적 체력   "+s.Enemy,926,195,555,63,28,Milk,Right);
            bool skipped=played && EndedBeforeMyTurn();
            ui.Words(title,637,263,skipped?515:853,103,54,White,Left);
            if(skipped) ui.Words(TurnSkipped,1160,270,321,90,25,Milk,Right);
            if(played) {
                ui.Words(line,637,361,854,63,33,s.Won?Aqua:Coral,Left);
                if(!Invited) ResultLink("lastPlay","0","결정타 다시 보기",631,442,379,77);
                ResultLink("ending","E","뒷이야기",1033,442,294,77);
            }
        }

        // The same two best hits appear in the photo. They happened at
        // different times: don't add them together or infer a net result.
        bool PeakLink()
        {
            if(!ShowPeaks || (uint)me>=game.Count) return false;
            int good=Trip.BestSide(me,true),bad=Trip.BestSide(me,false);
            var helped=Trip.Highlight(me,good);
            var hurt=Trip.Highlight(me,bad);
            if(!helped.Seen && !hurt.Seen) return false;

            bool hot=Area("nightPeak"+me,723,461,782,80);
            ui.Box(723,461,782,80,hot?Sun:Indigo,11);
            ui.Box(735,472,143,56,hot?Ink:Milk,9);
            ui.Words("최대 한 방",741,470,131,58,25,hot?Sun:Ink);
            bool both=helped.Seen && hurt.Seen;
            if(helped.Seen)
                ui.Words(ScoreLabel(good)+" "+helped.Value,890,470,both?203:500,58,26,hot?Ink:Aqua);
            if(both) ui.Box(1101,484,3,34,hot?Indigo:Slate);
            if(hurt.Seen) {
                string label="적 회복";
                if(bad==NightHighlight.Friendly) {
                    ShortNames();
                    label=hurt.To==me?"자신에게 피해":HandName(hurt.To)+"에게 피해";
                }
                ui.Words(label+" "+hurt.Value,both?1114:890,470,both?282:500,58,25,hot?Ink:Coral);
            }
            ui.Words("보기 ›",1398,469,94,59,23,hot?Ink:Milk);
            return true;
        }

        bool GearOnTicket => ShortResult && OnNight && !Trip.IsRehearsal && journal.Writable &&
            (uint)me<game.Count && !ReadingNight && !turnGuide && !menu && peakSeat<0;

        void OpenReceipt()
        {
            if(!GearOnTicket) return;
            var receipt=new GearReceipt(Trip,me);
            if(receipt.Slot<0) return;
            NightSheet(true,"nightFired");
            nightSlot=receipt.Slot;
        }

        void GearOnResult()
        {
            if(!GearOnTicket) return;
            var r=new GearReceipt(Trip,me);
            if(r.Slot<0) return;
            bool hot=Area("nightFired",234,608,1132,98);
            int tone=r.HasHit?(NightHighlight.Helps(r.Column)?Aqua:Coral):Milk;
            if(hot) ui.Box(229,603,1142,108,Sun,12);
            ui.Badge(234,608,1132,98,Ink,12);
            ui.Box(248,618,337,78,Indigo,11);
            ui.Words("내 장비    "+r.Active+" / "+r.Owned+"칸 발동",260,616,313,79,26,Milk);
            ItemIcon(r.Item,646,656,77);
            ui.Words(C.Label(r.Item),700,610,262,89,28,White,Left);
            string outcome=r.HasHit?ScoreLabel(r.Column)+" "+r.Amount:
                NightRecipe.Is(r.Item)?"비밀 메뉴 발동":r.Item>=C.FormBase?"변형 발동":C.SlotName[r.Slot]+" 발동";
            ui.Words(outcome,965,615,196,81,25,tone);
            ui.Box(1171,625,175,63,hot?Sun:Milk,9);
            ui.Words("Tab   보기  ›",1179,624,159,63,25,Ink);
        }

        // The same 23 wins can end either way. Only the last contact in
        // the final bout can explain the empty meter. Avoid attributing a
        // timeout, an incomplete report or a different hit to a player.
        string FinalBossLine()
        {
            var h=game.Latest;
            bool won=game.Won;
            string totals="팀 체력 "+game.Team+"   ·   보스 체력 "+game.Enemy;
            if(h==null || h.Delta>=0 || (h.To<0)!=won || (won?game.Enemy:game.Team)!=0)
                return totals;
            int before=won?-h.Delta:-HitBeat.TeamDelta(game,h);
            if(before<=0) return totals;
            string meter=(won?"보스":"팀")+" 체력 "+before+" → 0";
            if(h.Cause==Technique.Overtime) return "최종 판정   ·   "+meter;
            ShortNames();
            string from=HandName(h.From);
            if(h.Partner>=0) from+=" + "+HandName(h.Partner);
            else if(h.From==h.To) return from+" 자폭!   ·   "+meter;
            string what=h.Blunder?h.Partner>=0?"합동기 오발!":"오발!":"결정타";
            return what+"   "+from+" → "+HandName(h.To)+"   ·   "+meter;
        }

        void NightTicket(int end)
        {
            var n=Trip;
            bool won=game.Won;
            bool practice=n.IsRehearsal;
            Paper(51,142,602,433,Milk);
            bool hot=EndPhoto(end,won);
            if(!practice) {
                ui.Badge(467,421,151,43,hot?Sun:Ink,6);
                ui.Words(nightPhoto?"결말 보기":"단체사진 보기",470,420,144,42,18,hot?Ink:Milk);
            }
            string caption=practice?C.Zone[n.Zone]+"   ·   "+(n.IsStreetTrial?n.Mission:C.Stage[n.Enemy]):
                nightPhoto?"단체 사진":NightBook.Endings[end];
            ui.Words(caption,76,481,545,69,30,Ink);
            Paper(690,142,852,433,Ink,15);
            string badge=practice?n.IsStreetTrial?PracticeName(n):"보스 연습":AdventureBadge();
            int width=practice?253:320;
            ui.Badge(724,175,width,61,won?Sun:Coral,12);
            ui.Words(badge,739,172,width-32,65,30,Ink);
            string title=practice?won?"연습 성공":"연습 실패":LastBossResult(won);
            bool skipped=EndedBeforeMyTurn();
            ui.Words(title,729,240,skipped?485:772,89,56,White,Left);
            if(skipped) ui.Words(TurnSkipped,1222,240,279,89,23,Milk,Right);
            string record=n.IsStreetTrial && !n.SingleStreet?"통과   "+n.Wins+" / 3":
                practice?(won?"남은 팀 체력    "+game.Team:"남은 적 체력    "+game.Enemy):"전체 "+n.Played+"전 "+C.Bits(n.Victories)+"승    ·    승차권 "+n.Tickets+"장";
            if(practice) ui.Words(record,729,349,772,65,31,won?Aqua:Coral,Left);
            else {
                ui.Words(FinalBossLine(),729,326,772,51,28,won?Aqua:Coral,Left);
                ui.Words(record,729,377,772,45,24,Milk,Left);
            }
            Dashes(730,427,765,Indigo);
            string reward=practice?"연습은 기록에 남지 않습니다.":
                n.Party || n.Waiver?"특수 규칙은 기록에 남지 않습니다.":
                nightPaid<n.Settled?"저장 확인 중…":nightUnlock>=0?"명찰 획득!    "+C.Badge[nightUnlock]:
                nightPiece>=0?"새 장치    "+C.Machine[nightPiece]:"누적 보스전   "+Notes.Shifts+"회";
            if(PeakLink()) {
                // Share the heading with the award. Keep both tickets aligned
                // and the bottom strip clear for a possible save warning.
                ui.Words(reward,738+width,171,760-width,65,24,Milk,Right);
            } else ui.Words(reward,729,444,762,93,28,Milk,Left);
            GearOnResult();
            if(!journal.Writable) {
                ui.Box(194,629,1212,76,Ink,12);
                ui.Words(SaveWarning(),211,630,1178,72,25,Sun);
            }
        }
    }
}
