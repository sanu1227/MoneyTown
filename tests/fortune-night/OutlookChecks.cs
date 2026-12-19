using System;
using Sillyeok;
using C=Sillyeok.NightCatalog;

internal static partial class NightChecks
{
    // Count every continuation independently of the closed forms used in the UI.
    static void CheckOutlook()
    {
        int states=0,branches=0;
        for(int family=0;family<16;family++) {
            var k=new NightKit();
            Array.Fill(k.Items,-1);
            k.Items[0]=family*14;
            k.Support=(family+5)%16;
            k.Items[1]=k.Support*14+1;
            int weights=0;
            for(int f=0;f<16;f++) weights+=k.Weight(f);
            Check(weights==NightOutlook.Tickets,"ticket total");
            for(int weapon=0;weapon<16;weapon++) {
                k.Items[1]=weapon*14+1;
                for(int first=0;first<16;first++) {
                    k.Items[2]=first*14+3;
                    int successes=0;
                    var before=new NightOutlook(k);
                    for(int second=0;second<16;second++) {
                        k.Items[3]=second*14+4;
                        int probability=new NightOutlook(k).Form;
                        Check(probability==(k.Form<0?0:70),"settled form");
                        if(k.Form>=0) successes+=k.Weight(second);
                    }
                    k.Items[3]=-1;
                    Check(successes==before.Form && before.Next==4,"second skill");
                }
            }
            (int pairs,int triples,int total) Walk(int slot) {
                int pairs=0,triples=0,total=0;
                var before=new NightOutlook(k);
                if(slot==10) {
                    Check(before.Mixed==(NightMix.Code(k)>=0?1:0) && before.Pair==(k.Pieces>=2?1:0) && before.Triple==(k.Pieces==3?1:0),"all gear drawn");
                    branches++;
                    return (k.Pieces>=2?1:0,k.Pieces==3?1:0,1);
                }
                for(int f=0;f<16;f++) {
                    k.Items[slot]=14*f+C.Kind(slot);
                    var child=Walk(slot+1);
                    pairs+=child.pairs*k.Weight(f);
                    triples+=child.triples*k.Weight(f);
                    total+=child.total*k.Weight(f);
                    k.Items[slot]=-1;
                }
                Check(before.Mixed==total-pairs && before.Pair==pairs && before.Triple==triples && before.Denominator==total,"equipment completion");
                states++;
                return (pairs,triples,total);
            }
            Walk(7);
            k.Items[4]=family*14+6;
            k.Items[5]=family*14+8;
            Check(NightOutlook.Remaining(k,6,family)==1 && NightOutlook.Remaining(k,6,k.Support)==3,"remaining variants");
        }
        Console.WriteLine($"Outlooks passed · {branches} complete outfits · {states} partial outfits · all skill pairs");
    }
}
