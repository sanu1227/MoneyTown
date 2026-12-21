using System;
using System.IO;
using System.Linq;
using Sillyeok;

internal static partial class NightChecks
{
    // A real four-player bench rush with an extra shield from a teammate.
    // Keep this separate from the long journal sweep. A rare catch can fall
    // outside the sweep when an unrelated opening or later reward changes.
    static void CheckShieldShare()
    {
        int[] zones={2,8,11,18,23,27};
        var game=Match.ForNight(589799472u,Heroes(4),zones,31).WithTurns(false,0);
        var s=game.State;
        while(s.Phase!=Phase.Result) game.NextNightBeat();
        var hit=s.Night.DodgeLog.FirstOrDefault(d=>d.Id==37);
        Check(hit.Id==37 && hit.Result==NightDodge.Bench &&
            hit.ShieldGain>NightDodge.Guard(NightDodge.Bench)*4,"real four-person shield share above the old cap");
        var share=NightBook.Blank();
        Check(share.Record(s,0,123) && share.Valid(),"four-person shield share");
        var restored=Wire.Decode<NightBook>(Wire.Encode(share.StorageCopy()));
        Check(restored.Upgrade() && restored.Valid() &&
            restored.Stamps.Discoveries.Dodges[37].Extra==hit.ShieldGain,
            "shield share survives journal storage");
    }

    static void StampChecks()
    {
        // 0.19.0 QA journal. The twelve run IDs were replaced with simple
        // sequential IDs. No profile was read from a user's data directory.
        var fixture=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"fixtures","last-bus-v1.json"));
        string dir=Directory.CreateTempSubdirectory("night-stamps-").FullName,file=Path.Combine(dir,NightArchive.Name);
        File.WriteAllText(file,fixture);
        var saved=new NightArchive(dir);
        var b=saved.Book;
        Check(b.Valid() && b.Version==NightBook.Schema && b.Shifts==72 && b.Completed==12 && b.Escaped==9 &&
            b.Badges==45133 && b.Pin==1 && b.Wall.Length==8 && b.Stamps.AllTrips==0 &&
            b.Stamps.UnlockedCount==0 && !saved.SetTitle(1) && File.ReadAllText(file)==fixture,"upgrade in memory");
        // An interrupted rewrite leaves either the previous primary or its
        // .bak usable. A dangling partial .tmp is never a settlement.
        File.WriteAllText(file+".tmp","{\"Version\":2,\"Shifts\":23");
        saved.Reload();
        Check(saved.Book.Valid() && saved.SetPin(1) && File.ReadAllText(file+".bak")==fixture &&
            Wire.Encode(saved.Book)==Wire.Encode(b),"atomic upgrade");
        var originalBytes=File.ReadAllText(file);
        var missing=Wire.Decode<NightBook>(originalBytes);
        missing.Stamps.Discoveries.Contacts=Array.Empty<int>();
        File.WriteAllText(file,Wire.Encode(missing));
        var noHeader=new NightArchive(dir);
        Check(noHeader.State==NightFile.Backup && noHeader.Book.Shifts==72 &&
            noHeader.SetPin(1) && File.ReadAllText(file)==originalBytes && File.ReadAllText(file+".bak")==fixture,
            "an empty v9 contact header recovers without replacing a good backup");
        File.WriteAllText(file,originalBytes.Substring(0,originalBytes.Length/2));
        var retry=new NightArchive(dir);
        Check(retry.State==NightFile.Backup && retry.Book.Shifts==72 && retry.SetPin(1) &&
            File.ReadAllText(file+".bak")==fixture,"restore schema 1 backup");
        var routes=new NightRoutes(15831);
        var stamps=b.Stamps;
        int[] jobs=new int[30],contracts=new int[16],exits=new int[6],bosses=new int[6];
        int black=0,delayed=0,withheld=0,earlyGear=0,heldVisitors=0,heldMasks=0;
        var personal=new int[4]; var witnessed=new int[4];
        // Keep complete rotations of party size, seat and level.
        const int Runs=9180;
        for(int i=0;i<Runs;i++) {
            int count=2+i/6%3,seat=(i/18)%count,level=i%6;
            var game=Match.ForNight(Seed(i+1038),Heroes(count),routes.Next(),31).WithTurns(false,level);
            var s=game.State;
            var n=s.Night;
            var masks=Array.Empty<int>();
            int ranks=0,signed=0,paidBlack=0,triggered=0,paidGear=0,guests=0;
            while(s.Phase!=Phase.Result) {
                game.NextNightBeat();
                var h=s.Latest;
                if(h!=null && h.At==s.Now && NightMix.Is(h.Source-1)) triggered|=1<<h.From;
                if(h!=null && h.At==s.Now && h.From==seat && h.Combo>0)
                    ranks|=1<<(NightWork.Rank(n.Kits[seat])-1);
                if(s.Phase==Phase.Replay && n.Boss) {
                    guests=s.Turn.VisitorMask;
                    masks=(int[])s.Turn.MaskLog.Clone();
                    Check(masks.SequenceEqual(n.PaidMasks),"settled costumes");
                    Check(n.PaidVisitors==guests,"visitor receipt");
                    signed=ranks; paidBlack=s.Turn.BlackMask; paidGear=triggered;
                    Check(n.PaidMix==triggered && n.FiredMix==triggered,"gear signed by boss");
                    Check(n.SignedRanks(seat)==signed && n.PaidBlack==paidBlack,"rank receipt");
                }
                if(i<100 && n.Settled>0 && !n.Boss && s.Phase==Phase.Replay) {
                    var late=NightBook.Blank();
                    Check(late.Record(s,seat,145) && late.Valid() && late.Stamps.Black==paidBlack &&
                        late.Stamps.Contracts[NightWork.Combo(n.Kits[seat])]==signed &&
                        late.Stamps.Jobs[n.Zone]==0,"late settlement cannot spend current street");
                    int valid=0;
                    for(int j=0;j<count;j++) {
                        int index=NightMix.Code(n.Kits[j])-NightMix.Start;
                        if(index<0) continue;
                        if((paidGear&(1<<j))!=0) {
                            Check(late.Stamps.SeenGear(index,j==seat),"paid gear in delayed settlement"); valid++;
                        }
                    }
                    Check(late.Stamps.MyGear+late.Stamps.FriendsGear<=valid && n.PaidMix==paidGear,
                        "delayed settlement must not include unsaved gear");
                    Check(late.Stamps.Discoveries.Visitors==guests,"visitors after a reconnect");
                    Check(late.Stamps.Discoveries.Costumes.SequenceEqual(masks.Length==0?new int[MaskTicket.Fits]:masks),
                        "do not credit an unpaid costume after rejoin");
                    if(!s.Turn.MaskLog.SequenceEqual(masks)) heldMasks++;
                    if(s.Turn.VisitorMask!=guests) heldVisitors++;
                    if(n.FiredMix!=paidGear) earlyGear++;
                    delayed++;
                    if(s.Turn.BlackMask!=paidBlack) withheld++;
                }
                if(i%3==0 && n.Boss && s.Phase==Phase.Replay)
                    Check(b.Record(s,seat,123) && b.Valid(),"pay per leg at "+i+"/"+n.Leg);
            }
            if(i%3!=0) Check(b.Record(s,seat,123),"pay missing legs");
            if(i<5) {
                var writer=i%2==0?saved:retry;
                var second=i%2==0?retry:saved;
                Check(writer.Settle(s,seat,out var start) && start!=null && start.Shifts==72+6*i &&
                    writer.Book.Shifts==start.Shifts+6 && !second.Settle(s,seat,out var nothing) && nothing==null,
                    "two game processes only claim their own discoveries");
                var real=new NightArchive(dir);
                Check(real.Book.Stamps.Trips[level]==1 && real.Book.Escaped==b.Escaped &&
                    real.Book.Shifts==b.Shifts && real.Book.Stamps.Black==stamps.Black,"disk receipt");
                if(real.Book.Stamps.UnlockedCount>0) {
                    int title=Enumerable.Range(0,NightStamps.Titles).First(real.Book.Stamps.Unlocked)+1;
                    Check(real.SetTitle(title) && new NightArchive(dir).Book.Stamps.Title==title &&
                        !real.SetTitle(-2) && !real.SetTitle(NightStamps.Titles+1) && real.SetTitle(0),"wear and remove");
                }
            }
            for(int leg=0;leg<6;leg++) {
                jobs[n.Zones[leg]]|=(n.WorkDone>>(leg*4))&7;
                if((n.Victories&(8<<(4*leg)))!=0) bosses[level]|=1<<n.Zones[leg];
            }
            if(s.Won) exits[level]++;
            for(int j=0;j<count;j++) if((triggered&(1<<j))!=0) {
                int index=NightMix.Code(n.Kits[j])-NightMix.Start;
                (j==seat?personal:witnessed)[index/16]|=1<<(index%16);
            }
            Check(stamps.SelfGear.SequenceEqual(personal) && stamps.PeerGear.SequenceEqual(witnessed),
                "own and friends gear "+i);
            black|=s.Turn.BlackMask;
            contracts[NightWork.Combo(n.Kits[seat])]|=ranks;
            Check(b.Valid() && !b.Record(s,seat,71) && stamps.AllTrips==i+1 && stamps.Black==black &&
                stamps.Jobs.SequenceEqual(jobs) && stamps.Contracts.SequenceEqual(contracts) &&
                stamps.Exits.SequenceEqual(exits) && stamps.Bosses.SequenceEqual(bosses),"receipt "+i);
            if(i==0) {
                n.PaidRanks=1<<16; Check(!n.Valid(s),"bogus rank");
                n.PaidRanks=n.WorkRanks; n.PaidBlack=1<<12; Check(!n.Valid(s),"bogus black");
            }
        }
        Check(heldMasks>0 && heldVisitors>0 && stamps.Discoveries.Count==NightFindings.Total &&
            stamps.UnlockedCount==NightStamps.Titles && stamps.Discoveries.People==6 && stamps.Discoveries.JackpotCount==8 &&
            stamps.Discoveries.LastCases==6,"discovery board "+stamps.Discoveries.Count+" titles "+stamps.UnlockedCount+" guests "+heldVisitors+" late groups "+stamps.Discoveries.ExtraTotal+"/"+stamps.Discoveries.LateTotal);
        Check(withheld>0 && stamps.JobsDone==90 && stamps.Types==16 && stamps.Levels==64 && Enumerable.Range(0,16).All(stamps.Unlocked) && stamps.GearCount==64 && earlyGear>0 &&
            b.Completed==Runs+12 && b.Escaped==exits.Sum()+9 && b.History.Length==48,"long journal");
        foreach(Action<NightStamps> corrupt in new Action<NightStamps>[] {
            x=>x.Discoveries.Kicks=null,x=>x.Discoveries.Tunes=null,
            x=>x.Discoveries.Kicks=new CrewMemory[65],x=>x.Discoveries.Tunes=new CrewMemory[79],
            x=>x.Discoveries.Kicks[0].Turn=0,x=>x.Discoveries.Kicks[1].Start=7,
            x=>x.Discoveries.Kicks[2].Raw=91,x=>x.Discoveries.Kicks[3].Trigger=0,
            x=>x.Discoveries.Kicks[4].Other=1,x=>x.Discoveries.Kicks[5].Extra=-6,
            x=>x.Discoveries.Tunes[0].Trigger=-2,x=>x.Discoveries.Tunes[1].Weapon=4,
            x=>x.Discoveries.Tunes[2].Start=4,x=>x.Discoveries.Tunes[3].Weapons=16,
            x=>x.Discoveries.Tunes[4].Turn=12001,x=>x.Discoveries.Tunes[5].Other=x.Discoveries.Tunes[5].Owner,
            x=>x.Discoveries.Tunes[6].Extra=6,x=>x.Discoveries.Tunes[7].Raw=25,
            x=>x.Discoveries.Refills=null,x=>x.Discoveries.Refills=new CrewMemory[63],
            x=>x.Discoveries.Dodges=null,x=>x.Discoveries.Dodges=new CrewMemory[65],
            x=>x.Discoveries.Charms=null,x=>x.Discoveries.Charms=new CrewMemory[24],
            x=>x.Discoveries.Refills[0].Stage=40,x=>x.Discoveries.Refills[1].Trigger=0,
            x=>x.Discoveries.Refills[2].Extra=6,x=>x.Discoveries.Refills[3].Weapons=1,
            x=>x.Discoveries.Charms[0].Weapon=16,x=>x.Discoveries.Charms[1].Weapons=0,
            x=>x.Discoveries.Charms[2].Stage=3,x=>x.Discoveries.Charms[3].Trigger=80,
            x=>x.Discoveries.Charms[4].Extra=2,x=>x.Discoveries.Charms[5].Outcomes=64,
            x=>x.Discoveries.Dodges[0].Trigger=81,x=>x.Discoveries.Dodges[1].Extra=17,
            x=>x.Discoveries.Dodges[2].Other=-1,x=>x.Discoveries.Dodges[3].Stage=81,
            x=>x.Discoveries.Duets=null,x=>x.Discoveries.Duets=new CrewMemory[15],
            x=>x.Discoveries.Parcels=null,x=>x.Discoveries.Parcels=new CrewMemory[47],
            x=>x.Discoveries.Rescues=null,x=>x.Discoveries.Rescues=new CrewMemory[17],
            x=>x.Discoveries.Duets[0].Owner=x.Discoveries.Duets[0].Other,
            x=>x.Discoveries.Duets[1].SeenBy=0,x=>x.Discoveries.Duets[2].SeenBy=4,
            x=>x.Discoveries.Duets[3].Outcomes=0,x=>x.Discoveries.Duets[4].Result=6,
            x=>x.Discoveries.Duets[5].Weapons=1,x=>x.Discoveries.Duets[6].Stage=0,
            x=>x.Discoveries.Parcels[0].Other=0,x=>x.Discoveries.Parcels[1].To=4,
            x=>x.Discoveries.Parcels[2].Stage=114,x=>x.Discoveries.Parcels[3].Spill=1,
            x=>x.Discoveries.Parcels[4].Raw=int.MinValue,x=>x.Discoveries.Parcels[5].Delta=81,
            x=>x.Discoveries.Rescues[0].Weapon=4,x=>x.Discoveries.Rescues[1].Weapons=0,
            x=>x.Discoveries.Rescues[2].Outcomes|=32,x=>x.Discoveries.Rescues[3].Aid=4,
            x=>x.Discoveries.Rescues[4].Raw=0,x=>x.Discoveries.Rescues[5].Stage=123,
            x=>x.Discoveries.Rescues[6].Other=-1,x=>x.Discoveries.Rescues[7].Weapon=-1,
            x=>x.Discoveries.Costumes=null,x=>x.Discoveries.Costumes=new int[4],x=>x.Discoveries.Costumes[1]=1<<30,
            x=>x.Discoveries.Ribbons=null,x=>x.Discoveries.Ribbons=new RibbonMemory[63],
            x=>x.Discoveries.Ribbons[0].Gift=-1,x=>x.Discoveries.Ribbons[1].Receiver=x.Discoveries.Ribbons[1].Giver,
            x=>x.Discoveries.Ribbons[2].Result=17,x=>x.Discoveries.Ribbons[3].Outcomes=0,
            x=>x.Discoveries.Ribbons[4].SeenBy=0,x=>x.Discoveries.Ribbons[5].Zone=9,
            x=>x.Discoveries.Ribbons[6].Raw=0,x=>x.Discoveries.Ribbons[7].Delta=-81,
            x=>x.Discoveries.Ribbons[8].Route=6,x=>x.Discoveries.Ribbons[9].To=7,
            x=>x.Discoveries.SelfMenus=null,x=>x.Discoveries.PeerMenus=new int[7],
            x=>x.Discoveries.SelfMenus[1]=64,x=>x.Discoveries.PeerMenus[5]=-1,
            x=>x.Discoveries=null,x=>x.Discoveries.Burst=-1,x=>x.Discoveries.Visitors=1<<24,
            x=>x.Discoveries.SelfTape=null,x=>x.Discoveries.PeerTape=new int[5],x=>x.Discoveries.SelfTape[2]=1024,
            x=>x.Discoveries.Peers=1<<24,x=>x.Discoveries.Ordinary=x.Discoveries.Reversed=x.Discoveries.Burst=0,
            x=>x.Jobs[1]=8,x=>x.Contracts[2]=16,x=>x.Black=4096,x=>x.Title=-5,x=>x.Title=NightStamps.Titles+1,
            x=>x.SelfGear=null,x=>x.PeerGear=new int[3],x=>x.SelfGear[1]=65536,x=>x.PeerGear[2]=-1,
            x=>x.Trips[0]=-1,x=>x.Exits[1]=b.Completed+1,x=>x.Bosses[0]=1<<30,x=>x.Jobs=null,
            x=>x.Contracts=new int[15],x=>x.Exits=new int[5],x=>x.Bosses=null
        }) {
            var broken=Wire.Decode<NightBook>(Wire.Encode(b));
            corrupt(broken.Stamps);
            Check(!broken.Valid(),"damaged counter");
        }
        var savedBook=Wire.Encode(b.StorageCopy());
        int bytes=System.Text.Encoding.UTF8.GetByteCount(savedBook);
        var rebuilt=Wire.Decode<NightBook>(savedBook);
        Check(bytes<24576 && rebuilt.Upgrade() && Wire.Encode(rebuilt)==Wire.Encode(b),
            "journal fits within the 32 KiB reader with 8 KiB to spare "+bytes);
        foreach(Action<NightFindings> damage in new Action<NightFindings>[] {
            d=>d.Contacts=null, d=>d.Contacts=Array.Empty<int>(),
            d=>d.Contacts=new[]{1,0,0}, d=>d.Contacts[4]=int.MaxValue,
            d=>d.Contacts[0]=-1,d=>d.Contacts=d.Contacts.SkipLast(1).ToArray(),
            d=>d.Contacts=d.Contacts.Append(0).ToArray(),d=>d.Contacts[^1]=-1,
            d=>d.Contacts[6]=9,d=>d.Contacts[7]=int.MaxValue,d=>d.Contacts[8]=64+1,d=>d.Contacts[^1]=2,
            d=>d.Contacts[9]=13,d=>d.Kicks=new CrewMemory[64],d=>d.Tunes=new CrewMemory[80],
            d=>d.Ribbons=new RibbonMemory[64],d=>d.Charms=new CrewMemory[25]
        }) {
            var damaged=Wire.Decode<NightBook>(savedBook);
            damage(damaged.Stamps.Discoveries);
            Check(!damaged.Upgrade(),"reject truncated, impossible and competing contact encodings");
        }
        File.WriteAllText(file,savedBook);
        var completeJournal=new NightArchive(dir);
        Check(completeJournal.State==NightFile.Ready && completeJournal.Book.Valid() && completeJournal.SetTitle(48) &&
            completeJournal.SetTitle(60) && completeJournal.SetTitle(72) && completeJournal.SetTitle(84) &&
            new NightArchive(dir).Book.Stamps.Title==84 && stamps.Discoveries.RepairTeams==320 &&
            stamps.Discoveries.AllDepartments==80 && stamps.Discoveries.Machines==5,
            "full journal readable");
        CheckShieldShare();
        Console.WriteLine($"SOUVENIRS_OK entries={stamps.Discoveries.Count} fits={stamps.Discoveries.FitCount} ribbons={stamps.Discoveries.RibbonCount} held={heldMasks} bytes={bytes} teams={stamps.Discoveries.RepairTeams}");
        Check(File.ReadAllText(file+".v1.bak")==fixture,"legacy stays intact");
        // 0.21 Windows player output. Only anonymous sequential receipt IDs are kept.
        string v2=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"fixtures","last-bus-v2.json"));
        File.WriteAllText(file,v2);
        var previous=new NightArchive(dir);
        var old=previous.Book;
        Check(old.Valid() && old.Version==NightBook.Schema && old.Shifts==108 && old.Stamps.GearCount==0 &&
            old.Stamps.ClearedShifts==6 && old.Stamps.Title==6 && old.Stamps.AllTrips==6 &&
            !previous.SetTitle(13) && File.ReadAllText(file)==v2 && previous.SetTitle(6),"upgrade v2");
        Check(File.ReadAllText(file+".v2.bak")==v2 && File.ReadAllText(file+".bak")==v2 &&
            File.ReadAllText(file+".v1.bak")==fixture && previous.SetPin(1) &&
            File.ReadAllText(file+".v2.bak")==v2,"keep both originals");
        // An actual 0.30 QA settlement with artificial receipt identifiers.
        string v3=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"fixtures","last-bus-v3.json"));
        File.WriteAllText(file,v3);
        var prior=new NightArchive(dir);
        var before=Wire.Decode<NightBook>(v3);
        Check(prior.Book.Valid() && prior.Book.Version==NightBook.Schema && prior.Book.Stamps.Title==6 &&
            prior.Book.Stamps.GearCount>0 && prior.Book.Stamps.Discoveries.Count==0 && !prior.SetTitle(17) &&
            File.ReadAllText(file)==v3 && !File.Exists(file+".v3.bak"),"v3 migration in memory");
        before.Version=NightBook.Schema;
        before.Stamps.Discoveries=NightFindings.Blank();
        Check(Wire.Encode(before)==Wire.Encode(prior.Book) && prior.SetTitle(6) &&
            File.ReadAllText(file+".v3.bak")==v3 && prior.SetTitle(0) &&
            File.ReadAllText(file+".v3.bak")==v3,"all v3 records and the backup");
        // 0.35 Windows QA receipt. Replace only run IDs in the fixture.
        string v4=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"fixtures","last-bus-v4.json"));
        File.WriteAllText(file,v4);
        var last=new NightArchive(dir);
        var expected=Wire.Decode<NightBook>(v4);
        expected.Version=NightBook.Schema;
        expected.Stamps.Discoveries.ResetMenus(); expected.Stamps.Discoveries.ResetSouvenirs();
        expected.Stamps.Discoveries.ResetCrew();
        Check(last.Book.Valid() && last.Book.Stamps.Title==6 && last.Book.Stamps.Discoveries.OriginalCount>0 &&
            last.Book.Stamps.Discoveries.MenuCount==0 && Wire.Encode(expected)==Wire.Encode(last.Book) &&
            !last.SetTitle(25) && File.ReadAllText(file)==v4 && !File.Exists(file+".v4.bak"),
            "v4 keeps all earned findings, no recipes inferred");
        Check(last.SetTitle(6) && last.SetTitle(0) && File.ReadAllText(file+".v4.bak")==v4 &&
            new NightArchive(dir).Book.Stamps.Discoveries.Count==expected.Stamps.Discoveries.Count,
            "v4 archive untouched");
        var vintage=Wire.Decode<NightBook>(v4);
        vintage.Stamps.Discoveries=null;
        Check(!vintage.Upgrade(),"v4 without its original findings");
        var full=Wire.Decode<NightBook>(Wire.Encode(b));
        full.Stamps.Title=24;
        full.Version=4;
        Check(full.Upgrade() && full.Valid() && full.Stamps.Title==24 && full.Stamps.UnlockedCount==24 &&
            full.Stamps.Discoveries.Count==88 && full.Stamps.Discoveries.MenuCount==0,
            "all original titles still usable without any menus");
        // Real 0.40 QA inventory with anonymized sequential run IDs.
        string v5=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"fixtures","last-bus-v5.json"));
        File.WriteAllText(file,v5);
        var packed=new NightArchive(dir);
        var fromV5=Wire.Decode<NightBook>(v5);
        fromV5.Version=NightBook.Schema;
        fromV5.Stamps.Discoveries.ResetSouvenirs();
        fromV5.Stamps.Discoveries.ResetCrew();
        Check(packed.Book.Valid() && packed.Book.Stamps.Discoveries.MenuCount>0 &&
            packed.Book.Stamps.Discoveries.CostumeCount==0 && packed.Book.Stamps.Discoveries.RibbonCount==0 &&
            Wire.Encode(fromV5)==Wire.Encode(packed.Book) && !packed.SetTitle(37) &&
            File.ReadAllText(file)==v5 && !File.Exists(file+".v5.bak"),"v5 menu positions and undo");
        Check(packed.SetTitle(25) && new NightArchive(dir).Book.Stamps.Title==25 && packed.SetTitle(0) &&
            File.ReadAllText(file+".v5.bak")==v5,"v5 backup kept");
        var every=Wire.Decode<NightBook>(Wire.Encode(b));
        every.Stamps.Title=36;
        every.Version=5;
        Check(every.Upgrade() && every.Valid() && every.Stamps.Title==36 && every.Stamps.UnlockedCount==36 &&
            every.Stamps.Discoveries.Count==136,"preserve every menu and unlocked title");
        every.Version=5; every.Stamps.Title=37;
        Check(!every.Upgrade(),"no new title in v5");
        // Forty deterministic v6 runs before the three new receipt types.
        string v6=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"fixtures","last-bus-v6.json"));
        File.WriteAllText(file,v6);
        var v6Archive=new NightArchive(dir);
        var fromV6=Wire.Decode<NightBook>(v6);
        fromV6.Version=NightBook.Schema;
        fromV6.Stamps.Discoveries.ResetCrew();
        Check(v6Archive.Book.Valid() && v6Archive.Book.Stamps.Title==47 && v6Archive.Book.Stamps.Discoveries.Count==190 &&
            v6Archive.Book.Stamps.Discoveries.CrewTotal==0 && Wire.Encode(fromV6)==Wire.Encode(v6Archive.Book) &&
            !v6Archive.SetTitle(49) && File.ReadAllText(file)==v6 && !File.Exists(file+".v6.bak"),"no credit or write on opening a v6 book");
        Check(v6Archive.SetTitle(47) && v6Archive.SetTitle(0) && new NightArchive(dir).Book.Stamps.Discoveries.Count==190 &&
            File.ReadAllText(file+".v6.bak")==v6,"v6 exact backup across writes");
        var max=Wire.Decode<NightBook>(Wire.Encode(b));
        max.Stamps.Title=48; max.Version=6;
        Check(max.Upgrade() && max.Stamps.UnlockedCount==48 && max.Stamps.Title==48 &&
            max.Stamps.Discoveries.Count==230 && max.Stamps.Discoveries.CrewTotal==0,"v6 retains every reward");
        max.Stamps.Title=49; max.Version=6;
        Check(!max.Upgrade(),"v6 does not know the new titles");
        string v7=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"fixtures","last-bus-v7.json"));
        File.WriteAllText(file,v7);
        var previousCrew=new NightArchive(dir);
        var fromV7=Wire.Decode<NightBook>(v7);
        fromV7.Version=NightBook.Schema;
        fromV7.Stamps.Discoveries.ResetExtras();
        Check(previousCrew.State==NightFile.Ready && previousCrew.Book.Valid() && previousCrew.Book.Stamps.Title==60 &&
            previousCrew.Book.Stamps.Discoveries.Count==276 && previousCrew.Book.Stamps.Discoveries.CrewTotal==69 &&
            previousCrew.Book.Stamps.Discoveries.ExtraTotal==0 && Wire.Encode(fromV7)==Wire.Encode(previousCrew.Book) &&
            !previousCrew.SetTitle(61) && File.ReadAllText(file)==v7 && !File.Exists(file+".v7.bak"),
            "v7 keeps every duo, gift, rescue and title without fabricating later contacts");
        Check(previousCrew.SetTitle(0) && previousCrew.SetTitle(60) && File.ReadAllText(file+".v7.bak")==v7 &&
            Wire.Encode(new NightArchive(dir).Book)==Wire.Encode(fromV7),"keep v7 bytes intact after two writes");
        fromV7.Version=7; fromV7.Stamps.Title=61;
        Check(!fromV7.Upgrade(),"v7 cannot earn refill titles");
        // v8 fixture from fifty synthetic runs on the shipping v8 writer.
        var v8=File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"fixtures","last-bus-v8.json"));
        File.WriteAllText(file,v8);
        var packed8=new NightArchive(dir);
        var b8=packed8.Book;
        var d8=b8.Stamps.Discoveries;
        Check(packed8.State==NightFile.Ready && b8.Valid() && b8.Shifts==300 && b8.Completed==50 && b8.Escaped==29 &&
            b8.Stamps.Title==72 && b8.Stamps.UnlockedCount==54 && d8.LateTotal==0 && d8.Count==356 &&
            d8.CrewTotal==66 && d8.ExtraTotal==83 && !packed8.SetTitle(73) &&
            File.ReadAllText(file)==v8 && !File.Exists(file+".v8.bak"),"legacy journal opened without extra acts");
        Check(packed8.SetTitle(0) && packed8.SetTitle(72) && File.ReadAllText(file+".v8.bak")==v8 &&
            Wire.Encode(new NightArchive(dir).Book)==Wire.Encode(b8) &&
            new FileInfo(file).Length<Wire.Utf8.GetByteCount(v8),"v8 backup and v9 ribbon packing");
        foreach(Action<NightBook> corrupt in new Action<NightBook>[] {
            w=>w.Stamps.Title=73,w=>w.Stamps.Discoveries.Contacts[5]=65,
            w=>w.Stamps.Discoveries.Contacts=w.Stamps.Discoveries.Contacts.SkipLast(1).ToArray(),
            w=>w.Stamps.Discoveries.Tunes=new CrewMemory[80]
        }) {
            var broken=Wire.Decode<NightBook>(v8);
            corrupt(broken);
            Check(!broken.Upgrade(),"invalid v8 header, title, or new data");
        }
        File.WriteAllText(file,"{\"Version\":10}");
        Check(!new NightArchive(dir).SetTitle(0) && File.ReadAllText(file)=="{\"Version\":10}","future journal");
        foreach(string path in new[]{file,file+".bak",file+".lock",file+".v1.bak",file+".v2.bak",file+".v3.bak",file+".v4.bak",file+".v5.bak",file+".v6.bak",file+".v7.bak",file+".v8.bak"}) File.Delete(path);
        Directory.Delete(dir);
        Console.WriteLine($"Stamp checks · v1..8 to v9, {Runs} trips · {delayed} deferred ({withheld} held back) · {stamps.Levels}/64 ranks · 90 streets · legacy titles · {stamps.GearCount}/64 recipes, {earlyGear} deferred");
    }
}
