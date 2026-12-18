using System;
using System.Collections.Generic;
using Sillyeok;

static class ChainNoteChecks
{
    static void Check(bool valid,string detail)
    {
        if(!valid) throw new InvalidOperationException("Chain note: "+detail);
    }

    public static void Examples()
    {
        var a=new Impact{Root=15,Cause=Technique.Drum,Order=0,From=-1,To=1,Delta=-4};
        var b=new Impact{Root=15,Cause=Technique.Echo,Order=1,From=-1,To=1,Delta=-2};
        var c=new Impact{Root=15,Cause=1,Order=2,From=1,To=0,Delta=2};
        var d=new Impact{Root=15,Cause=2,Order=3,From=0,To=1,Delta=-4};
        var list=new[]{new Impact{Root=14},a,b,c,d};
        Check(ChainNotes.Sources(list,1)==0 && ChainNotes.Sources(list,2)==1 &&
            ChainNotes.Sources(list,3)==3 && ChainNotes.Sources(list,4)==4,"both beats and a later seal");
        var note=ChainNotes.Explain(c,3);
        Check(note.Contains("1·2타") && note.Contains("응급처치"),"both beats named");
        c.To=2; c.Delta=0;
        Check(ChainNotes.Explain(c,ChainNotes.Sources(list,3))==note,"before contact no recipient or amount");
        b.To=0;
        Check(ChainNotes.Sources(list,3)==1,"first beat even when the next lands elsewhere");
        a.To=0; b.To=1;
        Check(ChainNotes.Sources(list,3)==2,"second beat only");
        b.Delta=0;
        Check(ChainNotes.Sources(list,3)==0 && ChainNotes.Explain(c,0)==null,"zero is not damage");
        c.Cue=SealCue.Twin;
        Check(ChainNotes.Sources(list,3)==1 && ChainNotes.Explain(c,1).Contains("쌍도장"),
            "event overrides ordinary trigger");
        Check(ChainNotes.Sources(new[]{b,c},1)==0,"don't guess a missing first hit");
        a.Root=14;
        Check(ChainNotes.Sources(list,3)==0,"never point outside the chain");
    }

    public static bool Read(IReadOnlyList<Impact> list,int i)
    {
        var hit=list[i];
        int mask=ChainNotes.Sources(list,i);
        string text=ChainNotes.Explain(hit,mask);
        if(hit.Order==0) {
            Check(mask==0 && text==null,"ordinary first action");
            return false;
        }
        Check(mask>0 && mask<(1<<hit.Order) && !string.IsNullOrEmpty(text),"only earlier public contacts");
        for(int j=0;j<hit.Order;j++) if((mask&(1<<j))!=0) {
            var prior=list[i-hit.Order+j];
            Check(prior.Root==hit.Root && prior.Order==j && prior.At<hit.At,"same real chain");
        }
        return true;
    }
}
