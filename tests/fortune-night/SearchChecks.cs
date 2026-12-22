using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    static void CheckSearch()
    {
        var clock=Stopwatch.StartNew();
        var search=new SceneSearch();
        int total=TurnSample.Total;
        Check(search.Count==total && search.Selected==0,"opening the list");
        search.Move(-1);
        Check(search.Selected==total-1,"first to last");
        search.Flip(1);
        Check(search.Page==0 && search.Selected==(total-1)%SceneSearch.PageSize,"page wrap");
        int checkedTerms=0;
        void Includes(string query,int index)
        {
            search.Find(query);
            Check(search.Position(index)>=0,"search "+index+" / "+query+" / "+search.Caption(index).Title);
            checkedTerms++;
        }
        for(int i=0;i<total;i++) {
            var card=search.Caption(i);
            Check(!string.IsNullOrWhiteSpace(card.Title) && !string.IsNullOrWhiteSpace(card.Line),"captions "+i);
            Includes("#"+(i+1),i);
            Check(search.Count==1 && search.Selected==i,"unambiguous film number "+i);
            Includes(SceneRack.Get(SceneRack.At(i)).Title,i);
            Includes(NightCatalog.Zone[TurnSample.Venue(i)],i);
            if(TurnSample.Performer(i)>=0) Includes(Roster.Names[TurnSample.Performer(i)],i);
            Includes(card.Title,i);
            Includes(string.Concat(card.Title.Select(SceneSearch.Initial)),i);
            Check(search.Select(search.Position(i)) && search.Selected==i,"select exact clip");
        }
        void ExactRate(string query,int count)
        {
            search.Find(query);
            Check(search.FilteredByRate && search.Count==count,"rate "+query+" expected "+count+" got "+search.Count);
        }
        ExactRate("1%",0);
        ExactRate("0.010%",4);
        ExactRate("만 분의 1",4);
        ExactRate("0.00998%",30);
        for(int i=0;i<search.Count;i++)
            Check(search.OneIn(search.Index(i))=="","no rounded reciprocals");
        ExactRate("1/128",2);
        ExactRate("1/10000000",68);
        ExactRate("1,000만 분의 1",68);
        ExactRate("키링 천만분의1",2);
        ExactRate("퇴근 슛 1억 분의 1",2);
        ExactRate("야매 수리 10억분의1",2);
        ExactRate("억 분의 1",14);
        ExactRate("0.000001%",14);
        ExactRate("10억 분의 1",14);
        ExactRate("십억분의1",14);
        ExactRate("1/1억 0.000001%",14);
        ExactRate("1/1억 1/10억",0);
        int ratios=0;
        for(int i=0;i<total;i++) {
            string ratio=search.OneIn(i);
            if(ratio=="") continue;
            Includes(ratio,i);
            Check(search.FilteredByRate && search.Odds(i)==search.Caption(i).Odds(i),"round trip on "+i);
            ratios++;
        }
        Check(ratios==116,"exact rare probabilities "+ratios);
        Includes("1/100000000",TurnSample.SignalStart);
        Check(search.Odds(TurnSample.SignalStart)=="정규 원정 턴당   0.000001%","broadcast rate per regular turn");
        Includes("10억 분의 1",TurnSample.ClauseStart);
        Check(search.Odds(TurnSample.ClauseStart)=="정규 원정 턴당   0.0000001%","clause rate per regular turn");
        foreach(string invalid in new[]{"1/0","1/2147483648","20억 분의 1","99999999999999999999%","0%"}) {
            search.Find(invalid);
            Check(search.Count==0,"invalid rate "+invalid);
        }
        Includes("보스 퇴근",TurnSample.CharmStart+30);
        Check(!search.FilteredByRate,"clear stale filter");

        int dismissal=TurnSample.CharmStart+30;
        foreach(string text in new[]{"보스 퇴근","ㅂㅅㅌㄱ","보스 ㅋㄹ ㅌㄱ","퇴근   키링","ㅂㅅㅋㄹ 99","\u1107\u1109 퇴근"})
            Includes(text,dismissal);
        Includes("ㅈㅇㅇㄱ",dismissal+1);
        Check(search.Count==1,"no unrelated description fragments");
        Includes("키링 0.00001%",dismissal);
        Check(search.Caption(dismissal).Odds(dismissal).StartsWith("키링 한 번에"),"conditional rate");
        Check(search.Caption(TurnSample.GoldStart).Odds(TurnSample.GoldStart).StartsWith("턴마다"),"per turn rate");
        Includes("200-k",TurnSample.BlackStart+10);
        Includes("유급 휴가",TurnSample.RibbonStart+66);
        Includes("리필 얼음",TurnSample.DrinkStart+20);
        Includes("#925",TurnSample.DodgeStart+71);
        Includes("컵 발동 쌍화 레몬 뒤집개 컵",TurnSample.CupStart+14);
        Includes("#989",TurnSample.CupStart+63);
        Includes("#1000",TurnSample.KickStart+10);
        Includes("#1069",TurnSample.KickStart+79);
        Includes("퇴근 슛 0.000001%",TurnSample.KickStart+78);
        Check(search.Count==2,"rare landings");
        Includes("퇴근 ㅈㅇㅂㅅ",TurnSample.KickStart+79);
        Includes("퇴근 슛",TurnSample.KickStart);
        Check(search.Count==80,"all shoes");
        Includes("#1070",TurnSample.TuneStart);
        Includes("#1157",TurnSample.TuneStart+87);
        Includes("야매 수리 0.0000001%",TurnSample.TuneStart+86);
        Check(search.Count==2,"billion slots");
        Includes("야매 ㅈㅇㅂㅍ",TurnSample.TuneStart+87);
        Includes("야매 수리",TurnSample.TuneStart);
        Check(search.Count==344,"all machine scenes");
        Includes("#1158",TurnSample.TuneStart+88);
        Includes("#1413",TurnSample.Total-1);
        var workshop=new HashSet<int>();
        for(int id=0;id<NightTune.Count;id++) {
            int item=TurnSample.TuneItem(id);
            Check(item>=0 && item<TurnSample.TuneTotal && (item<64 || item>=88) && TurnSample.TuneId(item)==id &&
                workshop.Add(item),"exact hat, department and device "+id);
        }
        Check(workshop.Count==320,"every service combination has its own rehearsal");
        Includes("적 회복 재방송",TurnSample.RescueStart+21);
        Includes("동전 세우기",TurnSample.MenuStart+48);
        Includes("피구 ㅇㅅㅈㄱ",TurnSample.DodgeStart+71);
        Includes("피구 0.00001%",TurnSample.DodgeStart+70);
        Check(search.Count==2,"rare catches");
        Includes("폭죽 공 강스파이크",TurnSample.DodgeStart);
        Includes("야간 피구",TurnSample.DodgeStart+71);
        Check(search.Count==72,"all court pairings");
        foreach(string missing in new[]{"#0","#-1","#"+(total+1),"꼬끼오xxx","키링 99999999"}) {
            search.Find(missing);
            search.Move(2); search.Flip(-1);
            Check(search.Count==0 && search.Selected==-1 && !search.Select(0) && search.Position(0)== -1,"empty "+missing);
        }
        Check(SceneSearch.Clean(" \u0000 \r보스   ㅌㄱ🧋< >")=="보스 ㅌㄱ " &&
            SceneSearch.Clean(new string('가',4096)).Length==24,"bounded, plain query");
        search.Find("  ");
        Check(search.Count==total && search.Select(total-1),"return from no results");
        search.Move(1);
        Check(search.Selected==0 && search.Page==0,"wrap last film");
        Console.WriteLine($"Search OK · {total} films, {checkedTerms} lookups, {clock.ElapsedMilliseconds}ms");
    }
}
