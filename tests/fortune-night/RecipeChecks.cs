using System;
using System.Collections.Generic;
using System.Linq;
using Sillyeok;
using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRecipe;

internal static partial class NightChecks
{
    // Select actual ordinary turns, with their original crew, HP and item rolls.
    // The two bonus takes require the 1/128 face itself and a real 16 HP change.
    static void CastMenus(int runs)
    {
        int[] best=new int[R.Count+6];
        string[] shots=new string[best.Length];
        int tested=0;
        for(int i=0;i<runs;i++) {
            uint seed=(uint)(1560023+i);
            bool boss=i>=5000;
            int zone=10+i%20;
            var p=boss?PracticeRound.BossTrial(seed,0,new NightRoutes(seed^0x1a67e6d3u).Next(),1,true):
                PracticeRound.StreetTrial(seed,0,zone,1,true);
            var s=p.State;
            if(boss) zone=s.Night.Zone;
            if(!s.Night.Kits.Any(k=>R.Id(k)>=0 && (!boss || R.Id(k)==32 || R.Id(k)==30 || R.Id(k)==11))) continue;
            tested++;
            int start=-1,id=-1;
            while(s.Phase!=Phase.Result) {
                if(s.Picking && id!=s.Turn.Id) {
                    start=s.Now; id=s.Turn.Id;
                    p.Stamp(id,5+id%4);
                }
                p.Tick();
                if(start<0 || s.Turn.Step!=TurnStep.Landing && s.Phase!=Phase.Replay) continue;
                int stub=s.Turn.Stub;
                if(stub>0 && stub<TurnTable.Tickets && TurnTable.Kind(stub)==Surprise.Normal)
                foreach(var h in s.Hits) {
                    if(h.At<=start || !R.Is(h.Drawn-1)) continue;
                    int item=h.Drawn-1-R.Start;
                    var effects=s.Hits.Where(a=>a.Root==h.Root && a.Source==h.Drawn && a.At>h.At).ToArray();
                    int raw=effects.Sum(a=>Math.Abs(a.Raw));
                    int hits=effects.Count(a=>a.Delta!=0);
                    int score=1+hits*180+raw+(h.To!=h.From?12:0)+(h.Delta!=0?20:0)+
                        (h.From==item%4?33:0)+(h.Tape==0?40:0)+(h.At-start<100?50:0);
                    string comment=$"{R.Names[item]}   {effects.Length} hits   {raw} raw";
                    void Offer(int index) {
                        if(best[index]>=score) return;
                        best[index]=score;
                        shots[index]=$"new Stop({seed},{zone},{id},{h.From}{(boss?",true":"")}), // {comment}";
                    }
                    if(!boss) {
                        if(item!=32 || raw<16) Offer(item);
                    } else if(item==32) {
                        foreach(var a in effects) if(a.Raw==-16 && a.Original==a.To && a.Delta==-16)
                            Offer(a.To<0?R.Count:R.Count+1);
                    } else if(item==30) {
                        foreach(var a in effects) if(a.Original==a.To && a.Raw==a.Delta) {
                            if(a.Raw==-8 && a.To<0) Offer(R.Count+2);
                            if(a.Raw==-2 && a.To==h.From) Offer(R.Count+3);
                        }
                    } else if(item==11 && effects.Length==2 && effects[0].Overflow>0 && effects[1].Delta<0 &&
                        (effects[0].To<0)!=(effects[1].To<0)) Offer(effects[1].To<0?R.Count+4:R.Count+5);
                }
                start=-1;
            }
            if(i>=5000 && best.All(x=>x>0)) break;
        }
        foreach(var row in shots) Console.WriteLine(row??"Missing order");
        Check(shots.All(x=>x!=null),"all secret menu casts");
        Console.WriteLine($"CAST_MENU_OK trials={tested} scenes={shots.Length}");
    }

    static void RecipeTable()
    {
        var pairs=new int[R.Count];
        for(int a=-1;a<C.FormBase;a++) for(int b=-1;b<C.FormBase;b++) {
            int id=R.Pair(a,b);
            bool compatible=a>=0 && b>=0 && a%14>=3 && a%14<=5 && b%14>=3 && b%14<=5 &&
                a/14==b/14 && a!=b;
            Check((id>=0)==compatible && id==R.Pair(b,a),"two distinct skills of one family");
            if(id<0) continue;
            pairs[id]++;
            Check(R.First(id)==Math.Min(a,b) && R.Second(id)==Math.Max(a,b),"unordered ingredients");
            int code=R.Start+id;
            Check(R.Is(code) && C.Label(code)==R.Names[id] && C.Info(code)==R.Details[id],"menu labels");
            var k=new NightKit();
            k.Items[1]=a/14*14+1;
            k.Items[2]=a; k.Items[3]=b;
            Check(k.FormSlot==2 && k.CardCode(2,true)==C.FormBase+k.Form &&
                k.CardCode(3,true)==code && k.CardCode(3,false)==b,"both unlocks fit");
            k.Used=R.Flag;
            Check(k.CardCode(3,true)==b && k.CardCode(2,true)==C.FormBase+k.Form,"menu first");
            k.Used=NightKit.FormFlag;
            Check(k.CardCode(3,true)==code && k.CardCode(2,true)==a,"weapon first");
            k.Used|=R.Flag;
            Check(k.CardCode(2,true)==a && k.CardCode(3,true)==b,"return to ordinary hand");
        }
        Check(pairs.All(amount=>amount==2) && R.Names.Distinct().Count()==48 &&
            R.Details.Distinct().Count()==48 && !R.Is(R.Start-1) && !R.Is(R.End+1),"unique menu");
        var weights=new NightKit { Support=7 };
        int total=0;
        for(int f=0;f<16;f++) total+=weights.Weight(f)*weights.Weight(f);
        Check(total*35==12*70*70,"family match is 12/35");
    }

    static void RecipeRuns(int runs)
    {
        RecipeTable();
        Check(runs>=1 && runs<=5000,"menu sample count");
        int owners=0,eligible=0,eaten=0,party=0,withForm=0,seenBoth=0,first=0,after=0,hits=0,triggers=0;
        int tape=0,dupe=0,transfers=0,wire=0,good=0,bad=0;
        int[] all=new int[R.Count], fired=new int[R.Count],actors=new int[4];
        for(int size=2;size<=4;size++) for(int i=0;i<runs;i++) {
            uint seed=Seed(580100+i);
            var match=Match.ForNight(seed,Heroes(size),new NightRoutes(seed).Next()).WithTurns(false,i%6);
            var s=match.State;
            var n=s.Night;
            int key=-1,at=-1,used=0;
            while(s.Phase!=Phase.Result) {
                match.NextNightBeat();
                if(key!=n.Key) {
                    key=n.Key; used=0;
                    for(int a=0;a<size;a++) {
                        var k=n.Kits[a];
                        actors[a]=R.Id(k);
                        if(key<7) Check(actors[a]==-1,"no early menu");
                        if(actors[a]>=0) Check(k.FormSlot!=3,"no collision with weapon");
                    }
                }
                var h=s.Latest;
                if(h==null || h.At==at || h.At!=s.Now) continue;
                at=h.At;
                if(R.Is(h.Drawn-1)) {
                    int id=h.Drawn-1-R.Start, seat=h.From;
                    var k=n.Kits[seat];
                    Check(id==actors[seat] && key>=7 && h.Order==0 && h.Partner==-1 &&
                        (k.Used&R.Flag)!=0 && (k.Fired&R.Flag)!=0 && k.CardCode(3,true)==k.Items[3],
                        "menu replaces second skill on first use");
                    Check((used&(1<<seat))==0,"no duplicate menu this fight");
                    used|=1<<seat;
                    if((k.Used&NightKit.FormFlag)!=0) after++; else first++;
                    if(h.Double) dupe++;
                    if(h.Tape>0) tape++;
                    if(fired[id]==0 || triggers%227==0) {
                        Check(n.Valid(s),"valid order");
                        var copy=Wire.Decode<Frame>(Wire.Encode(s));
                        Check(copy.Night.Valid(copy) && copy.Latest.Drawn==h.Drawn,"reconnect result");
                        copy.Night.Kits[seat].Used&=~R.Flag;
                        Check(!copy.Night.Valid(copy),"unplayed menu");
                        int code=h.Drawn;
                        h.Drawn=R.Start+1+(id+1)%R.Count;
                        Check(!n.Valid(s),"wrong department");
                        h.Drawn=code; n.Recipes=false;
                        Check(!n.Valid(s),"no menus in legacy rooms");
                        n.Recipes=true;
                        Check(n.Valid(s),"restored order");
                        wire++;
                    }
                    fired[id]++; triggers++;
                }
                if(h.From>=0 && (used&(1<<h.From))!=0 && h.Drawn-1==n.Kits[h.From].Items[3]) seenBoth++;
                if(R.Is(h.Source-1)) {
                    Check(n.Valid(s),"menu continuation is legal");
                    if(h.Cause==Technique.NightSpecial) transfers++;
                    hits++;
                    if(h.Source-1==R.Start+32 && h.Raw<=-16) { if(h.Original==-1) good++; else bad++; }
                }
            }
            bool served=false;
            foreach(var k in n.Kits) {
                owners++;
                int id=R.Id(k);
                if(id<0) { Check((k.Fired&R.Flag)==0,"no forged menu"); continue; }
                eligible++; all[id]++; served=true;
                if((k.Fired&R.Flag)!=0) { eaten++; if((k.Fired&NightKit.FormFlag)!=0) withForm++; }
            }
            if(served) party++;
        }
        Console.WriteLine($"MENU_OK runs={3*runs} party={party} eligible={eligible}/{owners} fired={eaten} alsoForm={withForm} all={all.Count(x=>x>0)} kinds={fired.Count(x=>x>0)}");
        Console.WriteLine($"MENU_EFFECTS triggers={triggers} before={first} after={after} regular={seenBoth} hits={hits} wake={transfers} tape={tape} doubles={dupe} lucky={good} unlucky={bad} wire={wire}");
        if(runs>=1000) Check(all.Min()>0 && fired.Min()>0 && tape>0 && dupe>0 && seenBoth>0 && after>0 && transfers>0,
            "menu interaction coverage");
    }
}
