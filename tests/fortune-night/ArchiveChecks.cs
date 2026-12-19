using System;
using System.IO;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    static void Archive()
    {
        string directory=Directory.CreateTempSubdirectory("night-check-").FullName;
        string file=Path.Combine(directory,NightArchive.Name);
        var archive=new NightArchive(directory);
        var second=new NightArchive(directory);
        var routes=new NightRoutes(812);
        int maxBytes=0;
        Check(archive.Writable && archive.Book.Valid() && archive.Book.Shifts==0 && !archive.SetPin(1),"empty");
        Frame last=null;
        for(int i=0;i<12;i++) {
            var game=Match.ForNight(Seed(i+100),Heroes(4),routes.Next(),archive.Book.Shelf);
            var s=game.State;
            var n=s.Night;
            while(s.Phase!=Phase.Result) {
                if(s.Phase==Phase.Draw) {
                    var copy=Wire.Decode<Frame>(Wire.Encode(s));
                    Check(copy.Night.Valid(copy),"wire opening");
                    var trial=new Match.NightOdds(copy).Trial(9234);
                    Check(trial.State.Team==s.Team && trial.State.Charge==s.Charge &&
                        trial.State.Night.Status.Select(st=>st.Shield).SequenceEqual(n.Status.Select(st=>st.Shield)),
                        "forecast did not use public setup");
                }
                game.NextNightBeat();
                if(s.Phase==Phase.Replay && n.Boss) {
                    var raw=Wire.Encode(s);
                    maxBytes=Math.Max(maxBytes,Wire.Utf8.GetByteCount(raw));
                    var frame=Wire.Decode<Frame>(raw);
                    Check(frame.Night.Valid(frame),"wire recap");
                    if(i!=2 || n.Settled==6) {
                        Check(archive.Settle(frame,2),"settlement "+i+"/"+n.Settled);
                        Check(!second.Settle(frame,2),"duplicate after reload");
                        int marks=6*i+n.Settled;
                        Check(archive.Book.Shifts==marks && second.Book.Shifts==marks,"payout count");
                        Check(NightCatalog.Bits(archive.Book.Shelf)==1+NightBook.Deliveries.Count(t=>t<=marks),
                            "delivery schedule");
                    }
                }
            }
            last=s;
            Check(!archive.Settle(s,2) && archive.Book.Completed==i+1,"duplicate ending");
            if(i==4) Check(archive.Book.Bosses==30,"five-night book");
        }
        var saved=new NightArchive(directory);
        Check(saved.Book.Shifts==72 && saved.Book.Shelf==31 && saved.Book.Wall.Length>0 &&
            saved.Book.Found>=60 && saved.Book.NextGoal==0 && saved.Book.Badges!=0,"reload");
        int badge=Enumerable.Range(1,16).First(j=>(saved.Book.Badges&(1<<(j-1)))!=0);
        Check(saved.SetPin(badge) && new NightArchive(directory).Book.Pin==badge,"wear");
        File.WriteAllText(file,"{bad");
        saved.Reload();
        Check(saved.State==NightFile.Backup && saved.Book.Shifts==72,"backup");
        Check(saved.SetPin(badge) && File.ReadAllText(file+".bak").StartsWith("{\"Version\""),"preserve backup");
        using(var gate=new FileStream(file+".lock",FileMode.OpenOrCreate,FileAccess.Write,FileShare.None))
            Check(!saved.SetPin(0) && saved.State==NightFile.Busy,"locked");
        var damaged=NightBook.Blank(); damaged.Shelf=31;
        Check(!damaged.Valid(),"impossible unlocks");
        damaged=NightBook.Blank(); damaged.Visits=null;
        Check(!damaged.Valid(),"null pages");
        File.WriteAllText(file,"{\"Version\":999}");
        saved.Reload();
        Check(!saved.Writable && !saved.Settle(last,2) && File.ReadAllText(file)=="{\"Version\":999}","newer");
        File.WriteAllText(file,"bad"); File.WriteAllText(file+".bak","bad");
        saved.Reload(); Check(!saved.Writable && !saved.SetPin(0),"two damaged copies");
        foreach(var name in new[]{file,file+".bak",file+".lock"}) File.Delete(name);
        Directory.Delete(directory);
        Check(maxBytes<26000,"frame budget");
        Console.WriteLine($"Archive OK · 72 shifts · 30 bosses · recovery, old snapshots, versions, locks · max frame {maxBytes} bytes");
    }
}
