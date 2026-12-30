#if FESTIVAL_PROBE
using System;
using System.Collections;
using UnityEngine;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Only advance the ordinary practice simulation. No manufactured rewards,
        // edited save files or injected outcomes. Look for a photogenic run.
        static uint NightShowcase(int[] zones,out int hero)
        {
            for(uint seed=1;seed<1000;seed++) {
                var m=Match.ForNight(seed,new[]{0,1,2,3},zones).WithTurns();
                var s=m.State;
                while(s.Phase!=Phase.Result && s.Now<75000) m.NextNightBeat();
                if(!s.Won || s.Night.Tickets<3 || s.Night.Played!=24 || !Array.Exists(s.Night.Kits,a=>a.MixCount>1)) continue;
                for(hero=0;hero<4;hero++) {
                    var k=s.Night.Kits[hero];
                    if(k.BadgeStage>=0 && k.GiftStage>=0 && k.Suit>=0 && k.Form>=0) return seed;
                }
            }
            throw new InvalidOperationException("No example run with four discoveries");
        }

        void CheckNightArt()
        {
            CheckThat(ui.StreetInkReady,"street sprite outline");
            CheckThat(NightGrounds.Length==C.Zone.Length && Roads.Length==C.Zone.Length,"every stop has two locations");
            for(int i=0;i<NightGrounds.Length;i++) {
                string name=NightGrounds[i];
                string path=Roads[i];
                CheckThat(Array.IndexOf(Roads,path)==i && Array.IndexOf(NightGrounds,path)<0 &&
                    Array.Exists(atlas,t=>t!=null && t.name==path && t.width>t.height*2.5f),
                    "panorama "+i+" "+path);
                CheckThat(Array.IndexOf(NightGrounds,name)==i && Array.Exists(atlas,t=>t!=null && t.name==name),
                    "distinct playable venue "+i+" "+name);
            }
            for(int i=0;i<C.Stage.Length;i++) {
                var r=NightCast.Pixels(i);
                CheckThat(r.x>=0 && r.y>=0 && r.width>0 && r.height>0 && r.xMax<=1122 && r.yMax<=1402,
                    "opponent bounds "+i);
            }
            for(int i=0;i<C.SuitBase;i++) {
                int sheet=NightItems.Sheet(i);
                var r=NightItems.Pixels(i);
                CheckThat(sheet<NightItems.Sheets.Length && r.x>=0 && r.y>=0 && r.width>0 && r.height>0 &&
                    r.xMax<=NightItems.SourceSide && r.yMax<=NightItems.SourceSide,"item bounds "+i);
                for(int j=0;j<i;j++) if(sheet==NightItems.Sheet(j))
                    CheckThat(!r.Equals(NightItems.Pixels(j)),"duplicate image "+i+"/"+j);
            }
        }

        IEnumerator CheckTrial()
        {
            var end=new WaitForEndOfFrame();
            Select("nightTrial"); yield return end;
            CheckThat(bossTrial && page==Page.Draft,"boss trial draft");
            Select("start"); yield return end;
            int pool=0;
            int trainingLevel=game.Turn.Level;
            for(int i=0;i<5;i++) {
                CheckThat(game.Turn.Level==trainingLevel,"boss reroll preserves level");
                CheckThat(OnNight && Trip.IsRehearsal && Trip.Final && Trip.Valid(game) &&
                    studyOdds && CanRead && game.Age==0 && (pool&(1<<(Trip.Zone%5)))==0,"fresh kit "+i);
                pool|=1<<(Trip.Zone%5);
                if(i<4) { Select("nightRoll"); yield return end; }
            }
            float deadline=Clock+15;
            while(prediction.Battles==0 && Clock<deadline) yield return end;
            CheckThat(pool==31 && prediction.Battles==Match.NightOdds.Samples &&
                prediction.Wins==prediction.Escapes,"all trial bosses and one forecast");
            Shot("trial");
            Select("nightMore"); yield return end;
            CheckRulePanels();
            Shot("estimate-practice");
            Select("nightMore"); yield return end;
            Select("nightSeat"+((me+1)%4)); yield return end;
            CheckThat(nightSheet && nightSeat!=me && !Array.Exists(Trip.Kits[nightSeat].Items,v=>v<0),"all trial slots");
            Shot("trial-build");
            Select("nightClose"); yield return end;
            Select("skip"); yield return end;
            CheckThat(InFight && StampTurn(5),"direct input in rehearsal");
            int until=game.Now+6000;
            bool cue=false;
            while(game.Phase!=Phase.Result && game.Now<until) {
                StepPractice(local);
                if(!cue && game.Cause==Technique.NightSpecial && !Trip.Launched) {
                    yield return end;
                    Shot("trial-launch"); cue=true;
                }
                if(game.Now%100==0) yield return end;
            }
            yield return end;
            CheckThat(game.Phase==Phase.Result && !journal.Settle(game,me) && Notes.Shifts==0 &&
                Notes.Found==0 && Notes.EndingMask==0 && Notes.Wall.Length==0,"practice has no persistent rewards");
            Shot("trial-result");
            Select("again"); yield return end;
            CheckThat(OnNight && Trip.IsRehearsal && studyOdds && Trip.Final,"repeat practice");
            Toggle(true); yield return end;
            VisibleLines("모험 메뉴");
            Select("nightReturn"); yield return end;
            CheckThat(page==Page.NightHome && !bossTrial && !studyOdds && !OnNight && Notes.Shifts==0,"return to real expedition");
        }

        int edgeTests;
        float closestInk=800;

        // Freeze the decoration clock and isolate the moving prop from all
        // floor effects. A real hit must change the prop itself, only on contact.
        bool CheckAttraction()
        {
            var beat=new HitBeat(game,game.Now);
            if(!beat.Landed || beat.Age!=2 || !beat.Heavy && !beat.Hit.Blunder) return false;
            RideMotion Read(float age,int setting)
            {
                float tick=beat.Hit.At+HitBeat.Flight+age;
                return new RideMotion(game,new HitBeat(game,tick),new Vector2(522,490),
                    1.63f,tick,setting,0,rideTargets,0);
            }
            var visible=Read(2,2);
            if(visible.Active) return false;
            var early=Read(-.1f,2);
            var quiet=Read(2,0);
            var half=Read(2,1);
            var late=Read(11,2);
            bool Rest(RideMotion r) => r.Spring==0 && r.Loose==0 && r.Mistake==0;
            CheckThat(Rest(early) && Rest(quiet) && Rest(late) && visible.Loose>0 && visible.Spring>0 &&
                (visible.Mistake>0)==beat.Hit.Blunder && half.Loose==visible.Loose*.5f,
                "prop response timing "+Trip.Zone);
            using var first=new UnityEngine.UI.VertexHelper();
            using var second=new UnityEngine.UI.VertexHelper();
            new MidwayInk(first,early).Attraction(460,248);
            new MidwayInk(second,visible).Attraction(460,248);
            var a=new UIVertex();
            var b=new UIVertex();
            bool moved=first.currentVertCount!=second.currentVertCount;
            for(int j=0;j<second.currentVertCount;j++) {
                second.PopulateUIVertex(ref b,j);
                CheckThat(b.position.sqrMagnitude<3000000,"finite scenery position");
                if(moved) continue;
                first.PopulateUIVertex(ref a,j);
                if((b.position-a.position).sqrMagnitude>1) moved=true;
            }
            CheckThat(moved && second.currentVertCount<24000,"moving prop "+Trip.Zone);
            return true;
        }

        void CheckInk()
        {
            // Same diagonal, ellipse and card mask, drawn once with a single
            // sample and once through the actual souvenir pipeline.
            void Chart(Board b)
            {
                b.Begin();
                b.Box(0,0,1600,900,0);
                b.Line(new Vector2(85,698),new Vector2(1526,217),7,0xffffff);
                b.Oval(512,246,424,239,0xffffff,5);
                b.Box(976,587,437,153,0xffffff,49);
                b.End();
            }
            int Read(bool smooth,out int ink)
            {
                var sheet=NewsPrint.Render(this,Chart,smooth);
                try {
                    var data=sheet.GetPixels32();
                    int edges=0;
                    ink=0;
                    foreach(var pixel in data) {
                        int value=pixel.r;
                        if(value>8 && value<247) edges++;
                        ink+=value;
                    }
                    return edges;
                } finally { Destroy(sheet); }
            }
            int hard=Read(false,out int before),soft=Read(true,out int after);
            int samples=ParkCamera.Samples(1600,900);
            CheckThat(before>15000000 && Mathf.Abs(before-after)<before*.02f,"unchanged ink coverage "+before+"/"+after+" edges="+hard+"/"+soft+" samples="+samples);
            CheckThat(samples==1?soft==hard:soft>hard+1000,"smoothed contour "+samples+" "+hard+"/"+soft);
            var camera=Camera.main;
            CheckThat(camera.targetTexture==null && (QualitySettings.antiAliasing>1)==camera.allowMSAA,
                "main camera restored");
            Debug.Log("FESTIVAL_INK_OK samples="+samples+" hard="+hard+" soft="+soft+
                " before="+before+" after="+after+" main="+QualitySettings.antiAliasing);
        }

        // Exercise all five route cards without replacing any of the room's
        // spawns. The five runs together must visit all ninety normal fights.
        IEnumerator CheckStreets()
        {
            CheckInk();
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            CheckNightArt();
            Select("nightHome"); yield return end;
            Select("nightSolo"); yield return end;
            Select("hero2"); yield return end;
            var deck=new NightRoutes(3271);
            nightRoutes=new NightRoutes(3271);
            int total=0,venues=0,goals=0,surfaces=0,rides=0,propMask=0,rideResults=0;
            int gauges=0,twins=0,props=0,mishaps=0;
            var seen=new bool[C.Stage.Length];
            for(int run=0;run<5;run++) {
                int[] route=deck.Next();
                uint seed;
                for(seed=1;seed<=100;seed++) {
                    var match=Match.ForNight(seed,new[]{0,1,2,3},route,Notes.Shelf).WithTurns(detours:false);
                    while(match.State.Phase!=Phase.Result && match.State.Now<75000) match.NextNightBeat();
                    if(match.State.Phase==Phase.Result && match.State.Night.Played==24) break;
                }
                CheckThat(seed<=100,"route reached all stops");
                Practice(seed,detours:false);
                while(game.Phase!=Phase.Result && game.Now<75000) {
                    var n=Trip;
                    int stage=n.Enemy;
                    CheckThat(!seen[stage] && n.Valid(game) && game.Phase==Phase.Draw && route[n.Leg]==n.Zone,
                        "unique stage "+stage);
                    seen[stage]=true;
                    while(game.Phase==Phase.Draw) StepPractice(local);
                    CheckThat(game.Picking && game.Hits.Count==0,"opening hand "+stage);
                    for(int unit=0;Street && unit<n.Front;unit++)
                        CheckThat(n.Pack.Life[unit]==n.UnitHP(unit),"starting life "+stage);
                    // Capture the first action after the ticket is revealed.
                    // A real ticket may heal or damage the opening formation.
                    while(InFight && game.Between && game.Age<100) StepPractice(local);
                    yield return end;
                    CheckThat(OnNight && InFight && n.Valid(game) && Street!=n.Boss,"fight "+stage);
                    if(Street) {
                        total++; goals|=1<<(int)n.Goal; surfaces|=1<<(int)StreetMap.Floor(n.Zone);
                        CheckThat(C.Bits(visibleUnits)==n.Front && clearedUnits==0 && game.Hits.Count==0,
                            "front row "+stage);
                        for(int unit=0;unit<n.Front;unit++) {
                            var f=cast[BossSlot+unit];
                            CheckThat(streetHP[unit]==n.Pack.Life[unit] && unitOpacity[unit]>.95f &&
                                f.Ground.x-f.Size*.6f>0 && f.Ground.x+f.Size*.6f<1600 &&
                                f.Ground.y<756 && f.Chest.y-f.Size*.6f>214,"visible unit "+stage+"/"+unit);
                            var strip=UnitGauge(unit);
                            CheckThat(strip.x>=0 && strip.xMax<=1600 && strip.yMax<=(game.Picking?587:734),
                                "uncovered HP "+stage+"/"+unit+" "+strip);
                            for(int prev=0;prev<unit;prev++) CheckThat(!strip.Overlaps(UnitGauge(prev)),
                                "overlapping HP "+stage+"/"+unit);
                            gauges++;
                            if(UnitLetter(unit)!="") twins++;
                        }
                        Shot("street"+(n.Zone*3+n.Round).ToString("D2"),stage);
                    } else {
                        venues++; Shot("boss"+n.Zone.ToString("D2"),stage);
                    }
                    bool first=false,seenRide=false;
                    while((InFight || Replay) && game.Now<75000) {
                        StepPractice(local);
                        int flag=1<<n.Zone;
                        if(InFight && game.Latest!=null && game.Now==game.Latest.At+HitBeat.Flight+2 &&
                            ((props&flag)==0 || game.Latest.Blunder && (mishaps&flag)==0) && CheckAttraction()) {
                            props|=flag;
                            if(game.Latest.Blunder) {
                                mishaps|=flag;
                                yield return end;
                                Shot("flinch"+n.Zone.ToString("D2"));
                            }
                        }
                        if(n.Mounted(game) && game.TargetAt-game.PhaseTicks==16) {
                            int leg=n.Leg;
                            first=(propMask&(1<<leg))==0;
                            CheckThat(!seenRide && n.Valid(game) && n.StuntPower>=3,"one ride "+stage);
                            seenRide=true;
                            rides++;
                            propMask|=1<<leg;
                            yield return end;
                            CheckStreetSigns(stage);
                            if(first) {
                                Shot("ride"+leg);
                                int before=game.Now;
                                Select("nightSheet"); yield return end;
                                Select(DirectoryButton); yield return end;
                                Select("nightTab5"); yield return end;
                                Select("nightSeat"+n.StuntBy); yield return end;
                                CheckThat(nightSheet && nightTab==5 && nightSeat==n.StuntBy &&
                                    game.Now==before && HasMix && SheetCount==10 && HasCarry && HasTraffic && options.Exists(c=>c.Id==DirectoryButton),"ride preview "+stage);
                                Shot("ride-board"+leg);
                                Select("nightClose"); yield return end;
                            }
                        }
                        if(n.Mounted(game.Latest) && game.Latest.At+HitBeat.Flight+1==game.Now) {
                            CheckThat(seenRide,"ride without mounted animation");
                            rideResults++;
                            if(first) { yield return end; Shot("ride-hit"+n.Leg); }
                        }
                    }
                }
                yield return end;
                CheckThat(game.Phase==Phase.Result && Trip.Played==24,"complete route "+run);
            }
            CheckThat(total==90 && venues==30 && goals==31 && surfaces==63 && Array.TrueForAll(seen,v=>v),
                "every venue, mission and floor");
            CheckThat(propMask==63 && rides>40 && rides==rideResults,"ride completeness "+rides+"/"+rideResults);
            CheckThat(gauges>=180 && twins>0,"gauge coverage "+gauges+"/"+twins);
            CheckThat(C.Bits(props)==30 && mishaps!=0,"venue responses "+C.Bits(props)+" "+props);
            Debug.Log("FESTIVAL_PROPS_OK motion="+C.Bits(props)+" blunders="+C.Bits(mishaps));
            CheckThat(edgeTests>=480 && closestInk>8.9f,"actor screen margins");
            Debug.Log("FESTIVAL_GAUGES_OK openings="+gauges+" twins="+twins+" actors="+edgeTests+" closest="+closestInk);
            Debug.Log("FESTIVAL_RIDES_OK props=6 activations="+rides+" hits="+rideResults);
            Debug.Log("FESTIVAL_STREETS_OK streets="+total+" bosses="+venues+" goals="+C.Bits(goals)+
                " surfaces="+C.Bits(surfaces));
        }

        void CheckStreetSigns(int step)
        {
            for(int k=0;k<roadSignCount;k++) {
                for(int seat=0;seat<game.Count;seat++)
                    if(nameplates[seat].Overlaps(roadSigns[k]))
                        CheckThat(false,"sign behind player name "+step+" at "+game.Now);
                for(int key=0;key<keyCount;key++)
                    if(k>=keyCount && roadSigns[k].Overlaps(roadSigns[key]))
                        CheckThat(false,"sign behind key "+step+" at "+game.Now+" effect "+feedback+" "+k+" "+roadSigns[k]+" key "+key+" "+roadSigns[key]);
            }
        }

        UnityEngine.UI.Text activeDropText,shownOrigin,dropChain,dropOriginal;
        int dropParts;
        readonly UnityEngine.UI.Text[] shownDrops=new UnityEngine.UI.Text[4], shownBonuses=new UnityEngine.UI.Text[4];

        int CheckReceipt(int slot,int skip)
        {
            int small=99;
            for(int i=0;i<game.Count;i++) {
                if(i==skip) continue;
                var line=shownDrops[i];
                var note=shownBonuses[i];
                var k=Trip.Kits[i];
                CheckThat(line && line.text==DropLine(k,slot),"draw receipt seat "+i+" slot "+slot);
                if(note==null) {
                    bool forecast=(slot==7 || slot==8) && k.Suit<0;
                    CheckThat(forecast || DropNote(i,k,slot)==SeeDrop,"no missing perk on "+i+"/"+slot);
                } else CheckThat(note.text.Length>0 && note.text!=SeeDrop,"active perk "+i+"/"+slot);
                int hits=NightOutlook.DrawWeight(k,slot,k.Items[slot],out int total);
                CheckThat(hits>0 && total>=hits && (slot!=1 || total==32) && !line.text.Contains("%") && !line.text.Contains("당첨"),"public drop label "+i+"/"+slot);
                foreach(var label in new[]{line,note}) {
                    if(label==null) continue;
                    int size=label.cachedTextGenerator.fontSizeUsedForBestFit;
                    CheckThat(size>=15 && label.cachedTextGenerator.characterCountVisible>=label.text.Length,
                        "drop label "+label.text+" size "+size);
                    small=System.Math.Min(small,size);
                }
            }
            return small;
        }

        void CheckDropText(UnityEngine.UI.Text label)
        {
            var settings=label.GetGenerationSettings(label.rectTransform.rect.size);
            int min=99,worst=-1;
            using(var measure=new TextGenerator()) {
                for(int code=0;code<C.SuitBase;code++) {
                    string effect=C.Info(code);
                    settings.generationExtents=new Vector2(settings.generationExtents.x,effect.Length>44?163:128);
                    CheckThat(measure.Populate(effect,settings) && measure.characterCountVisible>=effect.Length,
                        "full equipment description "+code+" glyphs="+measure.characterCountVisible+"/"+effect.Length);
                    int size=measure.fontSizeUsedForBestFit;
                    if(size<min) { min=size; worst=code; }
                }
            }
            Debug.Log("FESTIVAL_DROP_TEXT_OK descriptions="+C.SuitBase+" min="+min+" longest="+worst);
            CheckThat(min>=18,"smallest drop description "+min);
        }

        int peekItem=-1,peekAll,peekSeen,peekKinds,peekFuture,peekSmall=99;
        UnityEngine.UI.Text peekKind,peekName,peekRate,peekRule,peekPair,peekEffect;

        void CheckPossibilityText(UnityEngine.UI.Text label,int lines,int size)
        {
            var g=label.cachedTextGenerator;
            int actual=g.fontSizeUsedForBestFit;
            CheckThat(label.text.Length>0 && g.lineCount<=lines && g.characterCountVisible>=label.text.Length &&
                actual>=size,"candidate text "+label.text+" size="+actual+" lines="+g.lineCount);
            peekSmall=Mathf.Min(peekSmall,actual);
        }

        IEnumerator CheckCandidateRow(NightKit k,int seat,int slot,int family,string capture=null)
        {
            int found=0;
            var end=new WaitForEndOfFrame();
            int variants=NightOutlook.Remaining(k,slot,family);
            for(int v=0;v<C.Variants(slot);v++) {
                int code=C.PerFamily*family+C.Kind(slot)+v;
                string id="nightPeek"+code;
                int index=options.FindIndex(c=>c.Id==id && c.Active);
                CheckThat(k.Has(code)==(index<0),"skip duplicates "+code);
                if(index<0) continue;
                focusMouse=true;
                previousMouse=options[index].Bounds.center;
                ui.Begin(); PaintPage();
                CheckThat(peekItem==code && peekName.text==C.Label(code) &&
                    peekRate.text=="뽑힐 확률   "+Pct(k.Weight(family),70*variants) &&
                    peekRule.text==C.Info(code),"real candidate and its own chance "+code);
                previousMouse=ui.Pointer();
                focusMouse=false;
                focus=index;
                yield return end;
                CheckThat(peekItem==code && nightSeat==seat && peekRule.text==C.Info(code),"keyboard preview "+code);
                CheckPossibilityText(peekKind,1,18);
                CheckPossibilityText(peekName,1,21);
                CheckPossibilityText(peekRate,1,19);
                CheckPossibilityText(peekRule,3,19);
                CheckPossibilityText(peekPair,1,19);
                CheckPossibilityText(peekEffect,3,19);
                if(found==0 && capture!=null) Shot(capture);
                if(C.RewardAt(slot)==Trip.Key+1) {
                    // Save the state just rendered by the live panel. All 16 families,
                    // including the 20% pool, must be checked before the next stop.
                    forecasts[seat,code]=ProjectedParts(possibleKit,slot);
                    peekAll++;
                }
                found++;
                peekSeen++;
            }
            CheckThat(found==variants && found>0,"visible candidate count "+family);
        }

        IEnumerator CheckPossibilities()
        {
            var end=new WaitForEndOfFrame();
            int first=nightSeat,now=game.Now,roll=game.Roll;
            int slot=new NightOutlook(Trip.Kits[first]).Next;
            if(slot<3 || slot>10) {
                CheckThat(!options.Exists(o=>o.Id.StartsWith("nightPeek") || o.Id==MoreGear),"gift choice stays independent");
                yield break;
            }
            CheckThat(peekItem<0 && pinnedGear<0,"open on full distribution");
            peekKinds|=1<<slot;
            for(int i=0;i<game.Count;i++) {
                int seat=(first+i)%game.Count;
                Select("nightSeat"+seat);
                yield return end;
                CheckThat(pinnedGear<0 && rareFamily<0,"no pool or pin from previous employee");
                var k=Trip.Kits[seat];
                var items=(int[])k.Items.Clone();
                int used=k.Used,bag=k.Bag;
                int mainCount=NightOutlook.Remaining(k,slot,k.Main)+NightOutlook.Remaining(k,slot,k.Support);
                CheckThat(mainCount==options.FindAll(c=>c.Id.StartsWith("nightPeek")).Count,"main families visible");
                string shot=(i==0 || slot==3 || slot==9) && Trip.Key>0?"candidate-"+slot+"-"+seat:null;
                yield return CheckCandidateRow(k,seat,slot,k.Main,shot);
                yield return CheckCandidateRow(k,seat,slot,k.Support);
                int selectedItem=peekItem;
                CheckThat(ClickOption(options[focus].Bounds.center),"pin with a single click");
                focus=0;
                yield return end;
                CheckThat(peekItem==selectedItem && pinnedGear==selectedItem,"pinned after moving focus");
                Confirm("nightPeek"+selectedItem);
                focus=0;
                yield return end;
                CheckThat(peekItem<0 && pinnedGear<0,"unpin to see overall chances");
                Confirm("nightPeek"+selectedItem);
                if(C.RewardAt(slot)==Trip.Key+1) {
                    futureSlot=slot;
                    Select(MoreGear); yield return end;
                    CheckThat(rareFamily>=0 && pinnedGear<0 &&
                        options.FindAll(o=>o.Id.StartsWith("nightFamily")).Count==C.Families-2,"other 14 families");
                    int weight=k.Weight(k.Main)+k.Weight(k.Support);
                    for(int family=0;family<C.Families;family++) {
                        bool common=family==k.Main || family==k.Support;
                        string id="nightFamily"+family;
                        CheckThat(common!=options.Exists(c=>c.Id==id),"family group "+family);
                        if(common) continue;
                        weight+=k.Weight(family);
                        focusMouse=false;
                        Select(id); yield return end;
                        CheckThat(rareFamily==family && pinnedGear<0 && focus>=0 && focus<options.Count &&
                            options[focus].Id.StartsWith("nightPeek") && peekItem>=0 && peekItem/C.PerFamily==family &&
                            options.FindAll(c=>c.Id.StartsWith("nightPeek")).Count==NightOutlook.Remaining(k,slot,family),
                            "open on first item from family "+family);
                        string rare=i==0 && family==5 && (slot==3 || slot==4)?"candidate-pool-"+slot:null;
                        yield return CheckCandidateRow(k,seat,slot,family,rare);
                        Confirm("nightPeek"+peekItem);
                    }
                    CheckThat(weight==NightOutlook.Tickets,"whole award pool");
                    if(i==0) {
                        Select(MoreGear); yield return end;
                        CheckThat(pinnedGear<0 && rareFamily<0 && peekItem<0 &&
                            mainCount==options.FindAll(c=>c.Id.StartsWith("nightPeek")).Count,
                            "main families restored");
                    }
                }
                CheckThat(k.Used==used && k.Bag==bag && game.Now==now && game.Roll==roll,"non-playing preview");
                for(int a=0;a<C.Slots;a++) CheckThat(items[a]==k.Items[a],"no items granted by preview");
            }
            int friend=nightSeat;
            Select("nightTab0"); yield return end;
            Select("nightSlot"+slot); yield return end;
            CheckThat(pinnedGear<0 && rareFamily<0 && nightSeat==friend && nightSlot==slot,"pin cleared on returning to equipment");
            if(Trip.Key>0 && slot==4) Shot("candidate-link");
            Select("nightProspects"); yield return end;
            CheckThat(nightTab==3 && nightSeat==friend && peekItem<0,"inspect the same friend's next slot");
            Select("nightSeat"+first);
            focus=0;
            yield return end;
            CheckThat(pinnedGear<0 && peekItem<0 && nightSeat==first,"no preview leaks to teammate");
        }

        readonly (int,int,int,int,int,int,int)[,] forecasts=new (int,int,int,int,int,int,int)[4,C.FormBase];
        int futureSlot=-1;
        (int,int,int,int,int,int,int) ProjectedParts(NightKit k,int slot) =>
            (slot==3?k.CardCode(slot,Trip.Recipes):k.Items[slot],k.Form,k.Suit,k.Pieces,NightMix.Code(k),NightBonus.Id(k),
                slot>=4 && slot<=6?NightHabit.Department(k,slot):-1);

        void VerifyAward()
        {
            int slot=futureSlot;
            if(slot<0) return;
            CheckThat(C.RewardAt(slot)==Trip.Key,"next award stop "+slot);
            for(int i=0;i<game.Count;i++) {
                var k=Trip.Kits[i];
                int item=k.Items[slot];
                CheckThat(item>=0 && forecasts[i,item]==ProjectedParts(k,slot),"forecast mismatch "+i+"/"+item);
                peekFuture++;
            }
            futureSlot=-1;
        }

        UnityEngine.UI.Text firstKitWeight,firstKitOwner,firstKitClock,firstKitOrder;
        readonly UnityEngine.UI.Text[] firstKitNames=new UnityEngine.UI.Text[2],firstKitEffects=new UnityEngine.UI.Text[2];
        readonly UnityEngine.UI.Text[] firstKitNext=new UnityEngine.UI.Text[2];

        void CheckOpeningLinks()
        {
            var k=new NightKit();
            Array.Fill(k.Items,-1);
            var text=firstKitWeight.GetGenerationSettings(firstKitWeight.rectTransform.rect.size);
            var note=firstKitOrder.GetGenerationSettings(firstKitOrder.rectTransform.rect.size);
            int hands=0,forms=0,min=99;
            using(var measure=new TextGenerator()) {
                void Fits(string s,TextGenerationSettings style)
                {
                    CheckThat(measure.Populate(s,style) && measure.lineCount==1 &&
                        measure.characterCountVisible>=s.Length && measure.fontSizeUsedForBestFit>=20,
                        "opening combination line "+s+" size="+measure.fontSizeUsedForBestFit);
                    min=Math.Min(min,measure.fontSizeUsedForBestFit);
                }
                for(int item=0;item<C.FormBase;item++) {
                    if(!C.Fits(1,item)) continue;
                    k.Items[1]=item;
                    int other=C.Partners[k.Weapon];
                    for(int skill=0;skill<C.FormBase;skill++) {
                        if(!C.Fits(2,skill)) continue;
                        k.Items[2]=skill;
                        int family=skill/C.PerFamily;
                        // Vary the public family bias independently of the weapon.
                        int bias=(skill%C.PerFamily)==3?other:(k.Weapon+2)%C.Families;
                        k.Items[0]=(item%C.PerFamily==1?k.Weapon:bias)*C.PerFamily;
                        k.Support=k.Main==k.Weapon?bias:k.Weapon;
                        int saved=k.CardCode(2,true);
                        var left=OpeningLink(k,1,true,out string order);
                        var right=OpeningLink(k,2,true,out string rightOrder);
                        var basic=OpeningLink(k,2,false,out _);
                        CheckThat(left==basic && order==rightOrder && k.CardCode(2,true)==saved,
                            "both cards explain the same form with recipes off");
                        Fits(left,text);
                        Fits(order,note);
                        if(family==k.Weapon || family==other) {
                            CheckThat(left==right && left.Contains(C.Part[item]) && left.Contains(C.Part[skill]) &&
                                left.EndsWith(C.Label(saved)) && order.EndsWith(C.Part[skill]),"both form ingredients");
                            forms++;
                        } else {
                            CheckThat(left.Contains(C.Family[k.Weapon]) && left.Contains(C.Family[other]) &&
                                right.Contains(C.Family[family]) && right.Contains("비밀 메뉴") &&
                                !left.Contains("%") && !right.Contains("%"),"reachable second skill");
                            Fits(right,text);
                        }
                        hands++;
                    }
                }
            }
            CheckThat(hands==1536 && forms==192,"every opening hand");
            Debug.Log("FESTIVAL_OPENING_LINKS_OK hands="+hands+" forms="+forms+" min="+min);
        }

        void CheckKitLabels()
        {
            // The left card is focused, the right card still shows its short copy.
            var body=firstKitEffects[0];
            var first=firstKitEffects[1];
            var next=firstKitNext[1];
            var name=firstKitNames[1];
            var style=body.GetGenerationSettings(body.rectTransform.rect.size);
            var heading=name.GetGenerationSettings(name.rectTransform.rect.size);
            var lead=first.GetGenerationSettings(first.rectTransform.rect.size);
            var follow=next.GetGenerationSettings(next.rectTransform.rect.size);
            int count=0,small=99,shortSize=99;
            using(var measure=new TextGenerator()) {
                var owner=firstKitOwner.GetGenerationSettings(firstKitOwner.rectTransform.rect.size);
                const string longest="파도랜드야간마감직원의 장비";
                CheckThat(measure.Populate(longest,owner) && measure.characterCountVisible>=longest.Length &&
                    measure.lineCount==1 && measure.fontSizeUsedForBestFit>=21,"full crew name above opening cards");
                for(int code=0;code<C.SuitBase;code++) {
                    if(code<C.FormBase && !C.Fits(1,code) && !C.Fits(2,code)) continue;
                    string title=C.Label(code),effect=C.Info(code);
                    CheckThat(measure.Populate(title,heading) && measure.characterCountVisible>=title.Length &&
                        measure.fontSizeUsedForBestFit>=21,"opening item name "+code);
                    CheckThat(measure.Populate(effect,style) && measure.characterCountVisible>=effect.Length,
                        "opening item effect "+code);
                    int size=measure.fontSizeUsedForBestFit;
                    CheckThat(size>=18,"opening item size "+code+" "+size);
                    small=Math.Min(small,size);
                    var tip=GearTip.For(code);
                    void CheckLine(string line,TextGenerationSettings setup)
                    {
                        CheckThat(!string.IsNullOrWhiteSpace(line) && measure.Populate(line,setup) &&
                            measure.characterCountVisible>=line.Length && measure.lineCount==1 &&
                            measure.fontSizeUsedForBestFit>=22,"opening tip "+code+" "+line);
                        shortSize=Math.Min(shortSize,measure.fontSizeUsedForBestFit);
                    }
                    CheckLine(tip.First,lead);
                    CheckLine(tip.Second,follow);
                    count++;
                }
            }
            CheckThat(count==112,"all weapons, skills and forms");
            Debug.Log("FESTIVAL_FIRST_GEAR_LABELS_OK items="+count+" min="+small);
            Debug.Log("FESTIVAL_GEAR_TIPS_OK lines="+(count*2)+" min="+shortSize);
        }

        IEnumerator CheckFirstGear()
        {
            var end=new WaitForEndOfFrame();
            int start=game.Now,roll=game.Roll;
            bool mouse=focusMouse;
            focusMouse=false;
            CheckThat(OwnGear && studyOdds && gearSeat==me && !network && Trip.Key==0 &&
                !options.Exists(c=>c.Id=="nightChances") && options.Exists(c=>c.Id=="turnGuide") &&
                options[0].Id=="skip","open first bag at rest");
            PracticeRate=48;
            for(int i=0;i<6;i++) yield return end;
            PracticeRate=0;
            CheckThat(studyOdds && game.Now==start && game.Roll==roll,"first trip waits for the reader");
            CheckThat(firstKitOwner.text=="내 장비" && firstKitClock.text=="시작 대기","ready on your own time");
            Shot("first-kit");
            CheckOpeningLinks();
            for(int i=0;i<game.Count;i++) {
                int seat=PreviewSeat(i);
                focus=options.FindIndex(c=>c.Id=="nightSeat"+seat && c.Active);
                CheckThat(focus>=0,"crew switch "+seat);
                yield return end;
                var k=Trip.Kits[seat];
                CheckThat(gearSeat==seat && k.Cards(false)==6,"two even options on "+seat);
                string owner=seat==me?"내 장비":NameOf(seat)+"의 장비";
                CheckThat(firstKitOwner.text==owner && firstKitOwner.cachedTextGenerator.lineCount==1,
                    "show correct opening owner "+seat);
                for(int slot=1;slot<=2;slot++) {
                    int code=k.CardCode(slot,Trip.Recipes);
                    int pos=slot-1;
                    var tip=GearTip.For(code);
                    CheckThat(firstKitNames[pos].text==C.Label(code) && firstKitEffects[pos].text==tip.First &&
                        firstKitNext[pos].text==tip.Second,"displayed first choice "+seat+"/"+slot);
                    string id=slot==1?"nightGearWeapon":"nightGearSkill";
                    int index=options.FindIndex(c=>c.Id==id && c.Active);
                    CheckThat(index>=0,"card hover target "+slot);
                    focusMouse=true;
                    previousMouse=options[index].Bounds.center;
                    ui.Begin(); PaintPage();
                    string linkText=OpeningLink(k,slot,Trip.Recipes,out string orderText);
                    CheckThat(firstKitWeight.text==linkText && firstKitOrder.text==orderText &&
                        firstKitEffects[pos].text==C.Info(code) && !firstKitNext[pos] && firstKitNext[1-pos] &&
                        OwnGear && !ReadingNight && game.Roll==roll,"only one card under pointer "+slot);
                    previousMouse=ui.Pointer();
                    focusMouse=false;
                    focus=index;
                    yield return end;
                    CheckThat(firstKitWeight.text==linkText && firstKitOrder.text==orderText &&
                        firstKitEffects[pos].text==C.Info(code) && !firstKitNext[pos] && firstKitNext[1-pos] &&
                        game.Now==start && game.Roll==roll,"focus reads without starting or rerolling "+slot);
                    if(i==0 && slot==1) { CheckKitLabels(); Shot("first-kit-detail"); }
                    if(slot==2 || k.FormSlot<0) Shot("kit-link-"+seat+"-"+slot);
                    Confirm(options[focus].Id); yield return end;
                    CheckThat(ReadingNight && nightSheet && nightSeat==seat && nightSlot==slot,"gear inspection "+seat);
                    Select("nightClose"); yield return end;
                    CheckThat(gearSeat==seat && firstKitOwner.text==owner && OwnGear && studyOdds &&
                        options[focus].Id==id && firstKitEffects[pos].text==C.Info(code) && game.Now==start &&
                        game.Roll==roll,"return to the same opening card "+seat+"/"+slot);
                    focus=options.FindIndex(c=>c.Id=="nightSeat"+seat);
                    yield return end;
                    CheckThat(firstKitWeight.text.StartsWith("기질") && firstKitOrder.text.StartsWith("두 장이"),
                        "leaving a card restores both opening lines");
                }
                if(i==1 || k.FormSlot==2) Shot("first-kit-seat"+seat);
                focus=options.FindIndex(c=>c.Id=="nightGearOdds" && c.Active);
                CheckThat(focus>=0,"growth route for selected crew");
                yield return end;
                CheckThat(firstKitWeight && firstKitWeight.text.Contains(C.Family[k.Main]) &&
                    firstKitWeight.text.Contains(C.Family[k.Support]) &&
                    !firstKitWeight.text.Contains("%") && firstKitWeight.cachedTextGenerator.lineCount==1 &&
                    firstKitWeight.cachedTextGenerator.fontSizeUsedForBestFit>=20,"gear families for "+seat);
                if(i==1) Shot("first-kit-weights");
                Select("nightGearOdds"); yield return end;
                CheckThat(ReadingNight && nightSheet && nightSeat==seat && nightTab==3,"selected growth chances");
                if(i==1) Shot("first-kit-growth");
                Select("nightClose"); yield return end;
                CheckThat(gearSeat==seat && OwnGear && game.Now==start && game.Roll==roll,"same view after growth");
            }
            focus=options.FindIndex(c=>c.Id=="nightMore" && c.Active);
            CheckThat(focus>=0 && options[focus].Bounds.y<200,"rule details next to difficulty");
            yield return end;
            Shot("first-kit-odds");
            Select("nightMore"); yield return end;
            CheckThat(!OwnGear && nightMore && !teamGear && studyOdds,"show rules with no duplicate controls");
            Select("nightMore"); yield return end;
            CheckThat(OwnGear && !teamGear,"return to cards");
            Select("nightTeamGear"); yield return end;
            CheckThat(teamGear && !OwnGear && options.Exists(o=>o.Id=="nightChances") &&
                options.Exists(o=>o.Id=="nightWork"),"expanded deals");
            Shot("first-kit-team");
            Select("nightTeamGear"); yield return end;
            CheckThat(OwnGear && gearSeat==me && game.Now==start,"back to own first gear");
            Select("readMore"); yield return end;
            CheckThat(!studyOdds && firstKitClock.text=="자동 시작" && game.Roll==roll,"optional countdown");
            Shot("first-kit-auto");
            Select("readMore"); yield return end;
            CheckThat(studyOdds && firstKitClock.text=="시작 대기" && game.Roll==roll,"stop countdown without reroll");
            Select("nightTeamGear"); yield return end;
            focusMouse=mouse;
            Debug.Log("FESTIVAL_FIRST_GEAR_OK seats="+game.Count+" slots="+(game.Count*2));
            Debug.Log("FESTIVAL_GEAR_FOCUS_OK hover="+(game.Count*2)+" keyboard="+(game.Count*2));
        }

        void CheckDropLinks()
        {
            var k=new NightKit();
            Array.Fill(k.Items,-1);
            int checks=0;
            void Check(int slot,int mask,string word) {
                string label=DropCombination(k,slot,out int linked);
                CheckThat(linked==mask && (word==null?label==null:label.Contains(word)),
                    "new combination "+slot+"/"+mask+" got "+linked+" "+label);
                checks++;
            }
            const int weapon=1<<1,first=1<<2,second=1<<3,head=1<<7,body=1<<8,foot=1<<9;
            for(int i=0;i<C.Families;i++) {
                int family=i*C.PerFamily,other=(i+1)%C.Families*C.PerFamily;
                k.Items[1]=family+C.Kind(1);
                k.Items[2]=family+C.Kind(2);
                k.Items[3]=-1;
                Check(1,weapon|first,"변형");
                k.Items[3]=k.Items[2]+1;
                Check(3,first|second,"비밀 메뉴");
                k.Items[3]=other+C.Kind(3);
                Check(3,weapon|first|second,"환승");
                k.Items[7]=family+C.Kind(7);
                k.Items[8]=family+C.Kind(8);
                k.Items[9]=-1;
                Check(7,0,null);
                Check(8,head|body,"2세트");
                k.Items[9]=family+C.Kind(9);
                Check(9,head|body|foot,"3세트");
                k.Items[7]=other+C.Kind(7);
                Check(9,head|body|foot,C.Part[k.Items[7]]);
                k.Items[7]=family+C.Kind(7);
                k.Items[8]=other+C.Kind(8);
                Check(9,head|body|foot,C.Part[k.Items[8]]);
                k.Items[8]=family+C.Kind(8);
                k.Items[9]=other+C.Kind(9);
                Check(9,head|body|foot,C.Part[k.Items[9]]);
                k.Items[8]=(i+2)%C.Families*C.PerFamily+C.Kind(8);
                Check(9,head|body|foot,"짝짝이");
                k.Items[10]=family+C.Kind(10);
                k.Items[11]=other+C.Kind(11);
                Check(11,(1<<10)|(1<<11),NightRibbon.Names[NightRibbon.Id(k)]);
            }
            Debug.Log("FESTIVAL_DROP_LINKS_OK cases="+checks);
        }

        IEnumerator CheckDropCards()
        {
            var n=Trip;
            int slot=DropSlot(n.Key);
            int saved=focus;
            bool mouse=focusMouse;
            int turn=game.Now;
            focusMouse=false;
            int smallest=100,receipt=100,links=0;
            if(n.Key==0) CheckDropLinks();
            var end=new WaitForEndOfFrame();
            for(int i=0;i<game.Count;i++) {
                var k=n.Kits[i];
                focus=options.FindIndex(c=>c.Id=="nightSeat"+i && c.Active);
                CheckThat(focus>=0,"available drop card "+i);
                yield return end;
                receipt=System.Math.Min(receipt,CheckReceipt(slot,i));
                var text=activeDropText;
                int code=k.CardCode(slot,n.Recipes);
                CheckThat(dropOriginal && dropOriginal.text.StartsWith(C.Part[k.Items[slot]]) &&
                    dropOriginal.text.EndsWith(C.Family[k.Items[slot]/C.PerFamily]+" 계열") && dropOriginal.cachedTextGenerator.lineCount==1 &&
                    dropOriginal.cachedTextGenerator.fontSizeUsedForBestFit>=18,"preserve focused draw "+slot+"/"+i);
                if(dropParts!=0) {
                    CheckThat(dropChain && C.Bits(dropParts)>=2 && (dropParts&(1<<slot))!=0 &&
                        dropChain.cachedTextGenerator.lineCount==1 && dropChain.cachedTextGenerator.fontSizeUsedForBestFit>=18,
                        "combo header "+slot+"/"+i+" "+dropChain?.text);
                    for(int j=0;j<C.Slots;j++) if((dropParts&(1<<j))!=0) CheckThat(C.Fits(j,k.Items[j]),"real ingredient "+j);
                    links++;
                    if(links==1 || slot==3 || slot==9) Shot("combo"+n.Key+"-"+i);
                } else CheckThat(!dropChain,"no stale combo "+slot+"/"+i);
                CheckThat(text && text.text==C.Info(code) && text.text.Length>0 && game.Now==turn && !nightSheet,
                    "correct card without opening sheet "+n.Key+"/"+i);
                if(n.Key==0 && i==0) CheckDropText(text);
                smallest=System.Math.Min(smallest,text.cachedTextGenerator.fontSizeUsedForBestFit);
                if(i==1 || code>=C.FormBase) Shot("unfold"+n.Key+"-"+i);
            }
            shownOrigin=null;
            Select("nightSeat"+(game.Count-1)); yield return end;
            CheckThat(nightSheet && nightSeat==game.Count-1 && nightSlot==slot,"jump to new slot "+slot);
            CheckGearGrid(n.Kits[nightSeat]);
            if(n.Key==0 || n.Key==15 || n.Key==20) Shot("gear-grid"+n.Key);
            CheckStripLabel(shownOrigin,Arrival(C.RewardAt(slot)));
            if(n.Key==20) {
                int rares=0,checkedSlots=0;
                for(int s=0;s<game.Count;s++) {
                    Select("nightSeat"+s); yield return end;
                    for(int j=0;j<C.Slots;j++) {
                        shownOrigin=null;
                        Select("nightSlot"+j); yield return end;
                        var kit=n.Kits[s];
                        CheckGearGrid(kit);
                        CheckThat(shownOrigin && shownOrigin.text==Arrival(C.RewardAt(j)) &&
                            shownOrigin.cachedTextGenerator.fontSizeUsedForBestFit>=18,"source after final gift "+s+"/"+j);
                        if(UnlikelyDraw(kit,j) && ++rares==1) Shot("drop-star");
                        checkedSlots++;
                    }
                }
                CheckThat(rares>0,"at least one rare draw");
                Debug.Log("FESTIVAL_RECEIPTS_OK labels="+checkedSlots+" stars="+rares);
            }
            Select("nightClose"); yield return end;
            focus=saved;
            focusMouse=mouse;
            yield return end;
            Debug.Log("FESTIVAL_DROP_OK step="+n.Key+" slot="+slot+" size="+smallest+" seats="+game.Count+" receipt="+receipt+" links="+links);
        }

        void CheckRulePanels()
        {
            CheckThat(nightMore && prediction.Battles==2048 && prediction.Trials==(Trip.LastFight?2048:192),
                "two sample sizes "+Trip.Key);
            var labels=GetComponentsInChildren<UnityEngine.UI.Text>();
            var k=Trip.Kits[me];
            foreach(string value in new[]{"공격과 회복","주력 계열","보조 계열",C.Family[k.Main],C.Family[k.Support]}) {
                var label=Array.Find(labels,c=>c.isActiveAndEnabled && c.text==value);
                CheckThat(label!=null && label.cachedTextGenerator.lineCount==1 &&
                    label.cachedTextGenerator.fontSizeUsedForBestFit>=22,"readable rule or family "+value);
            }
            CheckThat(!Array.Exists(labels,c=>c.isActiveAndEnabled &&
                (c.text.Contains("승률") || c.text.Contains("판 중 "))),"no projected results");
            if(Trip.LastFight) CheckThat(prediction.Wins==prediction.Escapes,"only one remaining fight");
        }

        void CheckExpeditionOdds()
        {
            var chances=ActionOdds.ForTeam(game.Rule);
            int[] expected={chances.Attack,chances.Misfire,chances.Heal,chances.Gift};
            for(int i=0;i<4;i++)
                CheckThat(OddsFaces[i]==expected[i] && OddsValues[i]==ActionOdds.Percent(expected[i])+"%",
                    "expedition opening odds "+Trip.Key+" column "+i);
            CheckThat(prediction.Battles>0 && WinGuess()!="…" && WinGuess(true)!="—","expedition estimates ready");
        }

        IEnumerator SetPreviewDetails(bool show)
        {
            var end=new WaitForEndOfFrame();
            // Even an already expanded first hand must leave the caller at
            // the end of a rendered frame, before it presses the next link.
            if(show?ReadingExtras:!nightMore) { yield return end; yield break; }
            int frame=Time.frameCount;
            Select("nightMore");
            yield return end;
            if(Time.frameCount==frame) yield return end;
            CheckThat(nightMore==show && !comparing && !ReadingNight,"switch preview details");
        }

        IEnumerator CheckPreviewControls()
        {
            var end=new WaitForEndOfFrame();
            int time=game.Now,roll=game.Roll;
            bool mouse=focusMouse;
            focusMouse=false;
            CheckThat(!studyOdds && IncidentLeft,"running draw before direct comparison");
            Activate("nightCompare");
            PracticeRate=48;
            for(int i=0;i<6;i++) yield return end;
            PracticeRate=0;
            CheckThat(comparing && studyOdds && options[focus].Id=="nightCompare" &&
                game.Now==time && game.Roll==roll,"local draw held on direct comparison");
            Shot("brief-hold4");
            Select("nightCompare"); yield return end;
            CheckThat(!ReadingExtras && options[focus].Id=="nightMore","return to visible details button");
            Select("readMore"); yield return end;
            CheckThat(!studyOdds,"resume after direct comparison");
            var button=options.Find(c=>c.Id=="nightMore" && c.Active);
            CheckThat(button!=null && ClickOption(button.Bounds.center),"mouse opens odds");
            yield return end;
            CheckThat(nightMore && studyOdds && options[focus].Id=="nightMore","details restores focus");
            Shot("brief-more4");
            foreach(string id in new[]{"nightWork","nightChances","nightSheet","turnGuide"}) {
                focus=options.FindIndex(c=>c.Id==id && c.Active);
                CheckThat(focus>=0,"preview link "+id);
                Confirm(id); yield return end;
                bool guide=id=="turnGuide";
                CheckThat(guide?turnGuide:ReadingNight,"opens "+id);
                if(guide) ToggleTurnGuide();
                else Select("nightClose");
                yield return end;
                CheckThat(nightMore && !ReadingNight && !turnGuide && options[focus].Id==id &&
                    game.Now==time && game.Roll==roll,"return to "+id);
            }
            Select("nightMore"); yield return end;
            CheckThat(!ReadingExtras && options[focus].Id=="nightMore","keyboard back from details");
            focusMouse=mouse;
            Debug.Log("FESTIVAL_PREVIEW_NAV_OK links=4 held=6 resumed=1");
        }

        IEnumerator CheckIncidentPreview()
        {
            var end=new WaitForEndOfFrame();
            int step=Trip.Key,now=game.Now,roll=game.Roll,wish=Trip.Kits[me].Wish;
            bool available=Trip.HasCup || Trip.HasBall || Trip.HasKick || Trip.HasCharm;
            if(!ReadingExtras) {
                CheckThat(options.Exists(c=>c.Id=="nightMore") && options.Exists(c=>c.Id=="nightSheet") &&
                    options.Exists(c=>c.Id=="turnGuide") &&
                    !options.Exists(c=>c.Id=="nightCompare" || c.Id=="nightWork" || c.Id=="nightChances"),
                    "compact preview "+step);
            }
            if(step==4 && game.Count==4) yield return CheckPreviewControls();
            yield return SetPreviewDetails(true);
            CheckThat(options.Exists(c=>c.Id=="nightChances") && options.Exists(c=>c.Id=="nightWork") &&
                !comparing && options.Exists(c=>c.Id=="nightCompare")==(step!=3),"incident availability "+step);
            if(step==3) { yield return SetPreviewDetails(false); yield break; }
            Select("nightCompare"); yield return end;
            if(!available) {
                int expected=Trip.Leg<2?OpenDrink(Trip.Leg).Owner:Trip.Leg<4?OpenDodgeNote(Trip.Leg).Owner:
                    OpenKickNote(Trip.Leg).Owner;
                CheckThat(nightSheet && nightTab==6 && !comparing && nightSeat==expected,"incident receipt "+step);
                CheckThat(drinkPanel?cupLeg==Trip.Leg:dodgePanel?courtLeg==Trip.Leg:kickLeg==Trip.Leg,"receipt leg "+step);
                Select("nightClose"); yield return end;
            } else {
                int count=game.Count;
                bool pairs=Trip.HasBall;
                int expected=pairs?count*(count-1):count;
                CheckThat(comparing && !nightMore && !nightSheet &&
                    options.FindAll(c=>c.Active && c.Id.StartsWith("nightPair")).Count==expected,
                    "incident cells "+step+" compare="+comparing+" visible="+options.Count+" expected="+expected);
                CheckExpeditionOdds();
                if(count==4) Shot("compare-"+step);
                if(HaveTools && Trip.Boss) {
                    Select("nightTune"); yield return end;
                    CheckThat(ReadingNight && nightTab==6 && tunePanel && !charmPanel &&
                        Technician!=nightSeat && !OpenTune(Trip.Leg).Seen && game.Now==now && game.Roll==roll,
                        "repair before boss "+step);
                    if(count==4) Shot("compare-repair-"+step);
                    Select("nightClose"); yield return end;
                    CheckThat(comparing && !ReadingNight,"repair back to odds");
                }
                if(Trip.Round==0 || Trip.GiftRound || Trip.Final) {
                    for(int sender=0;sender<(pairs?count:1);sender++)
                        for(int owner=0;owner<count;owner++) {
                            if(pairs && owner==sender) continue;
                            Select("nightPair"+(sender*4+owner)); yield return end;
                            CheckThat(nightSheet && nightTab==6 && nightSeat==owner &&
                                (pairs?dodgePanel && CurrentPitcher==sender:Trip.HasKick?kickPanel:
                                    Trip.HasCup?drinkPanel && !DrinkFor(owner).Seen:charmPanel && PendantPage==Trip.Leg),
                                "incident inspect "+step+"/"+sender+"/"+owner);
                            if(count==4 && sender==0 && owner==1) Shot("compare-inspect-"+step);
                            Select("nightClose"); yield return end;
                            CheckThat(comparing && !nightSheet,"return to comparison");
                        }
                }
                Select("nightMore"); yield return end;
                CheckThat(!comparing && nightMore && studyOdds,"hold solo estimate instead of comparison");
                Select("nightCompare"); yield return end;
                CheckThat(comparing && !nightMore,"comparison replaces estimate");
                Select("nightCompare"); yield return end;
                CheckThat(!comparing && nightMore,"return to previous details after comparison");
            }
            yield return SetPreviewDetails(false);
            CheckThat(!comparing && !nightMore && !ReadingNight && game.Now==now && game.Roll==roll &&
                Trip.Kits[me].Wish==wish && Trip.Key==step,"preview leaves simulation intact "+step);
        }

        IEnumerator CheckSmallerTeams()
        {
            var end=new WaitForEndOfFrame();
            int seatsBefore=me,opened=0,blank=0;
            var veteran=journal;
            journal=new NightArchive(System.IO.Path.Combine(folder,"smaller-teams"));
            CheckThat(journal.Writable && Notes.Shifts==0,"empty small crew archive");
            game=null; local=null;
            for(int count=2;count<=3;count++) {
                me=count-1;
                var seats=count==2?new[]{1,2}:new[]{0,2,3};
                for(int version=0;version<2;version++) {
                    var room=Match.ForNight(618,seats,new NightRoutes(19).Next(),31)
                        .WithTurns(kicks:version==1);
                    game=room.State;
                    nightMode=true; Go(Page.Game);
                    foreach(int key in new[]{0,7,8,16}) {
                        while(Trip.Key<key && game.Phase!=Phase.Result) room.NextNightBeat();
                        CheckThat(game.Phase==Phase.Draw && Trip.Key==key,"team size opening "+count+"/"+key);
                        float stop=Clock+14;
                        do { yield return end; } while(prediction.Battles==0 && Clock<stop);
                        CheckExpeditionOdds();
                        if(version==0 && key==16) {
                            CheckThat(CurrentIncident==Incident.None && !options.Exists(c=>c.Id=="nightCompare"),
                                "prior version no shoes");
                            blank++;
                            continue;
                        }
                        if(version==0) continue;
                        if(key==0) {
                            CheckThat(OwnGear && gearSeat==me && options.Exists(c=>c.Id=="nightTeamGear"),
                                "initial loadout of smaller team "+count);
                            Shot("first-kit-"+count);
                            Select("nightTeamGear"); yield return end;
                        }
                        yield return CheckIncidentPreview();
                        yield return SetPreviewDetails(true);
                        Select("nightCompare"); yield return end;
                        Shot("pair-"+count+"-"+key);
                        Select("nightCompare"); yield return end;
                        yield return SetPreviewDetails(false);
                        opened++;
                    }
                    game=null; Go(Page.NightHome); yield return end;
                }
            }
            me=seatsBefore;
            CheckThat(Notes.Shifts==16,"four small team samples credited through district four");
            journal=veteran;
            journal.Reload();
            CheckThat(Notes.Shifts==72 && opened==8 && blank==2,"smaller crews and disabled previews");
            Debug.Log("FESTIVAL_PREVIEWS_OK players=2,3,4 small="+opened+" off="+blank);
        }

        IEnumerator CheckStreetTrial()
        {
            var end=new WaitForEndOfFrame();
            Select("nightPickRoad"); yield return end;
            CheckThat(page==Page.Journal && journalTab==2,"road picker from departure");
            Select("nightNext"); yield return end;
            Select("nightZone0"); yield return end;
            Select("nightIndex2"); yield return end;
            Shot("picker");
            Select("nightSpecies1"); yield return end;
            CheckThat(streetInfo==1 && journalItem==2,"read another unit without changing the road");
            Shot("picker-skill");
            Select("nightSpecies2"); yield return end;
            CheckThat(streetInfo==2,"third monster skill");
            Select("nightPractice"); yield return end;
            CheckThat(trialZone==5 && page==Page.Draft,"practice at the wave pool");
            Select("back"); yield return end;
            CheckThat(page==Page.Journal && journalPage==1 && journalItem==2 && trialZone<0,"return to same map");
            Select("nightPractice"); yield return end;
            Select("hero2"); yield return end;
            Shot("road-draft");
            Select("start"); yield return end;
            CheckThat(OnNight && Trip.IsStreetTrial && Trip.CanReroll && studyOdds,"street deck");
            string id=Trip.Id;
            int beforeRoll=game.Turn.Level;
            Select("nightRoll"); yield return end;
            CheckThat(Trip.Id!=id && Trip.Zone==5 && game.Turn.Level==beforeRoll,"same road and level, new draw");
            uint seed=1;
            for(;seed<=100;seed++) {
                var run=PracticeRound.RegularStreet(seed,me,5,Notes.Shelf);
                while(run.State.Phase!=Phase.Result && run.State.Now<75000) StepPractice(run);
                if(run.State.Won) break;
            }
            CheckThat(seed<=100,"clear example");
            shiftLevel=0; // Same rules as the RegularStreet search above.
            Practice(seed); yield return end;
            for(int i=0;i<3;i++) {
                float deadline=Clock+15;
                while(prediction.Battles==0 && Clock<deadline) yield return end;
                CheckThat(Trip.IsStreetTrial && Trip.Round==i && game.Phase==Phase.Draw && Trip.Valid(game)
                    && prediction.Battles>0 && studyOdds==(i==0) && Trip.CanReroll==(i==0),"street forecast "+i);
                if(i==0) {
                    string trialBeforePreview=Trip.Id;
                    Shot("road-roll");
                    Select("nightMore"); yield return end;
                    CheckRulePanels();
                    Shot("estimate-street");
                    Select("nightMore"); yield return end;
                    Select("nightSpeciesNext"); yield return end;
                    CheckThat(streetInfo==1 && Trip.Id==trialBeforePreview && Trip.Round==0,"skill preview");
                    Select("nightSpecies2"); yield return end;
                    CheckThat(streetInfo==2 && Trip.Pack.Acting==-1,"skill preview without a roll");
                    Shot("road-skill");
                    Select("nightSheet"); yield return end;
                    Select("nightTab1"); yield return end;
                    CheckThat(RouteOutcome(Trip.Key)==-1,"open road must not read as a loss");
                    Shot("road-trail");
                    Select("nightClose"); yield return end;
                } else {
                    for(int t=0;t<29;t++) StepPractice(local);
                    yield return end;
                    Select("readMore"); yield return end;
                    CheckThat(studyOdds && !Trip.CanReroll,"read instead of reroll");
                    Shot("road-between"+i);
                }
                Select("skip"); yield return end;
                CheckThat(Street && InFight && StampTurn(7),"trial input "+i);
                for(int t=0;t<4;t++) StepPractice(local);
                yield return end;
                Shot("road-fight"+i);
                while(InFight && game.Now<75000) StepPractice(local);
                CheckThat(Replay && game.Enemy==0,"street trial pass "+i);
                while(Replay && game.Now<75000) StepPractice(local);
                yield return end;
            }
            CheckThat(game.Phase==Phase.Result && game.Won && Trip.Wins==3 && Trip.Valid(game) &&
                Notes.Shifts==0 && Notes.Found==0 && !journal.Settle(game,me),"no trial save");
            CheckThat(RouteOutcome(Trip.Key)==1,"closed road result");
            Shot("road-end");
            Select("again"); yield return end;
            CheckThat(Trip.Zone==5 && Trip.Round==0 && studyOdds,"replay chosen street");
            Toggle(); yield return end;
            VisibleLines("구역 선택");
            Select("nightReturn"); yield return end;
            CheckThat(page==Page.Journal && trialZone<0 && !studyOdds && !menu && journalPage==1 && journalItem==2,
                "leave practice through pause, return to the same zone");
            Select("nightHome"); yield return end;
            CheckThat(page==Page.NightHome && !bossTrial && Notes.Shifts==0,"leave street practice");
            Debug.Log("FESTIVAL_ROADTRIAL_OK zone=5 streets=3 writes=0");
        }

        IEnumerator CheckNight()
        {
            if(!string.IsNullOrEmpty(Arg("stamps"))) {
                yield return CheckStampUpgrade(Arg("stamps")); yield break;
            }
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            CheckThat(journal.Writable && Notes.Shifts==0,"new book");
            CheckNightArt();
            Shot("home");
            Select("nightHome"); yield return end;
            Shot("departure");
            yield return CheckStreetTrial();
            yield return CheckTrial();
            Select("nightJournal"); yield return end;
            Select("nightBook1"); yield return end;
            for(int f=0;f<16;f++) {
                CheckThat(journalPage==f,"page order");
                Select("nightIndex"+(f%2==0?13:15)); yield return end;
                if(f==0 || f==15) Shot("gear"+f);
                if(f==12) {
                    Select("nightIndex14"); yield return end;
                    Shot("form-art");
                    Select("nightIndex17"); yield return end;
                    Shot("suit-art");
                }
                Select("nightNext"); yield return end;
            }
            Select("nightBook2"); yield return end;
            for(int j=0;j<6;j++) {
                for(int row=0;row<5;row++) {
                    Select("nightIndex"+(row*4+3)); yield return end;
                    CheckThat(journalItem==row*4+3,"zone preview "+(5*j+row));
                }
                Shot("leg"+j);
                Select("nightNext"); yield return end;
            }
            Select("nightBook3"); yield return end;
            Select("nightIndex11"); yield return end;
            Shot("pin-locked");
            Select("nightBook4"); yield return end;
            Shot("wall-empty");
            Select("nightHome"); yield return end;
            Select("nightSolo"); yield return end;
            CheckThat(nightMode && page==Page.Draft,"draft from departure");
            Shot("draft");
            nightRoutes=new NightRoutes(3271);
            uint seed=NightShowcase(new NightRoutes(3271).Next(),out int hero);
            Select("hero"+hero); yield return end;
            CheckThat(options.Exists(c=>c.Id=="start" && c.Active),"can start expedition");
            shiftLevel=0; // NightShowcase searches the default WithTurns rules.
            Practice(seed);
            yield return end;
            int battles=0,legs=0,signFrames=0,earnedShots=0,contractShots=0;
            bool groupDetails=false,wideDetails=false;
            bool strong=false,chain=false,swap=false,flight=false,mixWind=false,mixReceipt=false;
            while(game.Phase!=Phase.Result && battles<24) {
                var n=Trip;
                int step=n.Key;
                CheckThat(OnNight && game.Phase==Phase.Draw && !HasCard && n.Valid(game),"valid opening "+step);
                float stop=Clock+14;
                while(prediction.Battles==0 && Clock<stop) yield return end;
                CheckThat(prediction.Battles==Match.NightOdds.Samples && prediction.Trials>0 && nightKey==step,
                    "live forecasts at "+step);
                VerifyAward();
                CheckExpeditionOdds();
                CheckThat(options.Count>0 && options[0].Id=="skip","primary action starts stage "+step);
                if(step==0) yield return CheckFirstGear();
                if(step==0 || step==4 || step==9 || step==11) Shot("brief"+step);
                yield return CheckIncidentPreview();
                if(n.Round==0 || n.Boss) {
                    CheckThat(HasTraffic && n.Passes.Length==3,"traffic active "+step);
                    CheckThat(StampAt(n.Leg)==RouteStamp.Here && options.Exists(c=>c.Id=="nightRoute"),"present station "+step);
                    int ticketIcons=0;
                    for(int station=0;station<6;station++) {
                        if(StampAt(station)==RouteStamp.Ticket) ticketIcons++;
                        if(station>n.Leg) CheckThat(StampAt(station)==RouteStamp.Ahead,"future station");
                    }
                    CheckThat(ticketIcons==n.Tickets,"ticket punches match inventory");
                    if(step==0) {
                        Select("nightRoute"); yield return end;
                        CheckThat(nightSheet && nightTab==1 && RouteGoal(0,0)==NightCatalog.StreetNames[(int)n.Goal] &&
                            RouteGoal(0,1)=="미정" && RouteGoal(0,2)=="미정" && RouteGoal(1,0)=="미정",
                            "only the current draw may replace pending goals");
                        VisibleLines("2길   미정");
                        Shot("route-first");
                        Select("nightClose"); yield return end;
                    }
                    if(step==23) {
                        Select("nightRoute"); yield return end;
                        CheckThat(nightSheet && nightTab==1,"open route before last fight");
                        Shot("route-final");
                        Select("nightClose"); yield return end;
                    }
                    if(n.Round==0) Select("nightTraffic");
                    else Select("nightSheet");
                    yield return end;
                    if(n.Boss) {
                        Select(DirectoryButton); yield return end;
                        Select("nightTab8"); yield return end;
                    }
                    CheckThat(nightSheet && nightTab==8 && options.Exists(c=>c.Id==DirectoryButton),"lane record "+step);
                    if(n.Round==0) CheckThat(Array.TrueForAll(n.Passes,lane=>!lane.Seen),"unused roads");
                    else CheckThat(!Array.Exists(n.Passes,lane=>lane.Seen && !lane.Hit),"past lanes");
                    Shot("lanes"+step);
                    Select("nightClose"); yield return end;
                }
                if(n.Round==0) {
                    Select("nightSheet"); yield return end;
                    Select(DirectoryButton); yield return end;
                    CheckThat(sheetDirectory && SheetTitle(6)==(n.Leg<2?"리필 컵":n.Leg<4?NightDodge.Title:NightKick.Title) &&
                        !options.Exists(o=>o.Id=="nightSeat0"),"street equipment link "+step);
                    Shot("directory-"+n.Leg);
                    Select("nightTab7"); yield return end;
                    CheckThat(nightSheet && HasCarry && n.Cases.Length==n.Leg && nightTab==7 &&
                        (n.Leg==0 || n.CanDeliver),"new parcel "+n.Leg);
                    Shot("inbox"+n.Leg);
                    Select("nightClose"); yield return end;
                }
                if(step==0 || step==15) {
                    yield return SetPreviewDetails(true);
                    Select("nightChances"); yield return end;
                    Select("nightMix"); yield return end;
                    CheckThat(HasMix && nightTab==6 && nightSeat==me && SheetCount==10 && HasCarry && HasTraffic,"three-outcome forecast");
                    Shot(step==0?"gear-forecast":"gear-set");
                    if(step==15) {
                        int friend=Array.FindIndex(n.Kits,a=>NightMix.Code(a)>=0);
                        CheckThat(friend>=0 && friend!=me,"mismatched equipment on teammate");
                        Select("nightSeat"+friend); yield return end;
                        CheckThat(nightSeat==friend && nightTab==6,"gear friend");
                        Shot("gear-mixed");
                    }
                    Select("nightClose"); yield return end;
                    yield return SetPreviewDetails(false);
                }
                if(n.NewReward && DropSlot(step)>=0 && !n.GiftRound) yield return CheckDropCards();
                if(step==0 || step==3 || step==15 || step==23) {
                    yield return SetPreviewDetails(true);
                    Select("nightWork"); yield return end;
                    CheckThat(nightSheet && nightTab==4 && n.Earned(n.Leg)==n.PunchesLeft,"work sheet at "+step);
                    Shot("work"+step);
                    Select("nightSeat"+((me+1)%4)); yield return end;
                    CheckThat(nightTab==4 && nightSeat!=me,"coworker contract");
                    Select("nightClose"); yield return end;
                    yield return SetPreviewDetails(false);
                }
                if(step==0) {
                    Shot("reveal");
                    if(studyOdds) { Select("readMore"); yield return end; }
                    CheckThat(!studyOdds,"resume after browsing");
                    Select("readMore"); yield return end;
                    CheckThat(studyOdds,"pause draw");
                    Select("nightMore"); yield return end;
                    CheckRulePanels();
                    Shot("odds");
                    Select("nightMore"); yield return end;
                    Select("nightSeat"+((me+1)%4)); yield return end;
                    CheckThat(nightSheet && nightSeat!=me,"friend inspector");
                    Shot("friend");
                    Select("nightTab1"); yield return end;
                    Shot("route");
                    Select("nightClose"); yield return end;
                }
                int nextSlot=new NightOutlook(n.Kits[me]).Next;
                bool beforeDrop=nextSlot>=3 && nextSlot<=10 && C.RewardAt(nextSlot)==step+1;
                if(beforeDrop || step==0 || step==4 || step==8 || step==12 || step==16 || step==19 || step==20) {
                    yield return SetPreviewDetails(true);
                    Select("nightChances"); yield return end;
                    CheckThat(nightSheet && nightTab==3 && nightSeat==me,"build odds "+step);
                    Shot("chances"+step);
                    if(beforeDrop || step==0 || nextSlot<0 || nextSlot==11) yield return CheckPossibilities();
                    Select("nightSeat"+((me+1)%4)); yield return end;
                    CheckThat(nightTab==3 && nightSeat!=me,"friend odds "+step);
                    if(step==8) Shot("friend-odds");
                    Select("nightClose"); yield return end;
                    yield return SetPreviewDetails(false);
                }
                if(n.GiftRound) {
                    for(int tick=0;tick<80;tick++) StepPractice(local);
                    Select("nightWish2"); yield return end;
                    CheckThat(n.Kits[me].Wish==2,"gift preference");
                    Shot("wish");
                }
                if(step==20 || n.Final) {
                    Shot(n.Final?"final-reveal":"last-stop");
                    Select("nightSheet"); yield return end;
                    Select("nightSlot"+(n.Final?11:8)); yield return end;
                    Shot(n.Final?"gift-effect":"set");
                    if(n.Final) {
                        Select("nightSlot"+n.Kits[me].FormSlot); yield return end;
                        Shot("transform");
                    }
                    Select("nightClose"); yield return end;
                }
                if(n.NewReward && step!=0) Shot("drop"+step);
                if(n.Boss) {
                    Select("nightMore"); yield return end;
                    CheckRulePanels();
                    if(step==3 || step==23) Shot("estimate-"+step);
                    Select("nightMore"); yield return end;
                }
                if(!n.Boss && n.Round>0) {
                    for(int t=0;t<26;t++) StepPractice(local);
                    yield return end;
                    Shot("approach"+step);
                    if(step==1) {
                        Select("nightMore"); yield return end;
                        CheckRulePanels();
                        Shot("mob-odds");
                        Select("nightMore"); yield return end;
                    }
                }
                Select("skip"); yield return end;
                CheckThat(InFight && !nightSheet && !studyOdds && n.Valid(game),"fight "+step);
                if(step==3) {
                    int now=game.Now;
                    Select("turnCut"); yield return end;
                    CheckThat(ComicOpen && game.Picking && !StampTurn(5),"boss keeps stamp until close");
                    comicAt=Clock-3; yield return end;
                    Shot("strip");
                    Select("turnCutBack"); yield return end;
                    CheckThat(!ComicOpen && game.Now==now && game.Picking,"hand still waits");
                }
                CheckThat(StampTurn(5),"direct input");
                bool captured=false,reinforced=false,splashed=false;
                while(InFight && game.Now<75000) {
                    StepPractice(local);
                    turnJournal.Observe(game);
                    if(game.Picking && game.Turn.Number>1 && (!groupDetails && Street || !wideDetails && turnJournal.Count>12)) {
                        yield return end;
                        Select("turnRecap"); yield return end;
                        CheckThat(turnJournal.Pinned && turnJournal.Known==turnJournal.Count &&
                            options.Exists(o=>o.Id==TurnButtons[1] && o.Active),"all actions visible while picking");
                        if(turnJournal.Count>12) {
                            Shot("turnWide");
                            wideDetails=true;
                        } else Shot("turnGroup");
                        groupDetails|=Street;
                        for(int wait=0;wait<12 && game.Picking;wait++) StepPractice(local);
                        yield return end;
                        CheckThat(!turnJournal.Pinned && turnJournal.Count==0,"fresh turn clears pinned details");
                    }
                    var h=game.Latest;
                    if(h==null || !InFight) continue;
                    int age=game.Now-h.At;
                    if(!mixWind && n.Mixing(game) && age==14) {
                        yield return end;
                        CheckThat(n.Valid(game) && n.Kits[n.MixBy].MixFace==0,"gear windup");
                        Shot("gear-wind"); mixWind=true;
                    }
                    if(!mixReceipt && NightMix.Is(h.Source-1) && age==4) {
                        yield return end;
                        Shot("gear-delivery");
                        Select("nightSheet"); yield return end;
                        Select(DirectoryButton); yield return end;
                        Select("nightTab6"); yield return end;
                        Select("nightSeat"+h.From); yield return end;
                        var owner=n.Kits[nightSeat];
                        CheckThat(n.Valid(game) && owner.MixFace>0 && owner.MixAt==h.At && owner.MixDelta==h.Delta,"visible mix outcome");
                        Shot("gear-result");
                        Select("nightClose"); yield return end;
                        mixReceipt=true;
                    }
                    if(!captured && !n.Boss && game.Age>=9) {
                        yield return end;
                        captured=true;
                        CheckThat(visibleUnits!=0 && n.Pack.Trail.Count==game.Hits.Count,"group "+step);
                        Shot("pack"+step);
                    }
                    if(!n.Boss && !reinforced && n.Pack.LastEntry>0 && game.Now-n.Pack.LastEntry==8) {
                        yield return end;
                        reinforced=true;
                        AssertGauges(new HitBeat(game,Present));
                        Shot("entry"+step);
                    }
                    if(!n.Boss && (age==4 || age==7) && n.Pack.Trail[n.Pack.Trail.Count-1].Spill!=0) {
                        yield return end;
                        CheckStreetSigns(step);
                        signFrames++;
                        if(!splashed) { splashed=true; Shot("sweep"+step); }
                    }
                    if(!captured && n.Boss && age==3 && game.Hits.Count>=5) {
                        yield return end;
                        captured=true;
                        Shot("battle"+n.Leg);
                    } else if(age==0 && h.Source>0 && h.From>=0 && h.Delta<0 && !flight) {
                        yield return end;
                        Shot("travel"); flight=true;
                    } else if(age==3 && n.TaskDone && game.Now-n.WorkAt==3 && earnedShots<2) {
                        yield return end;
                        Shot("stamp"+(++earnedShots));
                    } else if(age==3 && h.Combo>0 && contractShots<2) {
                        yield return end;
                        Shot("combo"+(++contractShots));
                        CheckThat(workSubject==h.From && options.Exists(c=>c.Id=="nightWork"),
                            "combo banner follows the hit");
                        if(contractShots==1) Select("nightWork");
                        else CheckThat(ReadSheetKeys(key=>key==KeyCode.F6,key=>false),"open work with F6");
                        yield return end;
                        CheckThat(ReadingNight && nightTab==4 && nightSeat==h.From,
                            "work banner opens the featured fighter");
                        VisibleLines(NightWork.Names[h.Combo-1]);
                        Shot("combo-owner"+contractShots);
                        Select("nightClose"); yield return end;
                    } else if(age==3 && !strong && h.Delta<=-4 && h.From>=0) {
                        yield return end;
                        Shot("hit"); strong=true;
                    } else if(age==3 && !chain && h.Order>=2 && h.Source!=0) {
                        yield return end;
                        Shot("chain"); chain=true;
                    } else if(!swap && h.Order>0 && game.Hits.Count>=11 && step>=7) {
                        yield return end;
                        Select("nightSheet"); yield return end;
                        Select("nightTab2"); yield return end;
                        Shot("history");
                        Select("nightClose"); yield return end;
                        swap=true;
                    }
                }
                yield return end;
                CheckThat(Replay && n.Valid(game),"replay "+step);
                if(!n.Boss) {
                    while(game.Age<17) StepPractice(local);
                    yield return end;
                    CheckThat(!new HitBeat(game,game.Now).Recap,"no street replay");
                    if(step<3 || n.Marks!=0) Shot("pass"+step);
                }
                if(n.Boss) {
                    legs++;
                    CheckThat(Notes.Shifts==legs && nightPaid==legs,"boss receipt "+step);
                }
                if(n.GiftRound) {
                    while(game.Age<28) StepPractice(local);
                    yield return end;
                    Shot("wrapped");
                    Select("nightOpen");
                    while(game.Age<100) StepPractice(local);
                    yield return end;
                    Shot("open");
                    foreach(var k in n.Kits) CheckThat(k.Unwrapped>=0,"all gifts delivered");
                } else if(n.Boss) {
                    while(game.Age<49) StepPractice(local);
                    yield return end;
                    if(n.Final || n.Leg==0) Shot("finish"+n.Leg);
                }
                while(Replay && game.Now<75000) StepPractice(local);
                yield return end;
                battles++;
            }
            CheckThat(legs==6 && game.Phase==Phase.Result && game.Won && battles==Trip.Played &&
                strong && chain && flight && swap,"complete six legs, contacts and ending: "+legs+"/"+battles+" level="+game.Turn.Level+" won="+game.Won+" impacts="+strong+"/"+chain+"/"+flight+"/"+swap);
            CheckThat(groupDetails && wideDetails,"street and long turn records");
            Shot("result");
            CheckThat(StampAt(5)==(game.Won?RouteStamp.Aboard:RouteStamp.Stranded),"last stop is decided");
            Select("nightRoute"); yield return end;
            CheckThat(nightSheet && nightTab==1,"open finished route");
            Shot("route-result");
            yield return CheckRatedStops();
            Select("nightClose"); yield return end;
            Select("nightCarry"); yield return end;
            CheckThat(nightSheet && nightTab==7 && Trip.Cases.Length==5 && Trip.OpenedCases>0,"complete delivery log");
            for(int i=0;i<5;i++) {
                Select("nightCase"+i); yield return end;
                Shot("caseLog"+i);
            }
            Select("nightClose"); yield return end;
            Select("turnCut"); yield return end;
            CheckThat(ComicOpen && comic.Length==4,"finish strip");
            Select("turnCutPick3"); yield return end;
            comicAt=Clock-3; yield return end;
            Shot("stripend");
            Select("turnCutBack"); yield return end;
            Select("nightPhoto"); yield return end;
            CheckThat(nightPhoto && nightUnlock==Trip.Kits[me].Main,"group portrait and new badge");
            Shot("group");
            Select("nightPhoto"); yield return end;
            CheckThat(Notes.Shifts==6 && Notes.Completed==1 && Notes.Badges!=0 && Notes.Wall.Length==1 &&
                C.Bits(Notes.Shelf)==2 && !journal.Settle(game,me),"real delivery + no duplicate");
            int family=Trip.Kits[me].Main;
            Select("nightSheet"); yield return end;
            Select("nightClose"); yield return end;
            CheckThat(discoveryGain==Discoveries.Count && discoveryGain>0 && titleGain==Stamps.UnlockedCount &&
                titleGain>0 && options.Exists(c=>c.Id=="nightReadBook"),"settled discoveries and titles");
            int completedAt=game.Now,paidAt=nightPaid,completed=Notes.Completed,recorded=game.Turn.Draws;
            var completedRun=game;
            Select("nightNewFinds"); yield return end;
            CheckThat(page==Page.Journal && journalTab==7 && journalPage==latestSection && journalItem==latestEntry &&
                Discoveries.Saw(journalPage,journalItem),"open a new discovery from the end");
            VisibleLines("Esc   결과로");
            Shot("newfinds");
            Select("nightHome"); yield return end;
            CheckThat(OnNight && !ShortResult && game==completedRun && game.Now==completedAt &&
                nightPaid==paidAt && Notes.Completed==completed && options[focus].Id=="nightNewFinds",
                "discoveries return to the same result without another settlement");
            Select("nightNewFinds"); yield return end;
            var visitedFinds=new System.Collections.Generic.HashSet<int>();
            for(int i=0;i<discoveryGain;i++) {
                CheckThat(visitedFinds.Add(journalPage*100+journalItem) && Discoveries.Saw(journalPage,journalItem),
                    "distinct earned finding "+i);
                if(discoveryGain>1) { Select("nightFindNext"); yield return end; }
            }
            CheckThat(journalPage==latestSection && journalItem==latestEntry &&
                visitedFinds.Count==Discoveries.Count,"new findings cycle");
            Debug.Log("FESTIVAL_RECENT_OK entries="+discoveryGain+" titles="+titleGain);
            Select("nightBook0"); yield return end;
            Shot("book");
            Select("nightBook3"); yield return end;
            Select("nightIndex"+family); yield return end;
            Select("nightWear"); yield return end;
            Shot("pin");
            CheckThat(new NightArchive(folder).Book.Pin==family+1,"equipped pin reload");
            Select("nightBook4"); yield return end;
            Shot("wall");
            Select("nightBook5"); yield return end;
            CheckThat(journalTab==5 && journalPage==7 && PostOpen(7) && !PostOpen(8),"first mail");
            Shot("mail");
            Select("nightNext"); yield return end;
            CheckThat(journalPage==8 && !PostOpen(journalPage),"locked mail");
            Shot("mail-locked");
            int earned=0;
            for(int i=1;i<=5;i++) if(PostOpen(i)) earned=i;
            CheckThat(earned>0,"ordinary postcard alongside any bonus");
            Select("nightBook4"); yield return end;
            Select("nightPost"+earned); yield return end;
            CheckThat(journalTab==5 && journalPage==earned,"wall opens ending card");
            Shot("post");
            Select("nightHome"); yield return end;
            Select("nightReadBook"); yield return end;
            CheckThat(page==Page.Journal && journalTab==0 && journalCaller=="nightReadBook","open full journal");
            Select("nightBook2"); yield return end;
            Select("nightIndex3"); yield return end;
            VisibleLines("구역 연습은 보스를 제외한 일반 전투 3회입니다.");
            Select("nightPractice"); yield return end;
            Select("back"); yield return end;
            CheckThat(page==Page.Journal && journalItem==3,"cancel practice draft preserves selection");
            Select("nightHome"); yield return end;
            CheckThat(OnNight && game==completedRun && game.Now==completedAt && nightPaid==paidAt &&
                Notes.Completed==completed && game.Turn.Draws==recorded && options[focus].Id=="nightReadBook",
                "journal back preserves result, focus and turn history");
            Debug.Log("FESTIVAL_JOURNAL_RETURN_OK links=2 draft=1 payouts=0");
            Select("again"); yield return end;
            CheckThat(OnNight && Trip.Key==0 && Notes.Shifts==6,"new run keeps permanent progress");
            CheckThat(signFrames>0,"missing splash frames");
            CheckThat(mixWind && mixReceipt,"equipment animation and result");
            Debug.Log("FESTIVAL_ROAD_SIGNS_OK frames="+signFrames);
            CheckThat(peekKinds==2040 && peekFuture==32 && peekSeen>=64 && peekAll==1008,"eight public forecasts "+peekKinds+"/"+peekFuture);
            Debug.Log("FESTIVAL_NEXT_GEAR_OK slots=8 actual="+peekFuture+" views="+peekSeen+" all="+peekAll+" min="+peekSmall);
            string first="FESTIVAL_NIGHT_OK battles="+battles+" shelves="+Notes.Shelf+" items="+Notes.Found+
                " used="+Notes.Activated+" pin="+Notes.Pin+" seeds="+seed;
            // Settle other ordinary runs in the isolated probe save. Only the
            // first complete trip above is presented and tested frame-by-frame.
            game=null; local=null; Go(Page.NightHome);
            var deck=new NightRoutes(24616);
            for(int sample=0;sample<11;sample++) {
                int[] route=deck.Next();
                var ending=SampleEnding(route,sample);
                CheckThat(ending!=null && journal.Settle(ending,me),"settle ending sample "+sample);
                CheckThat(Notes.Shifts==(2+sample)*6,"running milestones "+sample);
                yield return end;
            }
            Select("nightJournal"); yield return end;
            CheckThat(Notes.Shifts==72 && Notes.Shelf==31 && Notes.NextGoal==0 &&
                Notes.Bosses==C.Zone.Length && Notes.EndingMask==127 && Notes.Completed==12,"unlocked stories, shelf and frame");
            Shot("veteran");
            CheckThat(Stamps.AllTrips==12 && Stamps.Trips[0]==12 && Stamps.JobsDone>30 &&
                Stamps.Levels>0 && Stamps.Title==0 && Stamps.Exits[0]==Notes.Escaped,"real stamp ledger");
            Select("nightPost11"); yield return end;
            CheckThat(journalTab==5 && journalPage==11,"delivery links to mail");
            for(int i=0;i<PostCount;i++) {
                Select("nightNext"); yield return end;
                CheckThat(journalPage==i && PostOpen(i),"postcard "+i);
                Shot("post"+i);
            }
            Select("nightHome"); yield return end;
            Select("nightSolo"); yield return end;
            Select("start"); yield return end;
            Select("nightSheet"); yield return end;
            CheckThat(nightSheet && Notes.Shifts==72,"veteran frame in new match");
            Shot("veteran-frame");
            yield return CheckSmallerTeams();
            Debug.Log(first+" shifts="+Notes.Shifts+" postcards="+PostCount+" bosses="+Notes.Bosses);
        }

        Frame SampleEnding(int[] route,int index)
        {
            for(uint attempt=1;attempt<=200;attempt++) {
                uint seed=3000u+(uint)index*1000u+attempt;
                var match=Match.ForNight(seed,new[]{0,1,2,3},route,Notes.Shelf).WithTurns();
                var s=match.State;
                while(s.Phase!=Phase.Result && s.Now<75000) match.NextNightBeat();
                if(s.Phase!=Phase.Result) continue;
                if(index<5 && !s.Won || index==5 && (!s.Won || s.Night.Tickets!=5) || index==6 && s.Won) continue;
                return s;
            }
            return null;
        }

        // Reuse the same Internet invitation, trade and lobby as the short match.
        // Each simulated PC has a separate archive. No room secret enters a snapshot.
        bool silenceReports;

        IEnumerator CheckNightRoom(int people,int targetHero,bool external)
        {
            var end=new WaitForEndOfFrame();
            bool creator=kind=="host",full=Arg("full")=="yes";
            float until=Clock+65;
            CheckThat(room.Expedition && nightMode && network && local==null && room.NewRules && room.GoldRules && room.StuntRules,"night lobby negotiated");
            bool fixedHost=!creator && !room.RandomLevel;
            CheckThat(fixedHost?Shift.Valid(room.Level):room.RandomLevel && room.Level==0,"difficulty policy before start");
            bool party=Arg("broadcast")=="yes",waiver=Arg("waiver")=="yes";
            if(creator) {
                Select("shiftMenu"); yield return end;
                CheckThat(shiftOpen && ShiftOwner,"shift leader");
                if(party) { Select("shiftBroadcast"); yield return end; }
                if(waiver) { Select("shiftWaiver"); yield return end; }
                Select("shiftMenu");
            }
            // Pre-random expedition probes select level 3 before collecting ready votes.
            while((fixedHost && room.Level!=3) || room.Party!=party || room.Waiver!=waiver) {
                yield return end;
                CheckThat(page==Page.Lobby && Clock<until,"shift update");
            }
            yield return end;
            CheckThat(!shiftOpen && ShiftOwner==creator,"shift authority");
            Shot("level");
            yield return SetRoomPace();
            Select("ready");
            while(page!=Page.Game) {
                yield return end;
                CheckThat(Clock<until && page!=Page.Lost,"expedition entry "+problem);
            }
            CheckThat(Clock>=noticeUntil && Clock>=closeUntil,"lobby prompts ended before match");
            int onlineLevel=room.Level;
            CheckThat(Shift.Valid(onlineLevel) && game.Turn?.Online==true && game.Turn.Expanded && game.Turn.Gold && game.Turn.Level==onlineLevel,"expedition turn rules");
            automatic=true;
            CheckThat(OnNight && game.Count==people && selected==targetHero && room.Run==1 && !CanSkip &&
                room.MixRules==HasMix && HasSignals==room.SignalRules && HasCarry==room.CarryRules && Trip.Traffic==room.TrafficRules && Trip.Party==party &&
                Trip.Scratches==room.ScratchRules && Trip.Tunes==room.TuneRules && Trip.Kicks==room.KickRules && Trip.Dodges==room.DodgeRules && Trip.Charms==room.CharmRules && Trip.Drinks==room.DrinkRules && Trip.Rescues==room.RescueRules && Trip.Parades==room.ParadeRules && Trip.Bonuses==room.BonusRules && Trip.Tandems==room.TandemRules && Trip.Transfers==room.TransferRules && Trip.Booths==room.BoothRules && Trip.Ribbons==room.RibbonRules && Trip.Masks==room.MaskRules && Trip.Recipes==room.RecipeRules && Trip.Detours==room.DetourRules && Trip.Habits==room.HabitRules && Trip.Visitors==room.VisitorRules && Trip.Taped==room.TapeRules && Trip.Armbands==room.BandRules && HasClauses==room.ClauseRules && Trip.Waiver==waiver,"entry");
            int initial=me;
            string run=Trip.Id;
            string track=string.Join(".",Trip.Zones);
            var odds=new System.Text.StringBuilder();
            bool requested=false,voted=false;
            while(!InFight) {
                if(creator && !requested && CanRead) {
                    Select("readMore");
                    requested=true;
                }
                if(!voted && CanRead && Readers.Used && prediction.Battles>0 &&
                    game.Age>=Reading.Settled && (!creator || Readers.Count==people-1)) {
                    CheckThat(Readers.Reader==1 && !Readers.Ready(me),"one shared night extension");
                    odds.Append(track+" "+prediction.Wins+"/"+prediction.Escapes);
                    CheckThat(OwnGear && !studyOdds && options[0].Id=="readReady" && gearSeat==me,
                        "first online gear follows the shared timer");
                    Shot("entry");
                    int slot=me%2+1;
                    int code=Trip.Kits[me].CardCode(slot,Trip.Recipes);
                    var tip=GearTip.For(code);
                    int pos=slot-1;
                    if(ShortPreview) {
                        string itemId=slot==1?"nightGearWeapon":"nightGearSkill";
                        int startAt=game.Now;
                        focusMouse=false;
                        focus=options.FindIndex(c=>c.Id==itemId && c.Active);
                        CheckThat(focus>=0,"own item on room forecast");
                        yield return end;
                        if(tip.First!=null) { VisibleLines(tip.First); VisibleLines(tip.Second); }
                        CheckThat(ShortPreview && !Readers.Ready(me) && !studyOdds && game.Now>=startAt,
                            "inline gear leaves shared clock and confirmation alone");
                        Shot("live-gear");
                        Select(itemId); yield return end;
                        CheckThat(ReadingNight && nightSeat==me && nightSlot==slot && nightTab==0 &&
                            !Readers.Ready(me),"my gear from the shared preview");
                        Select("nightClose"); yield return end;
                        CheckThat(ShortPreview && !Readers.Ready(me) && Readers.Used,
                            "closing does not confirm the forecast");
                        Select("viewDraw"); yield return end;
                        CheckThat(!ShortPreview && !studyOdds && !Readers.Ready(me),
                            "opening full gear doesn't spend a vote");
                        Debug.Log("FESTIVAL_LIVE_GEAR_OK seat="+me+" own=1 votes=0");
                    }
                    CheckThat(firstKitEffects[pos] && firstKitNext[pos] &&
                        firstKitEffects[pos].text==tip.First && firstKitNext[pos].text==tip.Second,
                        "each client starts on the short card");
                    focusMouse=false;
                    focus=options.FindIndex(c=>c.Id==(slot==1?"nightGearWeapon":"nightGearSkill"));
                    yield return end;
                    CheckThat(OwnGear && !Readers.Ready(me) && !studyOdds && gearSeat==me &&
                        firstKitEffects[pos].text==C.Info(code) && !firstKitNext[pos] &&
                        firstKitNext[1-pos],"live preview does not vote or replace the other card");
                    Select("nightGearOdds"); yield return end;
                    int friendSeat=(me+1)%game.Count;
                    Select("nightSeat"+friendSeat); yield return end;
                    var friendKit=Trip.Kits[friendSeat];
                    if(me%2==1) { Select(MoreGear); yield return end; }
                    int item=(me%2==1?rareFamily:friendKit.Main)*C.PerFamily+C.Kind(4);
                    focus=options.FindIndex(c=>c.Id=="nightPeek"+item && c.Active);
                    CheckThat(focus>=0,"each client can inspect a friend's next trait");
                    yield return end;
                    Confirm(options[focus].Id);
                    focus=0;
                    yield return end;
                    CheckThat(nightTab==3 && nightSeat==friendSeat && pinnedGear==item && peekItem==item &&
                        peekRule.text==C.Info(item) && friendKit.Items[4]<0 && CanRead && !Readers.Ready(me),
                        "friend preview stays local without awarding or voting");
                    Shot("friend-candidate");
                    Select("nightClose"); yield return end;
                    CheckThat(OwnGear && !studyOdds && !Readers.Ready(me) && pinnedGear<0 && rareFamily<0,
                        "return from friend forecast leaves online reading intact");
                    Debug.Log("FESTIVAL_LIVE_CANDIDATE_OK players="+people+" client="+me+" friend="+friendSeat);
                    focus=0;
                    if(creator && IncidentLeft && CurrentIncident!=Incident.None) {
                        int age=game.Age;
                        Select("nightMore"); yield return end;
                        Select("nightCompare"); yield return end;
                        while(game.Age==age && CanRead && Clock<until) yield return end;
                        CheckThat(CanRead && comparing && !studyOdds && game.Age>age && Readers.Used &&
                            !Readers.Ready(me) && Readers.Count==people-1,"comparison keeps live countdown and votes");
                        Shot("live-compare");
                        Select("nightCompare"); yield return end;
                        CheckThat(nightMore,"back to online details");
                        Select("nightMore"); yield return end;
                        CheckThat(OwnGear && !studyOdds && !Readers.Ready(me),"back to online gear");
                        Debug.Log("FESTIVAL_PREVIEW_LIVE_OK players="+people+" ready="+Readers.Count);
                    }
                    Select("readReady"); voted=true;
                }
                yield return end;
                CheckThat(Clock<until && page==Page.Game,"night vote");
            }
            CheckThat(voted && !Readers.Used && Readers.Count==0,"all players confirmed night draw");
            CheckRoomPace();
            yield return CheckLiveSummary();
            Debug.Log("FESTIVAL_READY_OK night players="+people);
            // Use the same visible path as a player for the staff controls.
            bool compact=SimpleFight;
            if(compact) {
                automatic=false;
                yield return end;
                bool stamped=game.Turn.Chosen(me);
                Select("turnDetails"); yield return end;
                CheckThat(detailedBattle && game.Turn.Chosen(me)==stamped,
                    "open staff controls without submitting the card");
                automatic=true;
            }
            if(creator && game.Picking && !game.Turn.Chosen(me)) {
                automatic=false;
                // The staff control exists on the next painted frame. A nested
                // probe can finish between Update and WaitForEndOfFrame.
                int pressedFrame=Time.frameCount;
                Select("nightSheet"); yield return end;
                bool sameFrame=Time.frameCount==pressedFrame;
                if(sameFrame) yield return end;
                CheckThat(nightSheet && game.Picking && !game.Turn.Chosen(me) &&
                    options.Exists(c=>c.Id=="nightClose" && c.Active),"show pending choice in staff pass");
                Debug.Log("FESTIVAL_PENDING_SHEET_OK frames="+(Time.frameCount-pressedFrame)+" same="+sameFrame);
                Shot("pending-choice");
                Select("nightClose"); yield return end;
                CheckThat(!ReadingNight && game.Picking && !game.Turn.Chosen(me),"close pass without submitting a move");
                automatic=true;
            }
            coaching=false;
            SendCheer(3);
            // A first-turn event can settle a wave without two ordinary
            // attacks. Inspect the acknowledged cards as soon as they turn
            // over, and verify the attacks separately during the full run.
            bool sawTwoHits=false;
            while(party?game.Turn.Step!=TurnStep.Showing || game.Now-game.Turn.At<36:
                game.Turn.Picking || game.Turn.Step==TurnStep.Spinning || Array.Exists(game.Players,p=>p.Inputs==0)) {
                TryPlay(7);
                yield return end;
                CheckThat(Clock<until && InFight,"night network action "+problem+" clock="+game.Now+
                    " hits="+game.BasicCount+" phase="+game.Phase+" step="+game.Turn.Step+" missed="+game.Turn.TimedOut);
                sawTwoHits|=game.BasicCount>=2;
            }
            if(party) CheckThat(game.Turn.Kind==Surprise.Signal && Trip.Party,"network show");
            Shot("arena");
            Select("nightSeat"+((me+1)%game.Count));
            yield return end;
            CheckThat(nightSheet && nightSeat!=me,"inspect network friend");
            Shot("inspect");
            if(HasMix) {
                Select(DirectoryButton); yield return end;
                Select("nightTab6"); yield return end;
                CheckThat(nightSheet && nightSeat!=me && nightTab==6,"online gear on friend");
                Shot("gear");
            }
            Select("nightClose");
            yield return end;
            if(compact && CanSwitchView) {
                Select("turnDetails"); yield return end;
                CheckThat(!detailedBattle,"back to the compact room after inspecting a friend");
            }
            string marker=System.IO.Path.Combine(folder,"returned.txt");
            if(kind=="guest") {
                link.Dispose();
                while(page!=Page.Lost) { yield return end; CheckThat(Clock<until,"night disconnect"); }
                CheckThat(recovery.Queued && room!=null,"night recovery queued");
                CheckThat(ReturnPlace(room.State).StartsWith("1구역 "),"resume expedition label");
                Shot("return-place");
                while(page!=Page.Game) {
                    yield return end;
                    CheckThat(Clock<until,"night rejoin "+problem);
                }
                CheckRoomPace();
                CheckThat(automatic,"keeping auto stamps on return");
                CheckThat(ReturnPlace(game).StartsWith("1구역 ") && Clock<recoveredUntil,"announce actual step");
                CheckThat(me==initial && room.Run==1 && Trip.Id==run && recovery.Attempts==1 &&
                    string.Join(".",Trip.Zones)==track && nightMode,"kept seat and route");
                Shot("rejoined");
                Debug.Log("FESTIVAL_REJOIN_OK auto=True dial=1 night");
                System.IO.File.WriteAllText(marker,"ok");
            } else {
                while(!System.IO.File.Exists(marker)) {
                    yield return end;
                    CheckThat(Clock<until && page==Page.Game,"night return");
                }
            }
            if(full) {
                int key=0;
                bool asked=false,opened=false,delivered=false;
                bool exercise=Arg("relay-gap")=="yes" && !creator;
                bool startedGap=false,finishedGap=false,sawDelay=false;
                float gapStart=0;
                int interruptions=0,priorLeg=-1,heldKey=-1;
                bool waitForGuests=creator && Arg("relay-gap")=="yes";
                until=Clock+3050;
                while(game.Phase!=Phase.Result) {
                    CheckThat(Clock<until && OnNight && Trip.Id==run && room.Seats.Length==people && Trip.Valid(game),"running "+problem);
                    var n=Trip;
                    sawTwoHits|=game.BasicCount>=2;
                    if(priorLeg!=n.Key) {
                        priorLeg=n.Key;
                        Debug.Log("FESTIVAL_ROOM_STEP key="+n.Key+" turn="+game.Turn.Number+
                            " ms="+DateTime.UtcNow.Ticks/TimeSpan.TicksPerMillisecond);
                    }
                    if(exercise && !startedGap && key==20 && InFight) {
                        CheckThat(delivered && n.Key==20 && automatic && !Hosting && internet,"late gift gap setup");
                        CheckThat(Array.TrueForAll(n.Kits,k=>k.Unwrapped>=0 && k.Unwrapped==k.Items[11]),"opened before gap");
                        gapStart=Clock;
                        silenceReports=startedGap=true;
                    }
                    if(silenceReports && SlowRoom && !sawDelay) {
                        sawDelay=true;
                        Shot("gift-delay");
                    }
                    // A single turn can end the gift fight while three guests
                    // wait for heartbeat timeout. Use the host's real extension
                    // on the next preview, before acknowledging it. Keep strict
                    // per-fight agreement even across this forced outage.
                    if(waitForGuests && CanRead && n.Key>20 && heldKey<0) {
                        heldKey=n.Key;
                        Select("readMore");
                        Debug.Log("FESTIVAL_GAP_EXTEND key="+heldKey);
                    }
                    if(CanRead && n.GiftRound && !asked) {
                        Select("nightWish"+(1+me%3)); asked=true;
                    }
                    if(CanRead && n.Key>key && prediction.Battles>0 && game.Age>=Reading.Settled &&
                        (heldKey!=n.Key || Readers.Used) &&
                        (!n.GiftRound || Array.TrueForAll(n.Kits,k=>k.Wish>0))) {
                        if(creator && (n.Boss || n.NewReward)) Shot("odds"+n.Key);
                        key=n.Key;
                        odds.Append(" "+key+"="+prediction.Wins+"/"+prediction.Escapes);
                        Select("readReady");
                    }
                    if(InFight && game.Now%16<3) TryPlay(1+(targetHero+game.BasicCount)%8);
                    if(Replay && n.GiftRound && game.Age>18 && !opened) {
                        Select("nightOpen"); opened=true;
                    }
                    if(Replay && n.GiftRound && !delivered && game.Age>60 && Array.TrueForAll(n.Kits,k=>k.Unwrapped>=0)) {
                        delivered=true;
                        Shot("delivered");
                    }
                    yield return end;
                    if(page==Page.Lost && !creator && internet && recovery.Queued && room!=null) {
                        bool planned=silenceReports;
                        silenceReports=false;
                        interruptions++;
                        var before=room.State;
                        var bag=Array.ConvertAll(before.Night.Kits,k=>k.Unwrapped);
                        int step=before.Night.Key;
                        Debug.Log("FESTIVAL_GAP waiting="+step+" time="+(int)(Clock-reportAt)+" planned="+planned);
                        if(planned) {
                            CheckThat(sawDelay && Clock-gapStart>=7 && Clock-reportAt>=8 && step==20,
                                "must reach real heartbeat timeout");
                            Shot("gift-return");
                        }
                        float retryUntil=Clock+80;
                        while(page!=Page.Game) {
                            yield return end;
                            CheckThat(Clock<retryUntil && (page==Page.Game || page==Page.Waiting ||
                                page==Page.Lost && recovery.Queued),"in-run recovery timed out "+problem);
                        }
                        CheckThat(OnNight && !Hosting && automatic && me==initial && room.Run==1 && Trip.Id==run &&
                            string.Join(".",Trip.Zones)==track && game.Now>=before.Now && Trip.Key>=step &&
                            Trip.Valid(game) && Clock<recoveredUntil,"rejoin kept progress");
                        for(int seat=0;seat<bag.Length;seat++) if(bag[seat]>=0)
                            CheckThat(Trip.Kits[seat].Unwrapped==bag[seat],"gift changed on reconnect");
                        if(planned) {
                            finishedGap=true;
                            Shot("gift-back");
                            Debug.Log("FESTIVAL_LATE_GIFT_OK seats="+people+" from=20 to="+Trip.Key+" auto=True");
                        } else Debug.Log("FESTIVAL_GAP recovered="+Trip.Key+" auto=True");
                    }
                    CheckThat(page==Page.Game,"night room left early "+problem);
                }
                CheckThat(!exercise || startedGap && finishedGap && !silenceReports,"exercise completed");
                CheckThat(!waitForGuests || heldKey>20,"host held next preview");
                CheckThat(party || sawTwoHits,"at least two ordinary actions observed");
                Debug.Log("FESTIVAL_GAP_TOTAL expected="+(exercise?1:0)+" observed="+interruptions);
                CheckThat(asked && opened && delivered && key==23 && Trip.Valid(game) && Trip.Party==party,"shared finish");
                if(waiver) CheckThat(Trip.Waiver && Trip.Signed==ClauseTicket.All && Trip.PaidClauses==0 &&
                    Stamps.Clauses==0 && Notes.Shifts==0 && Notes.Completed==0 && Notes.Found==0 && nightPaid==0,"waiver no rewards");
                else if(party) CheckThat(Notes.Shifts==0 && Notes.Completed==0 && Notes.Found==0 && nightPaid==0 &&
                    Trip.StreetShows==63 && Trip.BossShows==63 && Stamps.Broadcasts==0,"online shows outside archive");
                else CheckThat(Notes.Shifts==6 && Notes.Completed==1 && Notes.Found==12 &&
                    nightPaid==6 && C.Bits(Notes.Shelf)==2,"online final and local delivery");
                int owned=0,seen=0;
                for(int i=0;i<people;i++) if(!party && !waiver && Trip.Kits[i].MixCount>0) {
                    int id=NightMix.Code(Trip.Kits[i])-NightMix.Start;
                    CheckThat(HasMix && Stamps.SeenGear(id,i==me),"settled party recipe");
                    if(i==me) owned++; else seen++;
                }
                CheckThat(owned==Stamps.MyGear && Stamps.FriendsGear<=seen && Trip.PaidMix==Trip.FiredMix,
                    "own and crew receipts on each device");
                Debug.Log("FESTIVAL_ONLINE_GEAR_OK mixed="+HasMix+" seats="+(owned+seen)+" recipes="+Stamps.GearCount);
                int orderCount=0;
                for(int id=0;id<NightRecipe.Count;id++) {
                    bool mine=false,theirs=false;
                    if(Trip.Scored && Trip.Recipes) for(int i=0;i<people;i++) {
                        if((Trip.FiredMenus&(1<<i))==0 || NightRecipe.Id(Trip.Kits[i])!=id) continue;
                        if(i==me) mine=true;
                        else theirs=true;
                    }
                    CheckThat(Discoveries.Ordered(id,true)==mine && Discoveries.Ordered(id,false)==theirs,
                        "only the cook owns the recipe "+id);
                    if(mine || theirs) orderCount++;
                }
                CheckThat(orderCount==Discoveries.MenuCount,"unique orders per window");
                Debug.Log("FESTIVAL_ONLINE_MENU_OK eligible="+Trip.Recipes+" logged="+orderCount);
                System.IO.File.WriteAllText(System.IO.Path.Combine(folder,kind+"-final.json"),Wire.Encode(game));
                // The default result has the player's best shot. Check it
                // before visiting the route, cases and cut viewer in full.
                if(!ShortResult) { Select("viewResult"); yield return end; }
                CheckThat(ShortResult && options.Exists(c=>c.Id=="again" && c.Active),"rematch on the compact room result");
                CheckTripTicket();
                Shot("short-end");
                if(ShowPeaks && options.Exists(c=>c.Id=="nightPeak"+me && c.Active)) {
                    Select("nightPeak"+me); yield return end;
                    CheckThat(peakSeat==me && peakGood==Trip.BestSide(me,true) &&
                        peakBad==Trip.BestSide(me,false),"my actual room highlight");
                    Shot("online-peaks");
                    Select("nightPeakBack"); yield return end;
                    CheckThat(ShortResult && peakSeat<0 && options[focus].Id=="nightPeak"+me,
                        "stay on my result without voting");
                    Debug.Log("FESTIVAL_LIVE_PEAK_OK seat="+me+" return=1");
                }
                Select("viewResult"); yield return end;
                CheckThat(fullResult,"online full record after the personal photo");
                if(Trip.Traffic) {
                    CheckThat(Trip.Passes.Length==3,"online street log");
                    // The direct shortcut belongs to the road forecast. At
                    // settlement use the same employee sheet as mouse users.
                    Select("nightSheet"); yield return end;
                    Select(DirectoryButton); yield return end;
                    Select("nightTab8"); yield return end;
                    CheckThat(nightSheet && nightTab==8,"read lane results");
                    Shot("traffic");
                    Select("nightClose"); yield return end;
                }
                if(Trip.Carries) {
                    CheckThat(Trip.Cases.Length==5 && Trip.Valid(game),"online luggage record");
                    Debug.Log("FESTIVAL_CASES_ONLINE sent=5 opened="+Trip.OpenedCases);
                    Select("nightCarry"); yield return end;
                    CheckThat(nightSheet && nightTab==7,"read luggage in result");
                    Shot("cargo");
                    Select("nightClose"); yield return end;
                }
                CheckNightOutcome();
                Shot("end");
                if(Trip.Finishes!=null && Trip.Finishes.Length==Trip.Played) {
                    Select("nightRoute"); yield return end;
                    yield return CheckRatedStops();
                    Select("nightClose"); yield return end;
                }
                CheckThat(game.Turn.CutCount==4 && game.Turn.Level==onlineLevel,"shared ending");
                Select("turnCut"); yield return end;
                CheckThat(ComicOpen,"end comic");
                comicAt=Clock-3; yield return end;
                Shot("comic");
                Select("turnCutBack"); yield return end;
                int[] route=Trip.Zones;
                int shelf=Notes.Shelf;
                if(Arg("result-gap")=="yes") yield return CheckResultGap(people);
                Select("again");
                until=Clock+45;
                while(room.Run==1) {
                    yield return end;
                    CheckThat(Clock<until && page==Page.Game,"rematch page="+page+" seats="+room?.Seats?.Length+" age="+(int)(Clock-reportAt));
                }
                CheckThat(OnNight && room.Run==2 && Trip.Id!=run && Trip.Key==0 && Trip.Party==party && Trip.Waiver==waiver && Trip.Signed==0 && Shift.Valid(room.Level) && game.Turn.Level==room.Level && (room.Shelf&shelf)==shelf,
                    "night room rematch and delivery");
                for(int index=0;index<6;index++) CheckThat(Trip.Zones[index]!=route[index],"no repeated zone");
                while(prediction.Battles==0) { yield return end; CheckThat(Clock<until,"new estimate"); }
                for(int past=1;past<24;past++) CheckThat(!stopHistory[past].Hit.Seen && !HasStop(past),
                    "rematch clears estimates and hits "+past);
                odds.Append(" next="+string.Join(".",Trip.Zones)+" "+prediction.Wins+"/"+prediction.Escapes);
                Shot("rematch");
            }
            System.IO.File.WriteAllText(System.IO.Path.Combine(folder,kind+"-odds.txt"),odds.ToString());
            while(System.IO.Directory.GetFiles(folder,"*-odds.txt").Length<people) {
                yield return end;
                CheckThat(Clock<until,"forecasts filed");
            }
            if(external) Debug.Log("FESTIVAL_INTERNET_OK "+kind+" "+people);
            if(party) Debug.Log("FESTIVAL_SPECIAL_ROOM_OK full="+full);
            Debug.Log("FESTIVAL_NIGHT_ROOM_OK members="+people+" shifts="+Notes.Shifts+" level="+onlineLevel);
            if(creator) yield return new WaitForSecondsRealtime(.7f);
            ExitRoom();
            yield return end;
        }
    }
}
#endif
