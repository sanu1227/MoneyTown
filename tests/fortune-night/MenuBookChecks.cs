using System;
using System.Linq;
using Sillyeok;
using R=Sillyeok.NightRecipe;

internal static partial class NightChecks
{
    // Compare actual drawn cards to both personal and shared collections.
    // In particular, a drone delivering an effect must not collect the order.
    static void CheckMenuReceipts(int runs)
    {
        var routes=new NightRoutes(53279);
        int receipts=0,held=0,rejoins=0,active=0,days=0;
        ulong tried=0;
        for(int run=0;run<runs;run++) for(int count=2;count<=4;count++) {
            var game=Match.ForNight(Seed(run*3+count+12921),Heroes(count),routes.Next(),31).WithTurns(false,run%6);
            var s=game.State;
            var night=s.Night;
            var records=Enumerable.Range(0,count).Select(_=>NightBook.Blank()).ToArray();
            var mine=new ulong[count];
            var paid=new ulong[count];
            int signed=0,owners=0;
            void Verify(NightBook book,int seat)
            {
                ulong others=0;
                for(int i=0;i<count;i++) if(i!=seat) others|=paid[i];
                var d=book.Stamps.Discoveries;
                Check(book.Valid(),"valid recipe book");
                for(int page=0;page<NightFindings.MenuPages;page++) {
                    int first=6*page;
                    int a=(int)((paid[seat]>>first)&63);
                    int b=(int)((others>>first)&63);
                    Check(d.SelfMenus[page]==a && d.PeerMenus[page]==b &&
                        d.Orders(page)==NightCatalog.Bits(a|b),"who made each order");
                }
            }
            while(s.Phase!=Phase.Result) {
                game.NextNightBeat();
                var hit=s.Latest;
                if(hit!=null && hit.At==s.Now && R.Is(hit.Drawn-1)) {
                    int id=hit.Drawn-1-R.Start;
                    Check(id==R.Id(night.Kits[hit.From]) && night.Key>=7,"card provenance");
                    mine[hit.From]|=1UL<<id;
                    owners|=1<<hit.From;
                    tried|=mine[hit.From];
                    active++;
                }
                if(s.Phase!=Phase.Replay) continue;
                if(night.Boss) {
                    Array.Copy(mine,paid,count);
                    signed=owners;
                    Check(night.PaidMenus==signed && night.FiredMenus==owners,"boss receipts match actual cards");
                    for(int seat=0;seat<count;seat++) {
                        Check(records[seat].Record(s,seat,6) && !records[seat].Record(s,seat,7),"one receipt");
                        Verify(records[seat],seat);
                        receipts++;
                    }
                    if(signed!=0 && days<260) {
                        night.PaidMenus=0;
                        var old=NightBook.Blank();
                        Check(night.Valid(s) && old.Record(s,0,78),"0.35 boss fallback");
                        Verify(old,0);
                        night.PaidMenus=signed|1<<count;
                        Check(!night.Valid(s),"nonexistent seat on a receipt");
                        night.PaidMenus=signed;
                        days++;
                    }
                } else if(night.Settled>0 && (owners!=signed || run%13==0)) {
                    Check(night.PaidMenus==signed,"no advance on street");
                    var copy=Wire.Decode<Frame>(Wire.Encode(s));
                    int seat=run%count;
                    var late=NightBook.Blank();
                    Check(copy.Night.Valid(copy) && late.Record(copy,seat,41),"late menu receipt");
                    Verify(late,seat);
                    rejoins++;
                    if(owners!=signed) held++;
                }
            }
        }
        Check(receipts==runs*54 && active>0 && held>0 && days>0,"boss receipt coverage");
        if(runs>=600) Check(tried==(1UL<<R.Count)-1,"complete recipe coverage");
        Console.WriteLine($"MENU_BOOK_OK runs={runs*3} fired={active} receipts={receipts} rejoined={rejoins} held={held} legacy={days} coverage={tried:X}");
    }
}
