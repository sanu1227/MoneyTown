#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Sample the drawn torsos, including the falling body, against each
        // spectator's face. This is a readability estimate, not a hit box.
        static float FallingMargin(Figure flyer,Figure other,bool rival)
        {
            var head=other.Ground-Vector2.up*(other.Lift+other.Size*.68f);
            var centre=flyer.Ground-Vector2.up*(flyer.Lift+flyer.Size*.52f);
            return Vector2.Distance(head,centre)-other.Size*.205f-flyer.Size*(rival?.30f:.245f);
        }

        void CheckLandingInk()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var vertex=new UIVertex();
            var art=new DuoArt(mesh,new Rect(-380,-380,760,760),255,760,760);
            int peak=0,frames=0;
            int styles=DuoArt.CrewFloor+4;
            for(int style=0;style<styles;style++)
                for(int t=0;t<24;t++) {
                    mesh.Clear();
                    art.LandingArt(style,t/24f);
                    CheckThat(mesh.currentVertCount>0 && mesh.currentIndexCount%3==0,"filled impact "+style);
                    for(int i=0;i<mesh.currentVertCount;i++) {
                        mesh.PopulateUIVertex(ref vertex,i);
                        Vector3 p=vertex.position;
                        if(!(Mathf.Abs(p.x)<380 && Mathf.Abs(p.y)<380))
                            CheckThat(false,"landing mark exceeds bounds "+style+" "+t+" "+p);
                    }
                    peak=Mathf.Max(peak,mesh.currentVertCount);
                    frames++;
                }
            CheckThat(peak<4800,"bounded stamp geometry");
            Debug.Log("FESTIVAL_LANDING_MESH styles="+styles+" frames="+frames+" peak="+peak);
            int marks=0,maxPoints=0;
            for(int k=0;k<2;k++) for(int dir=-4;dir<=4;dir++) for(int t=0;t<32;t++) {
                mesh.Clear();
                art.SkidArt(dir*.25f,Board.Aqua,k>0,t/32f);
                CheckThat(mesh.currentVertCount>0 && mesh.currentIndexCount%3==0,"filled skid");
                for(int i=0;i<mesh.currentVertCount;i++) {
                    mesh.PopulateUIVertex(ref vertex,i);
                    var p=vertex.position;
                    if(!(Mathf.Abs(p.x)<240 && Mathf.Abs(p.y)<96))
                        CheckThat(false,"skid exceeds bounds "+k+"/"+dir+"/"+t+" "+p);
                }
                maxPoints=Mathf.Max(maxPoints,mesh.currentVertCount);
                marks++;
            }
            CheckThat(maxPoints<600,"bounded tread drawing");
            Debug.Log("FESTIVAL_SKID_MESH frames="+marks+" peak="+maxPoints);
        }

        Figure beforeRivalHeal;

        IEnumerator CheckRivalHealing()
        {
            int curves=0;
            foreach(var profile in RivalResponse.Profiles) {
                for(int step=0;step<=144;step++) {
                    HealReaction(profile.Lift,step*.05f,out float rise,out float lean);
                    CheckThat(rise>=0 && rise<=1.33f && Mathf.Abs(lean)<=9.01f,"bounded medicine gesture");
                    if(step==0 || step==144) CheckThat(rise==0 && lean==0,"medicine meets idle");
                    curves++;
                }
            }
            var end=new WaitForEndOfFrame();
            int covered=0;
            selected=me=0;
            local=null;
            for(int run=0;run<4;run++) {
                nightMode=run==3;
                uint seed=(uint)(nightMode?201:201+run);
                var match=new PracticeRound(seed,me,nightMode?new NightRoutes(seed).Next():null,31,true,1);
                game=match.State;
                Go(Page.Game);
                displayAt=Clock+120;
                int guard=90000;
                while(game.Phase!=Phase.Result && --guard>0 && covered!=(nightMode?63:7)) {
                    StepPractice(match);
                    var h=game.Latest;
                    if(!InFight || h==null || h.At!=game.Now || h.To>=0 || h.From<0 || h.Delta<=0) continue;
                    int kind=!nightMode?game.Stage:!Street?5:StreetFloor.Supports(Trip.Goal) || Trip.Goal==StreetGoal.Cars?4:3;
                    if((covered&(1<<kind))!=0) continue;
                    int sounds=cueCounts[WrongMedicine];
                    feedback=2;
                    yield return end;
                    CheckThat(Body(-1).ResponseLean==0 && cueCounts[WrongMedicine]==sounds,"no early rival recovery");
                    for(int j=0;j<3;j++) StepPractice(match);
                    yield return end;
                    float sip=Body(-1).ResponseLean;
                    CheckThat(Mathf.Abs(sip)>3 && cueCounts[WrongMedicine]==sounds+1,"medicine at contact "+kind);
                    for(int j=0;j<2;j++) StepPractice(match);
                    int hp=game.Enemy,now=game.Now;
                    CheckThat(game.Latest==h && !game.Picking,"sample same positive hit");
                    float fullRise=0,fullLean=0;
                    for(int level=2;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        var body=Body(-1);
                        float rise=body.Lift-beforeRivalHeal.Lift;
                        CheckThat(game.Now==now && game.Enemy==hp && cueCounts[WrongMedicine]==sounds+1 &&
                            body.Ground==beforeRivalHeal.Ground,"medicine keeps time, HP, sound and base");
                        if(level==2) {
                            fullLean=body.ResponseLean;
                            fullRise=rise;
                            CheckThat(fullLean*sip<0 && (kind==4?rise==0:rise>6),"swallow and settle "+kind);
                        } else {
                            CheckThat(Mathf.Abs(rise-fullRise*StyleAmount)<.001f &&
                                Mathf.Abs(body.ResponseLean-fullLean*StyleAmount)<.001f,"respect rival motion setting "+kind);
                            if(level==0) CheckThat(body.Pose==beforeRivalHeal.Pose,"no extra pose when disabled");
                        }
                        if(level!=1) Shot("medicine-"+kind+"-"+level);
                    }
                    feedback=2;
                    covered|=1<<kind;
                }
                CheckThat(guard>0,"medicine practice guard");
            }
            nightMode=false;
            CheckThat(covered==63,"three quick rivals, street, platform and boss "+covered);
            Debug.Log("FESTIVAL_RIVAL_HEAL_OK quick=3 street=2 boss=1 levels=3 sounds=6 samples="+curves);
        }

        // Compare the exact same voices, pitch variation and pan twice.
        // The elastic return enters on the second play.
        void CheckRivalMix(int first)
        {
            CheckThat(voice>first+1 && voice-first<=Voices,"rival mix voices");
            var pair=new float[4*Hz];
            for(int i=first;i<voice;i++) {
                var player=cues[i%Voices];
                var pcm=ReadMono(player.clip);
                if(player.clip!=tones[LoopCue]) MixCue(player,pcm,pair,0);
                MixCue(player,pcm,pair,Hz);
            }
            int start=-1;
            float peak=0,change=0;
            for(int i=0;i<2*Hz;i++) {
                float diff=Mathf.Abs(pair[i]-pair[i+2*Hz]);
                if(start<0 && diff>1f/32767) start=i/2;
                change=Mathf.Max(change,diff);
                peak=Mathf.Max(peak,Mathf.Max(Mathf.Abs(pair[i]),Mathf.Abs(pair[i+2*Hz])));
            }
            CheckThat(start>=Hz/20 && start<Hz*58/1000 && peak<1 && change>.005f && change<peak,
                "elastic return behind impact "+start+"/"+peak+"/"+change);
            Debug.Log("FESTIVAL_RIVAL_MIX_OK first="+start+" hz="+Hz+" peak="+peak+" change="+change);
            if(savePrefixes!=null && System.Array.IndexOf(savePrefixes,"rival-return-audio")>=0) SaveMix(pair);
        }

        // Repaint real enemy turns, including the last blow and a failed
        // heal. No injected target or outcome, no extra random draws.
        IEnumerator CheckRivalMisfires()
        {
            var end=new WaitForEndOfFrame();
            int mask=0,samples=0;
            float jump=0,reach=0;
            selected=me=0;
            local=null;
            uint[] seeds={201,202,203,205,208,201};
            for(int run=0;run<seeds.Length;run++) {
                uint seed=seeds[run];
                nightMode=run==seeds.Length-1;
                var match=new PracticeRound(seed,me,nightMode?new NightRoutes(seed).Next():null,31,true,1);
                game=match.State;
                Go(Page.Game);
                displayAt=Clock+120;
                int guard=90000;
                while(game.Phase!=Phase.Result && --guard>0 && mask!=255) {
                    StepPractice(match);
                    var h=game.Latest;
                    if(h==null || h.At!=game.Now || h.From>=0 || h.To>=0 ||
                        h.Cause!=Technique.Basic || h.Order!=0 || h.Source!=0) continue;
                    int kind=h.Delta>0?5:h.Delta==0?6:game.Phase==Phase.Replay?7:
                        !nightMode?game.Stage:Street?3:4;
                    if((mask&(1<<kind))!=0) continue;
                    int enemy=game.Enemy,team=game.Team,now=game.Now;
                    float peak=0;
                    for(int level=2;level>=0;level--) {
                        feedback=level;
                        var last=Vector2.zero;
                        float lean=0;
                        for(int step=0;step<=40;step++) {
                            float tick=h.At+step*.05f;
                            var beat=new HitBeat(game,tick);
                            PoseExchange(beat,tick,200,out _,out _,out var foot);
                            var body=Body(-1);
                            if(step<40) {
                                reach=Mathf.Max(reach,Vector2.Distance(foot,body.Ground));
                                lean=Mathf.Max(lean,Mathf.Abs(body.ResponseLean));
                                last=body.Chest;
                                if(level==0 && !Street) CheckThat(body.Lift==0 && body.Ground==foot,
                                    "no bob or rush with effects off "+kind);
                            } else jump=Mathf.Max(jump,Vector2.Distance(last,body.Chest));
                            samples++;
                        }
                        if(level==2) peak=lean;
                        CheckThat(peak>5 && Mathf.Abs(peak*StyleAmount-lean)<.002f,
                            "same self-target wind-up across effect levels "+kind);
                    }
                    CheckThat(game.Now==now && game.Enemy==enemy && game.Team==team,"poses preserve game");
                    int loops=cueCounts[LoopCue],mistakes=cueCounts[Mistake];
                    feedback=2;
                    StepPractice(match);
                    yield return end;
                    CheckThat(loopHero<0 && cueCounts[LoopCue]==loops,"no early return sign or cue");
                    if(kind==0 || kind==2 || kind==3) Shot("rival-return-"+kind+"-wind");
                    int unit=kind==3?Trip.Pack.Trail[game.Hits.Count-1].To:-1;
                    int before=unit<0?0:streetHP[unit];
                    int firstVoice=voice;
                    StepPractice(match);
                    for(int level=2;level>=0;level--) {
                        feedback=level;
                        yield return end;
                        if(kind==0 && level==2) CheckRivalMix(firstVoice);
                        CheckThat(game.Latest==h && game.Now==now+2 && game.Enemy==enemy && game.Team==team,
                            "same rival impact after repaint "+kind);
                        CheckThat(cueCounts[LoopCue]==loops+(h.Delta<0?1:0) && cueCounts[Mistake]==mistakes,
                            "single return on damage only "+kind+"/"+level);
                        bool arrow=h.Delta<0 && level>0;
                        CheckThat(arrow?loopHero==Weapon(-1) && loopTravel==1:loopHero<0,
                            "own damage only, on contact "+kind+"/"+level+" arrow "+loopHero);
                        if(kind==3) {
                            CheckThat(unit>=0 && streetHP[unit]==before+h.Delta && before>0,
                                "street health follows this unit "+level);
                            CheckStripLabel(hitText[3],"체력 "+before+" → "+streetHP[unit]);
                            CheckThat(hitText[3].cachedTextGenerator.fontSizeUsedForBestFit>=19,"street self-hit size");
                        }
                        if(kind==0 || kind==2) {
                            CheckStripLabel(hitText[1],"자폭");
                            CheckStripLabel(hitText[3],"적 "+(enemy-h.Delta)+" → "+enemy);
                            CheckThat(hitText[3].cachedTextGenerator.fontSizeUsedForBestFit>=19,
                                "readable rival HP "+kind);
                        }
                        if(level==2) Shot("rival-return-"+kind+"-hit");
                    }
                    feedback=2;
                    mask|=1<<kind;
                }
                CheckThat(guard>0,"rival practice guard");
            }
            nightMode=false;
            Debug.Log("FESTIVAL_RIVAL_PATH mask="+mask+" samples="+samples+" jump="+jump+" reach="+reach);
            CheckThat(mask==255,"self impacts in quick, street and boss "+mask);
            CheckThat(samples==984 && reach<=19.01f && jump<9,"bounded rival return");
            Debug.Log("FESTIVAL_RIVAL_RETURN_OK damage=6 heal=1 full=1 levels=3 samples="+samples+" cues=6");
        }

        IEnumerator CheckRivalResponse()
        {
            int all=(1<<RivalResponse.Profiles.Length)-1;
            foreach(var response in RivalResponse.Profiles) {
                CheckThat(response.Twist(0)==0 && response.Twist(6)==0 && response.Lift>0,"resting rival");
                float peak=0;
                for(int i=0;i<120;i++) peak=Mathf.Max(peak,Mathf.Abs(response.Twist(i*.05f)));
                CheckThat(peak>3 && peak<12,"bounded torsion "+peak);
            }
            var end=new WaitForEndOfFrame();
            int seen=0,stages=0;
            var routes=new NightRoutes(3705);
            local=null;
            feedback=2; me=0; selected=0; bossTrial=false;
            for(int run=0;run<72 && seen!=all;run++) {
                nightMode=(seen&7)==7;
                uint seed=(uint)(239+43*run);
                var match=new PracticeRound(seed,me,nightMode?routes.Next():null,31,true,run%3);
                game=match.State;
                Go(Page.Game);
                displayAt=Clock+120;
                int guard=90000;
                while(game.Phase!=Phase.Result && --guard>0 && seen!=all) {
                    StepPractice(match);
                    var h=game.Latest;
                    if(!InFight || h==null || h.To>=0 || h.From<0 || h.Blocked>0 ||
                        h.At+1!=game.Now || h.Cause==Technique.Overtime) continue;
                    var air=new HitBeat(game,game.Now);
                    if(air.Hit!=h || !air.Heavy || air.Finisher) continue;
                    int slot=Street?Trip.Pack.Trail[air.Index].To:-1;
                    if(Street && (slot<0 || Trip.Pack.Life[slot]<=0)) continue;
                    int style=nightMode?3+(int)RivalImpact.Agent(Street?Trip.UnitArt(slot):Trip.Enemy):game.Stage;
                    int flag=1<<style;
                    if((seen&flag)!=0) continue;
                    int cue=FirstBodyCue+style,count=cueCounts[cue];
                    yield return end;
                    CheckThat(BodyCue(air)==cue && count==cueCounts[cue],"quiet until contact "+style);
                    StepPractice(match);
                    yield return end;
                    var hit=new HitBeat(game,game.Now);
                    var first=Body(-1);
                    CheckThat(hit.Hit==h && hit.Motion==0 && first.Pose==3 && cueCounts[cue]==count+1,
                        "resonance on contact "+style);
                    yield return end;
                    CheckThat(cueCounts[cue]==count+1,"one body cue per contact "+style);
                    Shot("surface-"+style+"-stop");
                    for(int i=0;i<3;i++) StepPractice(match);
                    yield return end;
                    var recoil=new HitBeat(game,game.Now);
                    var body=Body(-1);
                    CheckThat(recoil.Hit==h && recoil.Motion>0 && cueCounts[cue]==count+1 &&
                        body.Lift>first.Lift && Mathf.Abs(body.Tilt-first.Tilt)>.1f,"lift and release "+style);
                    Shot("surface-"+style+"-lift");
                    seen|=flag;
                    if(Street) stages++;
                }
                CheckThat(guard>0,"resonance playthrough");
            }
            nightMode=false;
            CheckThat(seen==all && stages>0,"all 11 surfaces "+seen+" roads="+stages);
            Debug.Log("FESTIVAL_BODY_MOTION_OK quick=3 materials=8 single=11 flight=11 streets="+stages);
        }

        Impact floorDigits;
        IEnumerator CheckLandingSpace()
        {
            var end=new WaitForEndOfFrame();
            CheckLandingInk();
            int checkedLandings=0,recapLandings=0,reduced=0;
            int staff=0,encore=0,quietStaff=0;
            int liveShoe=0,replayShoe=0,muteShoe=0;
            var counters=cueCounts;
            cueCounts=new int[tones.Length];
            bool quiet=silent;
            int oldEffects=effectsLevel;
            silent=false; effectsLevel=8;
            int Shoes() => cueCounts[FirstShoe]+cueCounts[FirstShoe+1]+cueCounts[FirstShoe+2]+cueCounts[FirstShoe+3];
            PracticeRate=0; local=null; network=false; showHands=true;
            int contacts=0,frames=0,friends=0,rivals=0,recaps=0,deep=0,overlap=0,pics=0;
            float worst=0;
            int recent=-1,hidden=0,stepped=0,proof=0;
            float longest=0,fastest=0;
            Vector2[] previous=new Vector2[4];
            for(int run=0;run<192;run++) {
                uint seed=(uint)(run==0?32:6451+run*519);
                me=run==0?2:run%4;
                bossTrial=nightMode=run>=144; trialZone=-1;
                int level=run==0?0:run%Shift.Count;
                var match=nightMode?PracticeRound.BossTrial(seed,me,new NightRoutes(seed+257).Next(),31,true,level,fullRules:true):
                    new PracticeRound(seed,me,turns:true,level:level);
                game=match.State; Go(Page.Game); displayAt=Clock+600;
                int guard=14000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    StepPractice(match);
                    if(!Replay || game.Latest==null) continue;
                    var beat=new HitBeat(game,game.Now);
                    if(!beat.Thrown || beat.Age>12) continue;
                    int to=beat.Hit.To;
                    if(!beat.Recap && beat.Age==0) contacts++;
                    if(beat.Recap) recaps++;
                    if(to>=0 && beat.FloorAge>=0 && beat.FloorAge<1.9f) {
                        int hero=game.Players[to].Hero,bit=1<<hero;
                        if(((beat.Recap?replayShoe:liveShoe)&bit)==0) {
                            int cue=FirstShoe+hero,prior=cueCounts[cue],sum=Shoes();
                            int stamp=beat.Hit.At*2+(beat.Recap?1:0);
                            yield return end;
                            CheckThat(lastFall==stamp && cueCounts[cue]==prior+1 && Shoes()==sum+1,
                                "one crew landing sound "+hero+" "+beat.Recap+" "+beat.FloorAge);
                            yield return end;
                            CheckThat(Shoes()==sum+1,"no repeated bounce "+hero);
                            if(beat.Recap) replayShoe|=bit;
                            else liveShoe|=bit;
                        } else if(!beat.Recap && (muteShoe&bit)==0 && lastFall!=beat.Hit.At*2) {
                            int sum=Shoes();
                            silent=true;
                            yield return end;
                            silent=false;
                            yield return end;
                            CheckThat(lastFall==beat.Hit.At*2 && Shoes()==sum,"muted floor stays quiet on resume "+hero);
                            muteShoe|=bit;
                        }
                    }
                    if(to>=0 && beat.FloorAge>=1.82f && beat.FloorAge<3.5f) {
                        int hero=game.Players[to].Hero,bit=1<<hero;
                        if(((beat.Recap?encore:staff)&bit)==0) {
                            if(beat.Recap) encore|=bit;
                            else staff|=bit;
                            for(feedback=2;feedback>=0;feedback--) {
                                floorDigits=null;
                                yield return end;
                                if(feedback==2) CheckThat(floorDigits==beat.Hit,"visible damage on landing "+hero);
                                CheckThat(shownLanding==(feedback==2?DuoArt.CrewFloor+hero:-1) &&
                                    LandingStyle(beat)<0,"one crew print on the right fall "+hero+" "+feedback);
                                if(feedback==2) Shot("arc-crew-"+(beat.Recap?"replay-":"live-")+hero);
                                else {
                                    quietStaff++;
                                    if(!beat.Recap && hero==2) Shot("arc-crew-quiet-"+feedback);
                                }
                            }
                            feedback=2;
                        }
                    }
                    if(to<0 && beat.FloorAge>=1.82f && beat.FloorAge<3.5f) {
                        int style=LandingStyle(beat);
                        int bit=1<<style;
                        if(style>=0 && ((beat.Recap?recapLandings:checkedLandings)&bit)==0) {
                            if(beat.Recap) recapLandings|=bit;
                            else checkedLandings|=bit;
                            for(feedback=2;feedback>=0;feedback--) {
                                yield return end;
                                CheckThat(shownLanding==(feedback==2?style:-1),"landing intensity "+feedback+" "+style);
                                if(feedback==2) Shot("arc-art-"+(beat.Recap?"replay-":"live-")+style);
                                else reduced++;
                            }
                            feedback=2;
                        }
                    }
                    for(int fx=2;fx>=0;fx--) {
                        feedback=fx;
                        PoseExchange(beat,game.Now,0,out _,out _,out _);
                        KeepInside();
                        frames++;
                        var target=Body(to);
                        if(run==0 && game.Stage==1 && !beat.Recap && beat.Age==6 && feedback==2) {
                            yield return end;
                            Shot("arc-bori");
                        }
                        for(int i=0;i<game.Count;i++) {
                            if(i==to || i==beat.Hit.From || i==beat.Hit.Partner) continue;
                            var old=cast[i];
                            old.Ground-=arcStep[i];
                            float before=FallingMargin(target,old,to<0);
                            if(before<0) hidden++;
                            float move=arcStep[i].magnitude;
                            if(move>0) stepped++;
                            longest=Mathf.Max(move,longest);
                            if(feedback==0) CheckThat(move==0,"no automatic step when reduced");
                            if(feedback==2) {
                                if(beat.Age>1) fastest=Mathf.Max(fastest,Vector2.Distance(arcStep[i],previous[i]));
                                previous[i]=arcStep[i];
                            }
                            float gap=FallingMargin(target,cast[i],to<0);
                            if(feedback==2 && before< -26 && run!=recent && proof<5) {
                                recent=run;
                                yield return end;
                                Shot("arc-step-"+proof++);
                            }
                            if(gap>=0) continue;
                            overlap++;
                            if(to<0) rivals++; else friends++;
                            if(gap< -15) deep++;
                            worst=Mathf.Min(worst,gap);
                            if(gap< -26 && pics<3 && feedback==2) {
                                recent=run;
                                yield return end;
                                Shot("arc-"+pics++);
                            }
                        }
                    }
                    feedback=2;
                }
                CheckThat(guard>0,"end launch "+run);
            }
            Debug.Log("FESTIVAL_LANDING_INK quick="+(checkedLandings&7)+" materials="+NightCatalog.Bits(checkedLandings>>3)+
                " replay="+NightCatalog.Bits(recapLandings)+" reduced="+reduced);
            CheckThat((checkedLandings&recapLandings&7)==7 && reduced>=12,"three finish effects live and replay");
            CheckThat(staff==15 && encore==15 && quietStaff==16,"four distinct crew landings "+staff+"/"+encore);
            Debug.Log("FESTIVAL_CREW_FALL_OK live=4 replay=4 reduced="+quietStaff);
            CheckThat(liveShoe==15 && replayShoe==15 && muteShoe==15,"crew shoe coverage "+liveShoe+"/"+replayShoe+"/"+muteShoe);
            Debug.Log("FESTIVAL_SHOE_CUES_OK live=4 replay=4 muted=4 repeat=0");
            silent=quiet; effectsLevel=oldEffects;
            cueCounts=counters;
            Debug.Log("FESTIVAL_ARC_CHECK games=192 contacts="+contacts+" frames="+frames+" replay="+recaps+
                " friends="+friends+" rivals="+rivals+" overlaps="+overlap+" deep="+deep+" worst="+worst+
                " before="+hidden+" steps="+stepped+" longest="+longest+" fastest="+fastest);
            CheckThat(frames>50000 && contacts>350 && recaps>11000 && hidden>35 && stepped>0,"landing coverage");
            CheckThat(overlap==0 && fastest<70 && longest<165,"keep spectator faces clear during throws");
        }
    }
}
#endif
