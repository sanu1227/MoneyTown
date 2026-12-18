namespace Sillyeok
{
    // Everything is already on the common fight clock. A slow client can miss
    // a frame and still identify exactly who is answering whom on the next one.
    public readonly struct Chorus
    {
        public readonly int Count,Leader,Started,Members;
        Chorus(int count,int first,int at,int members)
        {
            Count=count;
            Leader=first;
            Started=at;
            Members=members;
        }

        public static Chorus Read(Frame game,int cue,float tick)
        {
            if(game==null || game.Phase!=Phase.Fight || cue<1 || cue>Roster.Cheers.Length) return default;
            int count=0,first=-1,at=0,members=0;
            for(int i=0;i<game.Count;i++) {
                var p=game.Players[i];
                float age=tick-p.CheerAt;
                if(p.Cheer!=cue || age<0 || age>=Frame.CheerTicks) continue;
                if(first==-1) first=i;
                if(p.CheerAt>at) at=p.CheerAt;
                count++;
                members|=1<<i;
            }
            return new Chorus(count,first,at,members);
        }
    }
}
