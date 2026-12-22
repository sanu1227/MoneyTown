using Sillyeok;

static class ShelfChecks
{
    static void Require(bool ok,string reason)
    {
        if(!ok) throw new Exception("Local film shelf: "+reason);
    }

    static SavedPlay Copy(SavedPlay source) => Wire.Decode<SavedPlay>(Wire.Encode(source));

    static void CheckFinishes()
    {
        int cases=0,chains=0,instant=0;
        foreach(uint seed in new uint[]{1,2,3,6,8,12,15,177,3571,10300,6360062,1070173,2929798,2439804,0x31415927u}) {
            var round=new PracticeRound(seed,0,turns:true);
            var s=round.State;
            int guard=25000;
            while(s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking) round.Stamp(s.Turn.Id,5);
                round.Tick();
            }
            Require(guard>0,"turn match ended");
            var scene=Moment.Finish(s);
            var clip=SavedPlay.Take(s,0,scene,scene.Hits.Count-1);
            Require(clip!=null && Copy(clip).Valid() && clip.Scene.Hits[clip.Mark].At==s.Latest.At,
                "save deciding contact "+seed);
            cases++;
            if(scene.Hits.Count>1) chains++;
            int expected=seed==10300?BlackTicket.Fired:seed==3571?BlackTicket.Finish:
                seed==177?Moment.Timeout:0;
            Require(Copy(clip).Verdict==expected,"preserve ruling in saved replay "+seed);
            var modified=Copy(clip);
            modified.Verdict=999;
            Require(!modified.Valid(),"invalid ticket");
            modified.Verdict=scene.Hits[0].To<0?BlackTicket.Fired:BlackTicket.Finish;
            Require(!modified.Valid(),"wrong side or no verdict");
            modified.Verdict=0;
            Require(modified.Valid(),"legacy replay without ticket");
            if(BlackTicket.Ends(s.Turn.Stub)) instant++;
        }
        Require(chains>0 && instant==2,"follow-ups and forced finishes");
        Console.WriteLine($"FINAL REPLAY PASS | {cases} saved, {chains} chains, {instant} instant tickets");
    }

    public static void Run()
    {
        CheckFinishes();
        var archive=new List<SavedPlay>();
        int scenes=0;
        for(int n=2;n<=4;n++) {
            var cast=Enumerable.Range(0,n).Select(i=>(i+2)%4).ToArray();
            for(uint seed=1;seed<=64;seed++) {
                var match=new Match(seed*81203u,cast);
                while(match.State.Phase!=Phase.Result) match.Tick();
                var result=match.State;
                foreach(var moment in result.Moments.Concat(result.Incidents??Array.Empty<Moment>())) {
                    var clip=SavedPlay.Take(result,n-1,moment,moment.Hits.Count-1);
                    Require(clip!=null && clip.Mark==moment.Hits.Count-1 && !ReferenceEquals(clip.Scene,moment),"real clip");
                    var played=Copy(clip);
                    var view=played.Scene.View(played.Cast());
                    played.Scene.Place(view,played.Mark);
                    Require(played.Valid() && played.SameCut(clip) && view.Players[n-1].Hero==cast[n-1] &&
                        view.Team==moment.Team && view.Enemy==moment.Enemy &&
                        view.Players[0].X==moment.Feet[played.Mark*2*n],"round trip");
                    scenes++;
                    if(archive.Count<=ClipShelf.Limit) archive.Add(clip);
                }
            }
        }
        var good=archive[0];
        foreach(var change in new Action<SavedPlay>[]{
            c=>c.Heroes[0]=c.Heroes[1], c=>c.Seat=-1, c=>c.UtcTicks=long.MaxValue,
            c=>c.Scene.Rule=-1, c=>c.Scene.Stage=3, c=>c.Scene.MaxEnemy=0, c=>c.Stamps[0]=6,
            c=>c.Scene.Hits[0].From=9, c=>c.Scene.Hits[0].Root=int.MaxValue,
            c=>c.Scene.Hits[0].At=int.MaxValue, c=>c.Scene.Hits[0].Order=2, c=>c.Scene.Hits[0].Focus=2,
            c=>c.Scene.Hits[0].ChargeBefore=12, c=>c.Scene.Hits[0].Cause=99, c=>c.Scene.Hits[0].Delta=100,
            c=>c.Scene.Hits[0].Cue=(SealCue)12, c=>c.Scene.Feet[0]=int.MaxValue,
            c=>c.Mark=c.Scene.Hits.Count, c=>c.Scene.Hits.Clear(), c=>c.Heroes=null, c=>c.Scene=null
        }) {
            var broken=Copy(good);
            change(broken);
            Require(!broken.Valid(),"reject out of bounds or broken scene");
        }

        string temp=Path.Combine(Path.GetTempPath(),"festival-shelf-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try {
            string file=Path.Combine(temp,"plays.json");
            File.Copy(Path.Combine(AppContext.BaseDirectory,"fixtures","plays-v1.json"),file);
            var previous=new ClipShelf(temp);
            Require(previous.Count==1 && previous[0].Mark==2 && previous[0].Heroes[0]==2 &&
                previous[0].Scene.Hits[2].At==296,"version one fixture");
            File.Delete(file);
            var shelf=new ClipShelf(temp);
            Require(shelf.Writable && shelf.Count==0 && !File.Exists(file),"empty list is lazy");
            Require(shelf.Add(good)==ShelfWrite.Ok && shelf.Add(Copy(good))==ShelfWrite.Already,"save once");
            Require(shelf.Remove(1)==ShelfWrite.Invalid,"no out-of-range removal");
            var stale=new ClipShelf(temp);
            Require(shelf.Add(archive[1])==ShelfWrite.Ok,"next clip");
            Require(stale.Remove(0)==ShelfWrite.Changed && stale.Count==2,"stale list");
            using(var gate=new FileStream(file+".lock",FileMode.Open,FileAccess.Write,FileShare.None)) {
                Require(shelf.Remove(0)==ShelfWrite.Failed && shelf.Count==2,"concurrent writer");
            }
            File.WriteAllText(file+".tmp","aborted");
            Require(new ClipShelf(temp).Count==2,"ignore abandoned temporary");
            File.WriteAllText(file,"{\"Version\":1,\"Items\":[");
            shelf.Reload();
            Require(shelf.State==ShelfState.Recovered && shelf.Count==1 && shelf[0].SameCut(good),"recover backup");
            string backup=File.ReadAllText(file+".bak");
            Require(shelf.Add(archive[1])==ShelfWrite.Ok && File.ReadAllText(file+".bak")==backup,"repair keeps backup");
            Require(shelf.Remove(0)==ShelfWrite.Ok && new ClipShelf(temp).Count==1,"delete survives reboot");
            for(int i=1;i<ClipShelf.Limit;i++) Require(shelf.Add(archive[i])==ShelfWrite.Ok,"fill "+i);
            Require(shelf.Add(archive[ClipShelf.Limit])==ShelfWrite.Full && new ClipShelf(temp).Count==ClipShelf.Limit,"full never evicts");
            Require(shelf.Add(archive[ClipShelf.Limit],-2)==ShelfWrite.Invalid,"invalid replacement");
            var other=new ClipShelf(temp);
            var keep=shelf[2];
            var removed=shelf[3];
            Require(shelf.Add(archive[ClipShelf.Limit],3)==ShelfWrite.Ok && shelf.Count==ClipShelf.Limit &&
                shelf[3].SameCut(keep) && shelf[0].SameCut(archive[ClipShelf.Limit]) &&
                !Enumerable.Range(0,shelf.Count).Any(i=>shelf[i].SameCut(removed)),"only the confirmed clip replaced");
            Require(other.Add(archive[ClipShelf.Limit],4)==ShelfWrite.Changed,"no stale replacements");
            string raw=File.ReadAllText(file);
            Require(!new[]{"Name","Ticket","Run","Room","Code","Seed","Address"}.Any(raw.Contains),"no credentials or identity");
            File.WriteAllText(file,"{\"Version\":2,\"Items\":[]}");
            shelf.Reload();
            Require(shelf.State==ShelfState.Newer && shelf.Remove(0)==ShelfWrite.Blocked &&
                shelf.Add(good)==ShelfWrite.Blocked && File.ReadAllText(file).Contains("\"Version\":2"),"future version");
            File.Delete(file);
            shelf.Reload();
            Require(shelf.State==ShelfState.Recovered && shelf.Add(archive[ClipShelf.Limit],3)==ShelfWrite.Ok,"missing primary");
            File.WriteAllBytes(file,new byte[ClipShelf.MaxBytes+1]);
            File.WriteAllBytes(file+".bak",new byte[]{0xff,0xfe,0xfd});
            shelf.Reload();
            Require(shelf.State==ShelfState.Unreadable && shelf.Add(good)==ShelfWrite.Blocked,"corrupt and oversize never overwritten");
            Console.WriteLine($"SHELF PASS | {scenes} real incidents, round trips, range checks, backup, full, stale, future, invalid");
        } finally {
            foreach(string name in new[]{"plays.json","plays.json.bak","plays.json.tmp","plays.json.lock"})
                File.Delete(Path.Combine(temp,name));
            Directory.Delete(temp);
        }
    }
}
