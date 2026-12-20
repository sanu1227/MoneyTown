using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        readonly TurnJournal turnJournal=new TurnJournal();

        bool PeekTurn(TurnState t,TurnReadout readout)
        {
            readout.Totals(out int team,out int foe,out int hits);
            bool hover=Area("turnRecap",413,87,774,50,!menu && !ReadingNight && !ComicOpen);
            bool open=(hover || turnJournal.Pinned) && !menu && !ReadingNight && !ComicOpen;
            ui.Box(413,88,774,48,Ink,10,.97f);
            ui.Box(420,93,140,37,Indigo,7);
            ui.Words((t.Number-1)+"턴 결과",421,92,138,36,20,Milk);
            ui.Words("우리 팀  "+Plus(team),567,89,180,43,23,team<0?Coral:Aqua);
            ui.Box(762,101,2,22,Indigo);
            ui.Words("적  "+Plus(foe),774,89,144,43,23,foe>0?Coral:Aqua);
            ui.Words("총 "+hits+"타",931,92,116,37,20,Milk);
            ui.Box(1051,93,128,37,open?Sun:Indigo,8);
            ui.Words(turnJournal.Pinned?"고정 해제":open?"내역 고정":"상세 내역",1053,92,124,36,19,open?Ink:Aqua);
            return open;
        }

        string DetailMove(Impact h)
        {
            int stub=turnJournal.Ticket;
            if(h.Order==0 && (ClauseTicket.Is(stub) || SignalTicket.Is(stub))) return TurnTable.Name(game,stub);
            if(HasRibbon(h)) return RibbonHitName(h);
            if(HasPair(h)) return DamageLabel(h);
            if(HasTram(h)) return "환승  "+NightTransfer.Names[Trip.Transfer(h.From).Result];
            if(h.Tape>0) return DamageLabel(h);
            if(h.Double) return "두 배!";
            if(h.Source>0 || h.Combo>0) return DamageLabel(h);
            if(h.Cause==Technique.Basic && h.Verb>=5 && h.Verb<=8) return Gestures[h.Verb-5];
            return Technique.Name(h.Cause);
        }

        string DetailValue(Impact h)
        {
            if(Cancelled(h) && h.Delta==0) return "상쇄  0";
            string strike=h.Delta==0 && h.Blocked==0 && h.Overflow==0?"0":StrikeValue(h);
            if(h.Aid>0) return strike+"  선불 +"+h.Aid;
            if(!Street || !Trip.OnDuty || !Trip.Band.Matches(h)) return strike;
            int level=game.Turn.Level;
            if(NightBand.Guards(level)) return strike+"  완장 방어";
            return strike+"  "+(level==NightBand.Stroll?"합동기 ":"팀 ")+Plus(Trip.Band.Change);
        }

        // Read down a column before moving right. Leave the entire input tray
        // and the live room timer available, even for a twenty-hit turn.
        void ContactSheet(TurnState t)
        {
            var book=turnJournal;
            int count=book.Count;
            bool wide=count>10;
            float left=wide?44:422;
            float width=wide?1512:756;
            string info=book.Ticket>0?TurnTable.Name(game,book.Ticket):"직전 턴";
            if(t.TeamChange!=0) info+="    팀 "+Plus(t.TeamChange);
            if(t.FoeChange!=0) info+="    적 "+Plus(t.FoeChange);
            if(t.PowerChange!=0) info+="    합동기 "+Plus(t.PowerChange);
            if(book.Known<count) info+="    기록 없는 "+(count-book.Known)+"타도 합계에 포함";
            // In the arena a click on empty ground stamps the default pose.
            // Swallow clicks on the paper itself, including the ticket title.
            Area("turnSheetTitle",413,137,774,54,false);
            ui.Box(413,141,774,45,Ink,9,.98f);
            ui.Words(info,424,142,752,41,21,Sun);
            int cut=book.ColumnBreak();
            int rows=System.Math.Max(cut,count-cut);
            float height=rows*37+16;
            Area("turnSheetBody",left-3,191,width+6,height+6,false);
            ui.Box(left-3,191,width+6,height+6,Ink,10);
            ui.Box(left,194,width,height,Indigo,7);
            if(wide) ui.Box(799,202,2,height-16,Aqua,1);
            for(int i=0;i<count;i++) {
                float x=left+8+(i<cut?0:756),y=202+37*(i<cut?i:i-cut);
                ui.Box(x,y,740,35,Ink,5,i%2==0?.98f:.65f);
                var h=book[i];
                ui.Words((i+1).ToString(),x+3,y,38,33,18,Slate);
                if(h==null) {
                    ui.Words("접속 전 기록 없음",x+68,y,540,33,19,Slate);
                    continue;
                }
                var unit=book.StreetAt(i);
                int accent=h.From<0?Coral:Colors[game.Players[h.From].Hero];
                string by=h.Partner>=0?Pair(h.From,h.Partner):
                    Street && h.From<0 && unit.By>=0?StreetTarget(unit.By):NameOf(h.From);
                string target=Street && h.To<0?unit.Spill!=0?(NightCatalog.Bits(unit.Spill)+1)+"마리":
                    unit.To>=0?StreetTarget(unit.To):"적 무리":NameOf(h.To);
                ui.Box(x+42,y+5,6,25,accent,2);
                ui.Words(by,x+57,y,147,33,20,White,Left);
                bool mark=HasPair(h) || HasTram(h) || NightBonus.Is(h.Source-1) || h.Tape>0 || h.Drawn>0 && (h.Drawn<=NightCatalog.SuitBase || NightRecipe.Is(h.Drawn-1));
                if(h.Tape>0) ui.TapeIcon(TapeResult(h),x+222,y+17,32);
                else if(HasPair(h)) ui.Clapper(Trip.TandemAt(Trip.Leg).Roles,x+220,y+14,34);
                else if(NightBonus.Is(h.Source-1)) ui.LuckyBag(h.Source-1-NightBonus.Start,x+221,y+16,38);
                else if(HasTram(h)) ui.Tram(Trip.Transfer(h.From).Result,x+222,y+17,41);
                else if(mark) ui.Item(h.Drawn-1,x+222,y+17,32);
                ui.Words((h.Order>0?"↳  ":"")+DetailMove(h),mark?x+237:x+207,y,mark?150:180,33,19,
                    h.Tape>0?TapeColor(TapeResult(h)):h.Order>0?Sun:Slate);
                ui.Words("›",x+390,y-1,28,34,23,Aqua);
                ui.Words(target,x+423,y,151,33,20,Milk,Left);
                bool bad=h.To<0?h.Delta>0:h.Delta<0;
                ui.Words(DetailValue(h),x+576,y,147,33,20,bad?Coral:h.Delta==0?Slate:Aqua,Right);
            }
        }
    }
}
