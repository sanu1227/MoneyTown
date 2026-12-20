using System;
using System.Linq;
using Sillyeok;
using X=Sillyeok.NightTransfer;

internal static partial class NightChecks
{
    // First screen the separate passenger stream for the two 1/100000
    // tickets. No ticket is injected. Each candidate plays all 24 fights.
    static void CastTransfers()
    {
        var scenes=new string[X.Count];
        var scores=new int[X.Count];
        int attempts=0;
        void Consider(uint seed)
        {
            var p=PracticeRound.BossTrial(seed,0,new NightRoutes(seed^0x1a67e6d3u).Next(),1,true,tandems:false);
            var s=p.State; var n=s.Night; var t=s.Turn;
            attempts++;
            int guard=4000,mask=0;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"transfer choice");
                p.Tick();
                var h=s.Latest;
                if(h==null || h.At!=s.Now || TurnTable.Kind(t.Stub)!=Surprise.Normal) continue;
                if(n.Transferred(h)) mask|=1<<h.From;
                if(h.Order==0) continue;
                for(int seat=0;seat<s.Count;seat++) {
                    if((mask&(1<<seat))==0) continue;
                    var a=n.Transfer(seat);
                    if(h.Root!=a.Root) continue;
                    int id=a.Result;
                    var k=n.Kits[seat];
                    if(id>=X.Eject && h.Source!=1+X.Start+id-X.Eject) continue;
                    if(id==X.Friend && h.From!=a.Guest) continue;
                    if(id<X.Friend && !(a.Includes(2) && h.Source==k.Items[2]+1 || a.Includes(3) && h.Source==k.Items[3]+1)) continue;
                    int points=1+Math.Min(40,Math.Abs(h.Delta))+(h.Combo==0?4:0)+(h.To==h.Original?6:0)+
                        (id==X.Both && s.Hits.Any(u=>u.Root==h.Root && u.Source==k.Items[2]+1) &&
                            s.Hits.Any(u=>u.Root==h.Root && u.Source==k.Items[3]+1)?64:0);
                    if(points<=scores[id]) continue;
                    Check(n.Valid(s),"transfer scene "+id);
                    scores[id]=points;
                    scenes[id]=$"new Stop({seed},{n.Zone},{t.Id},{seat},true), // {X.Names[id]} {h.Delta} · {points}";
                }
            }
            Check(guard>0,"transfer scene duration");
        }
        for(uint seed=4070000;seed<4070400;seed++) Consider(seed);
        for(uint seed=4100000;seed<10100000 && (scores[X.Eject]<28 || scores[X.Miss]<28);seed++) {
            var bag=new DrawBag(seed^0x4a78ed51u);
            for(int j=0;j<55;j++) {
                int id=X.Outcome(bag.Pick(X.Faces));
                if(id==X.Friend) { bag.Pick(3); bag.Pick(2); }
                if(id>=X.Eject && scores[id]<28) { Consider(seed); break; }
            }
        }
        Console.WriteLine("TRANSFER SEEDS "+attempts);
        foreach(var item in scenes) Console.WriteLine(item??"MISSING");
        Check(scenes.All(item=>item!=null),"all transfer scenes");
    }
}
