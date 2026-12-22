using System;
using System.Collections.Generic;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    static void CheckHandCards(int runs)
    {
        Check(runs>0 && runs<=5000,"card run count");
        int older=0,bound=0;
        var followUps=new int[4];
        var counts=new int[4];
        int dealt=0,forms=0,menus=0,openers=0,doubles=0,allies=0,snapshots=0,untouched=0;
        var seen=new HashSet<int>();
        int[] masks=new int[4], ordinary=new int[4], flags=new int[4];
        var before=new int[4,11];
        for(int size=2;size<=4;size++) for(int i=0;i<runs+6;i++) {
            var seed=Seed(240000+i);
            // The last pre-card protocol ended at detours. It could never
            // claim a transfer or a boss coupon without showing a weapon.
            bool legacy=i>=runs;
            var match=Match.ForNight(seed,Heroes(size),new NightRoutes(seed).Next()).WithTurns(false,i%6,recipes:!legacy);
            var s=match.State;
            var n=s.Night;
            int previous=-1;
            while(s.Phase!=Phase.Result) {
                int key=n.Key;
                for(int seat=0;seat<size;seat++) {
                    var k=n.Kits[seat];
                    masks[seat]=k.Cards(n.Boss);
                    ordinary[seat]=k.Cards(n.Boss,true);
                    flags[seat]=k.Used;
                    Check(ordinary[seat]==k.Hand && (ordinary[seat]&~14)==0 && k.Hand!=0,"uncommitted hand");
                    Check(masks[seat]==(k.Ultimate(n.Boss)?1024:k.Hand),"opener priority");
                    for(int slot=1;slot<=3;slot++)
                        before[seat,slot]=(ordinary[seat]&(1<<slot))!=0?k.CardCode(slot,n.Recipes):-1;
                    before[seat,10]=k.Items[10];
                }
                match.NextNightBeat();
                if(n.Key!=key || s.Latest==null || s.Latest.At==previous) continue;
                var h=s.Latest;
                previous=h.At;
                if(h.Drawn==0) {
                    Check(h.Order!=0 || h.From<0 || h.Partner>=0 || h.Source!=0 ||
                        s.Team==0 || s.Enemy==0,"no false omissions");
                    untouched++;
                    continue;
                }
                int owner=h.From, code=h.Drawn-1;
                Check(owner>=0 && h.Order==0 && h.Partner==-1 && h.Source==0,"single opening only");
                Check(n.Valid(s),"legal dealt frame");
                var kit=n.Kits[owner];
                int mask=h.Double?ordinary[owner]:masks[owner],slotUsed=-1;
                for(int slot=1;slot<=10;slot++)
                    if((mask&(1<<slot))!=0 && before[owner,slot]==code) slotUsed=slot;
                Check(slotUsed>0,"drawn card advertised before hit");
                if(slotUsed==10) {
                    Check(n.Boss && !h.Double && mask==1024 && kit.Hand==ordinary[owner],"boss opener held bag");
                    openers++;
                } else {
                    Check(kit.Bag==(ordinary[owner]&~(1<<slotUsed)),"removed exactly one card");
                    if(NightRecipe.Is(code)) {
                        Check(n.Recipes && slotUsed==3 && (flags[owner]&NightRecipe.Flag)==0 &&
                            NightRecipe.Id(kit)==code-NightRecipe.Start,"first secret menu");
                        menus++;
                    } else if(code>=C.FormBase) {
                        Check((flags[owner]&NightKit.FormFlag)==0 && code-C.FormBase==kit.Form,"first form");
                        forms++;
                    }
                }
                if(h.Double) doubles++;
                if(h.To>=0) allies++;
                counts[C.Bits(mask)]++;
                seen.Add(code);
                // These pending actions validate the opening hit's card
                // before the follow-up is visible. A receipt must survive
                // reconnect even if the second contact has not landed yet.
                int pending=n.RescueRoll==h.Root?0:n.FizzRoll==h.Root?1:
                    n.DodgeRoll==h.Root?2:n.KickRoll==h.Root?3:-1;
                if(pending>=0) followUps[pending]++;
                bool receipt=n.Transferred(h) || n.BonusRoll==h.Root || pending>=0;
                if(receipt || legacy || dealt%241==0) {
                    int played=h.Drawn;
                    h.Drawn=0;
                    bool accepted=n.Valid(s);
                    Check(accepted==!receipt,$"card receipt key={key} actor={owner} seed={i} legacy={legacy} "+
                        $"draw={played} root={h.Root} receipt={receipt} accepted={accepted}");
                    if(legacy) older++; else if(receipt) bound++;
                    h.Drawn=played;
                }
                if(dealt%241==0) {
                    int expected=h.Drawn;
                    h.Drawn=-1; Check(!n.Valid(s),"negative card");
                    h.Drawn=C.SuitBase+1; Check(!n.Valid(s),"suit as draw");
                    h.Drawn=kit.Items[0]+1; Check(!n.Valid(s),"trait as draw");
                    h.Drawn=expected;
                    var copy=Wire.Decode<Frame>(Wire.Encode(s));
                    Check(copy.Night.Valid(copy) && copy.Latest.Drawn==expected,"draw reconnect");
                    snapshots++;
                }
                dealt++;
            }
        }
        Check(counts[1]>0 && counts[2]>0 && counts[3]>0 && forms>0 && openers>0 && allies>0,"draw coverage");
        Check(older>0 && (runs<100 || bound>0),"old host and weapon receipt coverage");
        if(runs>=100) Check(Array.TrueForAll(followUps,v=>v>0),
            "rescue, refill, dodge and kick coverage "+string.Join("/",followUps));
        Console.WriteLine($"HAND_OK runs={3*runs} prior=18 cards={dealt} names={seen.Count} chances={counts[1]}/{counts[2]}/{counts[3]} forms={forms} recipes={menus} ults={openers} doubles={doubles} allies={allies} other={untouched} wire={snapshots} legacy={older} bound={bound} followUps={string.Join("/",followUps)}");
    }
}
