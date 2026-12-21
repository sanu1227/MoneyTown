using System;
using System.Linq;
using Sillyeok;
using M=Sillyeok.MaskTicket;

internal static partial class NightChecks
{
    // Find ordinary opening or mid-street draws. Never patch a frame, feed
    // an artificial roll to a match, or depend on the human employee's seat.
    static void CastMasks()
    {
        var best=new string[M.Count];
        var grades=new int[M.Count];
        int left=M.Count;
        void TryFilm(uint seed,int zone,bool first)
        {
            var p=PracticeRound.StreetTrial(seed,0,zone,1,true);
            var s=p.State; var t=s.Turn;
            int guard=6000;
            while(s.Phase!=Phase.Replay && s.Phase!=Phase.Result && --guard>0) {
                if(s.Picking && !t.Chosen(0)) Check(p.Stamp(t.Id,5+t.Id%4),"costume prompt");
                p.Tick();
                if(t.Step!=TurnStep.Showing || t.At!=s.Now) continue;
                if(!M.Is(t.Stub)) { if(first) return; continue; }
                int id=t.Stub-M.First, suit=M.Suit(t.Stub),fit=M.Fit(t.Stub),staff=t.Star;
                bool matched=M.Matching(suit,s.Night.Kits[staff]);
                int grade=(matched?16:0)+(suit==zone?12:0)+(t.Number>1?4:0)+
                    (s.Team<s.MaxTeam && (t.MaskPower>0 || fit==M.Promotion)?9:0)+
                    (M.Target(t)<0 && t.MaskPower>0 && s.Enemy<s.MaxEnemy?10:0)+
                    (fit==M.Jammed && s.Charge>0?7:0)+Math.Min(12,Math.Abs(t.MaskPower));
                if(grade>grades[id]) {
                    Check(s.Night.Valid(s),"costume film frame "+id);
                    if(best[id]==null) left--;
                    grades[id]=grade;
                    best[id]=$"new Stop({seed},{zone},{t.Id},{staff}), // {M.Title(suit)} · {M.Modes[fit]}";
                }
                if(first) return;
            }
            Check(guard>0,"film timeout");
        }
        for(uint seed=1670000;seed<251670000 && left>0;seed++) {
            int roll=new DrawBag(seed^0xb8f310a1u).Pick(GoldTicket.Range);
            int stub=1+roll%TurnTable.Tickets;
            if(!M.Reserved(stub)) continue;
            int id=M.Deal(stub,roll)-M.First;
            if(best[id]==null) TryFilm(seed,(id/M.Fits+id%M.Fits)%5,true);
        }
        Check(left==0,"all costume openings");
        // Screen additional matches to show the props at work with late gear.
        for(uint seed=1710000;seed<1722000;seed++) TryFilm(seed,(int)(seed%30),false);
        foreach(var line in best) Console.WriteLine(line);
    }

    static void MaskPowerCases()
    {
        var t=new TurnState { Star=1,Number=4,Order=new[]{1,0,2,3,-1} };
        var n=new NightState { Status=Enumerable.Range(0,5).Select(_=>new NightStatus()).ToArray(),
            Kits=Enumerable.Range(0,4).Select(_=>new NightKit()).ToArray(), Tickets=5,Wins=2 };
        var s=new Frame { Turns=new[]{t}, Expeditions=new[]{n}, Team=7, MaxTeam=80,
            Charge=5, Players=new Fighter[4], Actor=1 };
        s.Hits.Add(new Impact { Delta=-21 });
        var k=n.Kits[t.Star];
        k.Items[3]=4;
        var me=n.On(t.Star);
        me.Shield=4; me.Balloons=2; me.Sugar=me.Spark=true; me.Summons=4; me.Pending=1;
        n.On(-1).Balloons=2; n.On(-1).Hits=24; n.On(-1).Magnet=true;
        foreach(var status in n.Status) status.Ice=status.Charge=true;
        int[] strong={9,-17,-12,7,-10,10,-12,-14,-11,-12,5,-9,10,-12,10,-13,-13,-11,-4,12,-13,-12,-8,-13,-12,-13,8,-16,-12,-10};
        for(int id=0;id<M.Suits;id++) Check(M.Base(s,id)==strong[id],"conditional skill "+id);
        foreach(var status in n.Status) status.Ice=status.Charge=false;
        n.Status=Enumerable.Range(0,5).Select(_=>new NightStatus()).ToArray();
        s.Hits.Clear(); s.Team=s.MaxTeam; s.Charge=n.Wins=n.Tickets=0; t.Number=3;
        k.Items[7]=k.Items[8]=k.Items[9]=k.Items[3]=-1; k.Items[2]=14*2;
        int[] weak={3,-3,-4,-7,-4,4,-3,-4,-5,-4,-10,-7,2,-5,5,-3,-5,-4,12,3,-4,-6,-3,-5,-4,-5,4,-4,-4,-10};
        for(int id=0;id<M.Suits;id++) Check(M.Base(s,id)==weak[id],"base skill "+id);
        for(int id=0;id<M.Suits;id++) {
            k.Items[0]=M.Family[id]*14;
            Check(M.Matching(id,k),"costume family "+id);
            for(int fit=0;fit<M.Fits;fit++) {
                t.Stub=M.First+id*M.Fits+fit;
                t.MaskPower=M.Power(s);
                int want=fit>=3?-80:(M.Base(s,id)+2*Math.Sign(M.Base(s,id)))*(fit==2?3:1);
                int target=2,amount=4;
                s.Actor=t.Star; t.Position=0;
                M.Card(s,ref target,ref amount);
                bool reverse=fit==1 || fit==4;
                Check(amount==want && target==((want>0)==reverse?-1:reverse?0:1),"costume redirect "+t.Stub);
                s.Actor=0; t.Position=1; target=-1; amount=-2;
                M.Card(s,ref target,ref amount);
                Check(target==-1 && amount==-2,"one lead per turn");
            }
        }
    }

    static void CheckMasks(int repeats)
    {
        MaskPowerCases();
        Check(M.Weight.SequenceEqual(new[]{6000,3000,998,1,1}) && M.Envelope+M.Groups==VisitorTicket.Envelope &&
            M.Suits==NightCatalog.Zone.Length && M.Acts.Distinct().Count()==M.Suits && M.Rules.Distinct().Count()==M.Suits &&
            M.Family.Distinct().Count()==16 && M.Props.Distinct().Count()==8 && Math.Abs(M.SpecialRate-.125000466)<1e-12,
            "costume catalogue");
        var totals=new int[M.Count];
        for(int roll=0;roll<GoldTicket.Range;roll++) {
            int before=VisitorTicket.Deal(GoldTicket.Ticket(roll),roll);
            int after=M.Deal(before,roll);
            if(!M.Reserved(before)) Check(before==after,"protected tickets");
            else {
                Check(TurnTable.Kind(before)==Surprise.Normal && M.Is(after) &&
                    M.Suit(after)/5==before-185,"six ordinary numbers only");
                totals[after-M.First]++;
            }
        }
        Check(totals.Sum()==300000 && Enumerable.Range(M.First,M.Count).Select(TurnTable.Number).Distinct().Count()==M.Count,
            "exact three percent and unique labels");
        for(int i=0;i<M.Count;i++) {
            int stub=M.First+i;
            Check(totals[i]==M.Weight[i%5] && M.Suit(stub)==i/5 && M.Fit(stub)==i%5 &&
                TurnTable.Kind(stub)==Surprise.Mask && TurnTable.Name(null,stub).Contains(M.Title(i/5)) &&
                TurnTable.Rule(null,stub).Contains(M.Modes[i%5]) &&
                TurnTable.Rate(stub)==(totals[i]/100000.0).ToString("0.#####",System.Globalization.CultureInfo.InvariantCulture)+"%",
                "exact costume rate "+stub);
        }
        // Find independent opening hands so relay checks cover each of the
        // 150 outcomes for every party size, including the 60 one-in-10M ones.
        var seeds=new uint[M.Count];
        int missing=seeds.Length;
        for(uint seed=1;seed<150000000 && missing>0;seed++) {
            int roll=new DrawBag(seed^0xb8f310a1u).Pick(GoldTicket.Range);
            int print=1+roll%TurnTable.Tickets;
            if(!M.Reserved(print)) continue;
            int i=M.Deal(print,roll)-M.First;
            if(seeds[i]==0) { seeds[i]=seed; missing--; }
        }
        Check(missing==0,"every costume opening");
        int wire=0,changed=0,boosted=0,plays=0;
        foreach(int count in new[]{2,3,4})
        for(int cycle=0;cycle<repeats;cycle++)
        for(int i=0;i<M.Count;i++) {
            var seed=seeds[i];
            var path=new NightRoutes(Seed(33+cycle*37+i)).Next();
            int level=Shift.Order[cycle%6];
            var modern=Match.ForNight(seed,Heroes(count),path,31).WithTurns(true,level);
            var prior=Match.ForNight(seed,Heroes(count),path,31).WithTurns(true,level,masks:false);
            var s=modern.State;
            var t=s.Turn;
            var view=new Report {Protocol=Wire.Protocol,Code="ABCDEF",Ticket=new string('A',32),Run=1,
                Self=0,Expedition=true,Shelf=31,NewRules=true,GoldRules=true,StuntRules=true,MixRules=true,
                SignalRules=true,CarryRules=true,TrafficRules=true,ClauseRules=true,BandRules=true,TapeRules=true,
                VisitorRules=true,HabitRules=true,DetourRules=true,RecipeRules=true,MaskRules=true,RibbonRules=true,BoothRules=true,TransferRules=true,TandemRules=true,BonusRules=true,ParadeRules=true,RescueRules=true,DrinkRules=true,CharmRules=true,DodgeRules=true,KickRules=true,TuneRules=true,ScratchRules=true,Level=level,Playing=true,
                Seats=Heroes(count).Select(k=>new Seat {Hero=k,Name="직원"+k,Online=true}).ToArray(),State=s};
            while(!s.Picking) { modern.Tick(); prior.Tick(); }
            for(int j=0;j<count;j++) {
                modern.Stamp(j,t.Id,5+(cycle+j)%4);
                prior.Stamp(count-j-1,t.Id,8-j);
            }
            while(t.Stub==0) { modern.Tick(); prior.Tick(); }
            Check(prior.State.Turn.Stub==185+i/25 && !prior.State.Night.Masks && prior.State.Night.Recipes &&
                prior.State.Night.Valid(prior.State) && prior.State.Turn.Kind==Surprise.Normal,"old room retains ordinary numbers");
            Check(t.Stub==M.First+i && t.MaskCount==1 && t.SpecialCount==1 && t.Draws==1 &&
                t.Total((int)Surprise.Mask)==1 && t.SeenMask(t.Stub) && t.Rare[0]==t.Stub &&
                t.Star==t.Order[0] && t.Order[count]==-1 && t.Order.Take(count).SequenceEqual(prior.State.Turn.Order.Where(v=>v>=0)) &&
                view.IsValid(),"mask reveal "+i);
            var read=Wire.Decode<Report>(Wire.Encode(view)); wire++;
            Check(read.IsValid() && read.State.Turn.MaskPower==t.MaskPower,"mask wire "+i);
            var clone=read.State.Turn;
            clone.MaskPower++;
            Check(!read.IsValid(),"wrong power");
            clone.MaskPower=t.MaskPower;
            clone.Star=t.Order[1];
            Check(!read.IsValid(),"wrong employee");
            clone.Star=t.Star;
            clone.MaskLog[i%5]=0;
            Check(!read.IsValid(),"missing mask receipt");
            clone.MaskLog=(int[])t.MaskLog.Clone();
            clone.Rare[0]=clone.Stub=185+i/25;
            Check(!read.IsValid(),"unopened mask");
            clone.Rare[0]=clone.Stub=t.Stub;
            read.ScratchRules=read.State.Night.Scratches=read.TuneRules=read.State.Night.Tunes=read.KickRules=read.State.Night.Kicks=read.DodgeRules=read.State.Night.Dodges=read.CharmRules=read.State.Night.Charms=read.DrinkRules=read.State.Night.Drinks=read.RescueRules=read.State.Night.Rescues=read.ParadeRules=read.State.Night.Parades=read.BonusRules=read.State.Night.Bonuses=read.TandemRules=read.State.Night.Tandems=read.TransferRules=read.State.Night.Transfers=read.BoothRules=read.State.Night.Booths=read.RibbonRules=read.State.Night.Ribbons=read.MaskRules=read.State.Night.Masks=false;
            Check(!read.IsValid(),"old room cannot claim masks");
            int start=s.Now,target=M.Target(t),power=t.MaskPower;
            if(power>0 && s.Rule==MarketRule.Clinic) power*=2;
            if(M.Matching(i/M.Fits,s.Night.Kits[t.Star])) boosted++;
            while(s.Latest==null && s.Phase==Phase.Fight && s.Now-start<600) modern.Tick();
            var hit=s.Latest;
            Check(hit!=null && hit.From==t.Star && hit.Original==target && hit.Raw==power && hit.Tape==0 &&
                hit.Combo==0 && hit.Order==0 && hit.Focus==1 && hit.Root==1,"first impact "+i);
            if(hit.To!=target || hit.Delta!=power) changed++;
            Check(t.CutCount==1 && t.Cuts[0].Joke==Gag.Mask && t.Cuts[0].From==t.Star &&
                t.Cuts[0].To==hit.To && t.Cuts[0].Delta==hit.Delta && view.IsValid(),"mask comic "+i);
            Check(Wire.Decode<Report>(Wire.Encode(view)).IsValid(),"mask contact on reconnect"); wire++;
            while(t.Step!=TurnStep.Landing && s.Phase==Phase.Fight) {
                modern.Tick();
                Check(s.Now-start<1800,"costume timeout");
                if(t.At==s.Now || s.Latest?.At==s.Now) Check(view.IsValid(),"costume chain "+i);
            }
            Check(view.IsValid() && t.Cuts[0].From==t.Star,"end of costume turn "+i);
            plays++;
        }
        Check(plays==450*repeats && boosted>0 && changed>0,"mask coverage");
        Console.WriteLine($"MASK_OK rolls={GoldTicket.Range} costumes={M.Suits} faces={totals.Sum()} scenes={M.Count} plays={plays} boosted={boosted} adjusted={changed} wire={wire}");
    }
}
