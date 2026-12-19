extern alias before;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Old = before::Sillyeok;
using Sillyeok;

// Quick matches predate the expedition fields. If only one revision declares
// one of these fields, omit exactly its empty default. A stray effect, a null
// array, any other new field or a change to a shared field still fails parity.
var resolver=new DefaultJsonTypeInfoResolver();
resolver.Modifiers.Add(info=>{
    Type other=info.Type==typeof(Frame)?typeof(Old.Frame):
        info.Type==typeof(Old.Frame)?typeof(Frame):
        info.Type==typeof(Impact)?typeof(Old.Impact):
        info.Type==typeof(Old.Impact)?typeof(Impact):null;
    if(other==null) return;
    foreach(var field in info.Properties) {
        if(other.GetField(field.Name)!=null) continue;
        if(other.Name=="Frame" && field.Name=="Expeditions")
            field.ShouldSerialize=(_,value)=>value is not Array { Length:0 };
        if(other.Name=="Impact" && field.Name is "Source" or "Blocked" or "Overflow" or "Original" or "Raw" or "Aid")
            field.ShouldSerialize=(_,value)=>value is not 0;
    }
});
var options=new JsonSerializerOptions {
    IncludeFields=true, IgnoreReadOnlyProperties=true, TypeInfoResolver=resolver
};
var left=new ArrayBufferWriter<byte>();
var right=new ArrayBufferWriter<byte>();
using var first=new Utf8JsonWriter(left);
using var second=new Utf8JsonWriter(right);
int samples=int.Parse(args[0]),orders=0,games=0,rounds=0,wins=0,hits=0,stickers=0;
int frames=0,presses=0,reactions=0,mask=0,seen=0,verbs=0,cues=0;
if(Old.Match.RoundOdds.Trials!=Match.RoundOdds.Trials) throw new Exception("Forecast sample count changed");

void Compare<A,B>(A a,B b,string what) {
    left.ResetWrittenCount();
    right.ResetWrittenCount();
    first.Reset(left);
    second.Reset(right);
    JsonSerializer.Serialize(first,a,options);
    JsonSerializer.Serialize(second,b,options);
    first.Flush();
    second.Flush();
    if(!left.WrittenSpan.SequenceEqual(right.WrittenSpan))
        throw new Exception(what+" fields differ");
}

IEnumerable<int[]> Orders(int[] team,int count,int used=0) {
    if(count==team.Length) { yield return (int[])team.Clone(); yield break; }
    for(int hero=0;hero<4;hero++) {
        if((used&(1<<hero))!=0) continue;
        team[count]=hero;
        foreach(var next in Orders(team,count+1,used|(1<<hero))) yield return next;
    }
}

for(int n=2;n<=4;n++)
foreach(var team in Orders(new int[n],0)) {
    orders++;
    for(int sample=0;sample<samples;sample++)
    foreach(bool payback in new[]{false,true}) {
        // A room with one older guest omits Payback. Check both tables
        // with the very same seed, team and commands across the two builds.
        uint seed=unchecked((uint)(orders+60*sample)*2654435761u);
        var previous=Old.Match.ForRoom(seed,(int[])team.Clone(),payback);
        var current=Match.ForRoom(seed,(int[])team.Clone(),payback);
        var a=previous.State;
        var b=current.State;
        try {
            while(true) {
                Compare(a,b,"Frame");
                frames++;
                if(b.Phase==Phase.Result) break;
                if(b.Now>20000) throw new Exception("No result");
                if(b.Phase==Phase.Draw && b.Age==0) {
                    Compare(Old.ActionOdds.ForTeam(a.Rule),ActionOdds.ForTeam(b.Rule),"Action odds");
                    Compare(new Old.Match.RoundOdds(a).Simulate(),new Match.RoundOdds(b).Simulate(),"Forecast");
                    mask|=1<<b.Rule;
                    rounds++;
                }
                if(b.Latest?.At==b.Now) hits++;
                // Some consecutive commands must be declined during cooldown.
                for(int i=0;i<n;i++) {
                    int time=b.Now+5*i+sample;
                    if(time%13<2) {
                        int verb=1+time%8;
                        bool accepted=previous.Press(i,verb);
                        if(accepted!=current.Press(i,verb)) throw new Exception("Press changed");
                        if(accepted) { presses++; verbs|=1<<(verb-1); }
                    }
                    if(time%53<2) {
                        int cue=1+time%4;
                        bool accepted=previous.React(i,cue);
                        if(accepted!=current.React(i,cue)) throw new Exception("Reaction changed");
                        if(accepted) { reactions++; cues|=1<<(cue-1); }
                    }
                }
                previous.Tick();
                current.Tick();
            }
            Compare(new Old.BingoView(a.Bingo),new BingoView(b.Bingo),"Bingo");
            for(int i=0;i<n;i++) {
                int flags=Keepsakes.Earned(b,i);
                if(Old.Keepsakes.Earned(a,i)!=flags) throw new Exception("Sticker award changed");
                seen|=flags;
                stickers++;
            }
        } catch(Exception e) {
            Console.Error.WriteLine($"Team {string.Join(',',team)} sample={sample} payback={payback} tick={b.Now}");
            throw new InvalidOperationException("Gameplay mismatch",e);
        }
        games++;
        if(b.Won) wins++;
    }
    if(orders%12==0) Console.WriteLine($"PARITY orders={orders} games={games} rounds={rounds} frames={frames}");
}
// Even the first sample must reach all rules, stickers, gestures and reactions.
if(orders!=60 || games!=120*samples || hits==0 || rounds<games || verbs!=0xff || cues!=0xf ||
    mask!=0x3ff || seen!=(1<<Keepsakes.Count)-1 || stickers!=384*samples)
    throw new Exception("Incomplete run");
Console.WriteLine($"PARITY_OK orders={orders} games={games} wins={wins} rounds={rounds} frames={frames} hits={hits} "+
    $"presses={presses} reactions={reactions} seats={stickers} ruleMask={mask:X} stickerMask={seen:X} "+
    $"verbMask={verbs:X} cueMask={cues:X}");
