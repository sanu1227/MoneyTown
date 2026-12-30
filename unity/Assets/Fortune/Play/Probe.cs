using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
#if !FESTIVAL_PROBE
        const float PracticeRate=1;
        void StartChecks() { }
#else
        // Only compiled in the isolated FestivalQA player. No debug input or seed override ships.
        float PracticeRate=1;
        string folder,kind;
        string[] savePrefixes;
        bool failed;

        // Only a local QA run with a slow-launch allowance uses this barrier.
        // The game may still lose a connection or time out while it is open.
        IEnumerator WaitForWindows(int people,int seconds)
        {
            float start=Clock;
            if(kind!="host") File.WriteAllText(Path.Combine(folder,kind+".boot"),"");
            var end=new WaitForEndOfFrame();
            for(int i=1;i<people;i++) {
                string marker=Path.Combine(folder,(i==1?"guest":"guest"+i)+".boot");
                while(!File.Exists(marker)) {
                    yield return end;
                    CheckThat(Clock-start<seconds && page==(kind=="host"?Page.Lobby:Page.Connect),
                        "wait for local player "+i+" to finish starting");
                }
            }
            Debug.Log("FESTIVAL_WINDOWS_READY count="+people+" waited="+Mathf.RoundToInt(Clock-start));
        }

        IEnumerator CheckInviteEditing()
        {
            // Exercise only a made-up code before the real host starts.
            const string example="ABCD2345WXYZ";
            var end=new WaitForEndOfFrame();
            string original=nickname;
            CheckThat(edit=="code" && code=="" && options[focus].Id=="code","empty join points to code");
            WriteInvite("abcd-2345 wxy0");
            Select("join");
            yield return end;
            CheckThat(page==Page.Connect && link==null && inviteCursor==11 && inviteSelected &&
                InvalidDigit(code)==11,"bad digit selected");
            Shot("invite-typo");
            WriteInvite("z");
            CheckThat(code==example && Wire.IsInvite(code),"replace invalid final digit");
            for(int i=0;i<example.Length;i++) {
                float x=887.5f+(i/4)*212+(i%4)*41;
                CheckThat(ClickOption(new Vector2(x,430)) && inviteCursor==i && inviteSelected,"invite slot "+i);
                if(i==5) { yield return end; Shot("invite-correct"); }
                WriteInvite("k");
                CheckThat(code==example.Remove(i,1).Insert(i,"K"),"one edited digit "+i);
                SelectInvite(inviteCursor-1);
                EraseInvite((i&1)==0);
                CheckThat(code==example.Remove(i,1) && !inviteSelected,"delete preserves suffix "+i);
                WriteInvite(example.Substring(i,1));
                CheckThat(code==example,"insert before suffix "+i);
            }
            SelectInvite(0); SelectInvite(inviteCursor-1);
            CheckThat(inviteCursor==0 && inviteSelected,"first cell");
            SelectInvite(code.Length+1); EraseInvite(true);
            CheckThat(inviteCursor==11 && code==example.Substring(0,11),"backspace from end");
            PasteInternet("bad");
            CheckThat(code==example.Substring(0,11),"failed paste preserves typed code");
            PasteInternet(" abcd-2345-wxyz ");
            CheckThat(code==example && edit=="" && options[focus].Id=="join","paste still focuses join");
            SelectInvite(0); replace=true; WriteInvite("AB-2");
            Select("join"); yield return end;
            CheckThat(page==Page.Connect && code=="AB2" && inviteCursor==3 && !inviteSelected &&
                nickname==original && link==null,"partial code waits for more input");
            replace=true; EraseInvite(true);
            edit=""; focus=options.FindIndex(c=>c.Id=="open");
            yield return end;
            Debug.Log("FESTIVAL_INVITE_EDIT_OK slots=12 partial=1 corrected=1 paste=1");
        }

        static string Arg(string key)
        {
            string[] args=Environment.GetCommandLineArgs();
            int index=Array.IndexOf(args,"--festival-"+key);
            return index<0 || index+1>=args.Length ? "" : args[index+1];
        }
        double strikeLoadMs;
        void StartChecks()
        {
            kind=Arg("probe");
            fullResult=fullPreview=detailedBattle=Arg("details")=="yes";
            string requested=Arg("save-prefixes");
            if(requested!="") savePrefixes=requested.Split(',');
            if(kind!="turns" && kind!="night" && kind!="solo" && kind!="host" && kind!="guest" && kind!="guest2" && kind!="guest3" &&
                kind!="press" && kind!="crowd" && kind!="latejoin" && kind!="clip" && kind!="album" && kind!="profile" && kind!="marathon" && kind!="sound") return;
            if(kind!="solo") Application.targetFrameRate=30;
            string tag=Arg("session");
            if(!Wire.IsName(tag)) tag="one";
            folder=Path.GetFullPath(Path.Combine(Application.dataPath,"..","Checks",tag));
            Directory.CreateDirectory(folder);
            Application.logMessageReceived+=(line,trace,type)=>{
                if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) failed=true;
                // An exception can stop a coroutine before it reaches the next CheckThat.
                if(type==LogType.Exception) Application.Quit(1);
            };
            CheckPackedImages();
            var pool=GetComponentsInChildren<UnityEngine.UI.Graphic>(true);
            CheckThat(session==null && screenView==null && stageLights==null && numberAt==-1 &&
                voice==0 && ui.ArenaOffset==Vector2.zero && pool.Length>0,"strike preparation leaked into startup");
            foreach(var item in pool) CheckThat(!item.isActiveAndEnabled,"first frame contains combat graphics");
            Debug.Log(FormattableString.Invariant($"FESTIVAL_POOL_READY graphics={pool.Length} ms={strikeLoadMs:F3} visible=0 cues=0"));
            AudioListener.volume=0;
            Input.Walk=kind=="turns" && Arg("walk")=="yes";
            if(Input.Walk) {
                ticketPointer=previousMouse=new Vector2(-100,-100);
                feedback=2;
            }
            readStory=!Input.Walk && kind!="solo" && kind!="clip" && kind!="album";
            // Other suites exercise the returning path in their own profiles.
            if(!Input.Walk && Arg("tutorial")!="yes") PlayerPrefs.SetInt(TutorialKey,1);
            StartCoroutine(Check());
        }

        void CheckPackedImages()
        {
            CheckThat(visiblePixels?.Length==atlas.Length,"scene has original pixel sizes");
            int padded=0;
            for(int i=0;i<atlas.Length;i++) {
                var image=atlas[i];
                var box=visiblePixels[i];
                CheckThat(image.format==TextureFormat.BC7 && !image.isReadable && image.mipmapCount>1 &&
                    image.width==((box.x+3)&~3) && image.height==((box.y+3)&~3),
                    "BC7 image "+image.name);
                // Pass through the same UV conversion used for panoramas and
                // portraits. Probe both ends of the sheet and its mirror seam.
                var all=ui.ContentUV(image.name,new Rect(0,0,1,1));
                var flip=ui.ContentUV(image.name,new Rect(1,.5f,-.5f,.5f));
                float w=image.width,h=image.height;
                CheckThat(all.x==0 && Mathf.Abs(all.yMax-1)*h<.001f &&
                    Mathf.Abs(all.xMax*w-box.x)<.001f && Mathf.Abs((1-all.y)*h-box.y)<.001f &&
                    Mathf.Abs(flip.x*w-box.x)<.001f && Mathf.Abs(flip.xMax*w-box.x*.5f)<.001f &&
                    Mathf.Abs(flip.yMax-1)*h<.001f && Mathf.Abs((1-flip.y)*h-box.y*.5f)<.001f,
                    "content and mirrored corner "+image.name);
                if(image.width!=box.x || image.height!=box.y) padded++;
                if(image.name=="Gunwoo") CheckThat(box==new Vector2Int(1254,1254),"actor ink bounds");
                if(image.name=="NightCast0") CheckThat(box==new Vector2Int(1122,1402),"rival ink bounds");
                if(image.name=="TrailSurf") CheckThat(box==new Vector2Int(2061,763),"panorama bounds");
            }
            CheckThat(padded>0,"missing image padding");
            Debug.Log("FESTIVAL_IMAGES_OK count="+atlas.Length+" padded="+padded+" format=BC7");
        }

        void CheckThat(bool condition,string reason)
        {
            if(condition && !failed) return;
            if(failed) reason="earlier player error before "+reason;
            Debug.LogError("FESTIVAL_PROBE_FAIL "+kind+" "+reason);
            Application.Quit(1);
            throw new InvalidOperationException(reason);
        }

        void Select(string id)
        {
            // Exercise the visible path to a folded poster action. On other
            // screens a missing button must still fail its own test.
            bool poster=page==Page.Home && (id=="book" || id=="shelf" || id=="turnFilm" || id=="nightHome");
            bool depot=page==Page.NightHome && (id=="nightTrial" || id=="nightPickRoad" || id=="turnFilm");
            bool draft=page==Page.Draft && (id=="coach" || id=="origin" || id=="shiftMenu");
            if((poster || depot || draft) && !homeExtras && !menu && !shiftOpen) {
                SimpleClick("homeMore");
                ui.Begin();
                PaintPage();
                Canvas.ForceUpdateCanvases();
            }
            CheckThat(options.Exists(c=>c.Id==id && c.Active),"No active button "+id);
            Activate(id);
        }
        void CheckCaption(Impact h)
        {
            var text=Caption(h);
            string to=NameOf(h.To),amount=Roster.Change(h);
            string source=Roster.Describe(h,NameOf(h.From),to,h.Partner<0?null:NameOf(h.Partner),Moment.Verdict(game,h));
            string linkTarget=h.Cause==Technique.Overtime?Roster.RulingSide(h):to;
            CheckThat(text.Amount==amount && text.Target==to+"  "+amount && text.Link==linkTarget+" "+amount &&
                text.Badge==(h.To<0?amount:text.Target) && text.Description==source,"caption matches actual hit");
            CheckThat(object.ReferenceEquals(text.Description,Caption(h).Description),"reuse unmodified words");
            string venue=game.Rule>0?Roster.Rules[game.Rule]+(game.Frenzy?" 발동":""):Roster.Streets[0];
            CheckThat(RoundHeading()==Roster.Rounds[game.Stage]+"   /   "+venue,"round and active rule");
            for(int i=0;i<game.Count;i++) {
                bool away=network && !room.Seats[i].Online;
                bool popular=game.Favorite==i && !Replay;
                string expected=(i==me?"나 ":"")+NameOf(i)+(away?"  자동":"")+(popular?"  인기 폭발":"");
                CheckThat(PlayerCaption(i,away,popular)==expected,"player badge");
            }
        }

        void CheckSheet(int stage)
        {
            var sheet=sheets[stage];
            CheckThat(sheet!=null && sheet.Sample.Stage==stage && sheet.Sample.Wins==stagedWins[stage] &&
                sheet.Sample.Titles==stagedTitles[stage],"opening sample preserved");
            bool returns=game.Starts[stage].Rule==MarketRule.Payback;
            var f=sheet.Sample;
            CheckThat(AcceptsForecast(game,stage,f) && f.Rule==game.Starts[stage].Rule &&
                !AcceptsForecast(null,stage,f) && !AcceptsForecast(game,(stage+1)%3,f),"match original prediction");
            if(stage>0) CheckThat(!AcceptsForecast(new Match(1,0,1).State,stage,f),"late forecast after a restart");
            CheckThat((sheet.Returns!=null)==returns && (!returns || game.AllowPayback) &&
                f.PaidDamage<=f.Misfires && f.PaidHeal<=f.Gifts &&
                f.PaidBoth>=0 && f.PaidBoth<=Math.Min(f.PaidDamage,f.PaidHeal) &&
                f.PaidDamage+f.PaidHeal-f.PaidBoth<=Match.RoundOdds.Trials &&
                (returns || f.PaidDamage+f.PaidHeal==0),"payback forecasts follow the opening rule");
            int total=0;
            for(int i=0;i<4;i++) {
                total+=sheet.Ends[i];
                CheckThat((i>=stage || sheet.Ends[i]==0) && sheet.Ends[i]>=0 &&
                          sheet.Percent[i]==Match.RoundOdds.Estimate(sheet.Ends[i]),"valid tournament exits");
            }
            CheckThat(total==Match.RoundOdds.Trials && sheet.Ends[3]==stagedTitles[stage] &&
                sheet.Ends[stage]+stagedWins[stage]==total,"each simulated party counted once");
            for(int i=0;i<6;i++) CheckThat(sheet.Rates[i]==Match.RoundOdds.Estimate(sheet.Occurred[i]),
                "round event rate");
        }
        void CheckOdds()
        {
            CheckSheet(game.Stage);
            CheckThat(string.Join("/",sheets[game.Stage].Draw)==string.Join("/",OddsValues),"matched single draws");
            CheckThat(oddsStage==game.Stage && openingWins>=0 && openingWins<=Match.RoundOdds.Trials &&
                estimate==Match.RoundOdds.Estimate(openingWins) && signatureOdds==Roster.SignatureInfo(game.Stage),
                "current round prediction and opponent odds");
            CheckThat(roundForecasts[game.Stage]==estimate,"keep the correct opening forecast");
            CheckThat(titleWins>=0 && titleWins<=openingWins && (game.Stage!=2 || titleWins==openingWins) &&
                titleEstimate==Match.RoundOdds.Estimate(titleWins) && titleForecasts[game.Stage]==titleEstimate,
                "championship odds follow the surviving teams");
            var labels=game.Rule==MarketRule.Knot?"40%/40%/10%/10%":
                game.Rule==MarketRule.Tonic?"50%/10%/20%/20%":"60%/20%/10%/10%";
            CheckThat(string.Join("/",OddsValues)==labels && changedOdds==(game.Stage==0 && game.Rule!=MarketRule.First),
                "odds labels match roll table");
            for(int i=0;i<4;i++) CheckThat(OddsValues[i]==(10*OddsFaces[i])+"%" &&
                OddsFaces[i]-oddsShift[i]==(i==0?6:i==1?2:1),"ten markers and arrows");
        }

        void Shot(string title,int guideStage=-1)
        {
            // A hidden Windows player may skip presenting its swap chain. Render the live camera
            // to a same-size target so the test never reads a minimized window or the desktop.
            var tex=ParkCamera.Capture(Camera.main,Screen.width,Screen.height);
            try {
                // The pause panel and the mat can share the same ink at the centre and corner.
                // Sample the whole camera output and reject flat or nearly blank captures.
                float dark=1,light=0;
                for(int y=1;y<24;y+=2) for(int x=1;x<40;x+=2) {
                    float level=tex.GetPixel(tex.width*x/40,tex.height*y/24).grayscale;
                    dark=Mathf.Min(dark,level);
                    light=Mathf.Max(light,level);
                }
                if(light-dark<=.25f) {
                    // With letterboxing the coarse grid can fall between every
                    // line of the odds sheet. Check the play area at 4x density
                    // on each axis. A single bright pixel cannot rescue a frame.
                    float scale=Mathf.Min(tex.width/1600f,tex.height/900f);
                    float range=light-dark;
                    int distinct=0;
                    for(int y=1;y<96;y+=2) for(int x=1;x<160;x+=2) {
                        float level=tex.GetPixel((int)(tex.width*.5f+(x-80)*10f*scale),
                            (int)(tex.height*.5f+(y-48)*(450f/48)*scale)).grayscale;
                        if(level-dark>.25f) distinct++;
                    }
                    CheckThat(distinct>=8,"empty frame "+title+" range="+range+" contrasting="+distinct);
                    Debug.Log("FESTIVAL_FRAME_DETAIL "+title+" range="+range+" contrasting="+distinct);
                }
                if(kind=="clip") File.WriteAllBytes(Path.Combine(folder,"frames",title+".jpg"),tex.EncodeToJPG(recordingTurns?91:97));
                else {
                    string path=Path.Combine(folder,kind+"-"+title+".png");
                    CheckThat(!File.Exists(path),"duplicate capture "+title);
                    // Rendering and validity checks always run. Long suites can
                    // retain just the requested evidence without cycling GBs of PNGs.
                    if(savePrefixes==null || Array.Exists(savePrefixes,p=>title.StartsWith(p,StringComparison.Ordinal)))
                        File.WriteAllBytes(path,tex.EncodeToPNG());
                    if(guideStage>=0) {
                        string directory=Path.Combine(folder,"guide");
                        Directory.CreateDirectory(directory);
                        File.WriteAllBytes(Path.Combine(directory,guideStage.ToString("D3")+".jpg"),tex.EncodeToJPG(84));
                    }
                }
            } finally {
                Destroy(tex);
            }
        }
        // Find real matches with the reference gag and a contrasting loss. No roll is injected.
        static uint FindSeed(bool win)
        {
            for(uint seed=1;seed<2000;seed++) {
                var m=new Match(seed,0,1,2,3);
                var s=m.State;
                bool strike=false;
                int flowers=0,finalStart=0;
                for(int n=0;n<7400 && s.Phase!=Phase.Result;n++) {
                    m.Tick();
                    var h=s.Latest;
                    if(s.Stage==1 && h!=null && h.From==0 && h.To<0 && h.Delta<=-4 && h.Order==0 && s.Phase==Phase.Fight) strike=true;
                    if(s.Stage==2 && s.Phase==Phase.Fight) finalStart=s.Since;
                    if(s.Stage==2 && h!=null && h.From==0 && h.To<0 && h.Delta>0) flowers=h.At;
                }
                int replay=s.Now-Frame.ReplayTicks;
                int action=Math.Max(finalStart,Math.Min(flowers-48,replay-9*Frame.Rate));
                if(s.Phase==Phase.Result && (win?s.Won && strike && flowers>action && flowers<action+6*Frame.Rate &&
                    action+9*Frame.Rate<=replay && s.Best>=3:!s.Won)) return seed;
            }
            return 0;
        }
        // Advance an actual strong strike one match tick at a time. Re-render contact twice
        // to catch duplicated sound on a fast display and check that reduced effects keep recoil.
        Vector2 arenaMotion;

        IEnumerator CheckStrike(bool duet)
        {
            var end=new WaitForEndOfFrame();
            int previous=feedback;
            bool quiet=silent;
            silent=false;
            feedback=2;
            Practice(Showcase.Club(duet));
            PracticeRate=0;
            displayAt=Clock+30;
            while(game.Phase!=Phase.Result && game.Now<7400 && !Showcase.ClubContact(game,duet)) local.Tick();
            CheckThat(Showcase.ClubContact(game,duet),"find club strike");
            // Full effects add the pair's answer to both weapons and the body hit.
            int sounds=duet?4:2;
            string prefix=duet?"paired-":"";
            yield return end;
            CheckThat(cast[0].Pose==4 && cast[BossSlot].Pose==0,"windup");
            Vector2 toFriend=cast[1].Chest-cast[0].Chest;
            var step=ClearLunge(0,toFriend);
            CheckThat(step.magnitude<=toFriend.magnitude && (toFriend-step).magnitude>=
                Mathf.Min(toFriend.magnitude,(cast[0].Size+cast[1].Size)*.37f)-.01f,"swing leaves friend visible");
            CheckThat(ClearLunge(0,Vector2.zero)==Vector2.zero,"stationary swing");
            Shot(prefix+"windup");
            int before=voice;
            local.Tick();
            yield return end;
            CheckThat(voice==before && cast[BossSlot].Pose==0,"no early hit sound");
            local.Tick();
            yield return end;
            var impact=cast[BossSlot];
            var recent=new HitBeat(game,Present);
            CheckThat(voice==before+sounds && Heard(before,Smack+Weapon(0))==1 && Heard(before,BodyCue(recent))==1,
                "club and body once, duet="+duet+" expected="+sounds+" actual="+(voice-before));
            if(duet) {
                int mate=game.Latest.Partner;
                int pair=DuoId(0,mate);
                CheckThat(pair>=0 && Heard(before,Smack+Weapon(mate))==1 && Heard(before,FirstDuetAnswer+pair)==1,
                    "partner weapon and matching duet answer once, pair="+pair);
            }
            CheckThat(cast[0].Pose==2 && impact.Pose==3 && impact.Tint!=Board.White && arenaMotion.sqrMagnitude>1,
                "strike pose, recoil, flash and shake, duet="+duet);
            CheckThat(HandsVisible(recent) && recent.LatestBy(game,game.Latest.From)==game.Latest &&
                (!duet || recent.LatestBy(game,game.Latest.Partner)==game.Latest),"live actor and duet hand");
            Shot(prefix+"smash");
            feedback=0;
            yield return end;
            var gentle=cast[BossSlot];
            Vector2 origin=new Vector2(OpponentX,OpponentY);
            // A contact nudges the floor marker even in reduced motion.
            // Compare the two amplitudes, then hold the same setting across frames.
            CheckThat(voice==before+sounds && gentle.Tint==Board.White && arenaMotion==Vector2.zero && ui.ArenaOffset==Vector2.zero &&
                (gentle.Ground-origin).sqrMagnitude<(impact.Ground-origin).sqrMagnitude &&
                Vector2.Dot(gentle.Ground-origin,impact.Ground-origin)>0,"one quiet contact, smaller push and no flash");
            Shot(prefix+"smash-quiet");
            local.Tick();
            yield return end;
            CheckThat(cast[BossSlot].Ground==gentle.Ground && cast[BossSlot].Pose==3,"hold contact");
            feedback=2;
            for(int i=0;i<2;i++) local.Tick();
            yield return end;
            CheckThat(cast[BossSlot].Ground.x>impact.Ground.x && cast[BossSlot].Lift>impact.Lift && cast[0].Pose==2,"directional recoil");
            Shot(prefix+"recoil");
            for(int i=0;i<2;i++) local.Tick();
            yield return end;
            CheckThat(cast[0].Pose==5 && voice==before+sounds,"follow-through");
            Shot(prefix+"follow");
            feedback=previous;
            silent=quiet;
            PracticeRate=1;
            Debug.Log("FESTIVAL_STRIKE_OK duet="+duet+" layers="+sounds);
        }
        IEnumerator CheckAttempts()
        {
            var end=new WaitForEndOfFrame();
            int old=selected,level=feedback;
            PracticeRate=0;
            int tests=0;
            for(int seat=0;seat<4;seat++) for(int verb=5;verb<=8;verb++) {
                selected=seat;
                Practice(117u);
                feedback=2;
                displayAt=Clock+30;
                while(game.Phase==Phase.Draw) local.Tick();
                var p=game.Players[seat];
                CheckThat(TryPlay(verb) && p.Inputs==1,"press first gesture");
                int tx=p.X,ty=p.Y,team=game.Team,enemy=game.Enemy;
                for(int i=1;i<=8;i++) {
                    local.Tick();
                    yield return end;
                    CheckThat(p.X==tx && p.Y==ty && p.Verb==verb && p.Inputs==1 && game.Team==team &&
                        game.Enemy==enemy && game.Hits.Count==0,"a manual gesture does not resolve a hit");
                    var f=cast[seat];
                    CheckThat(f.Ground.x>0 && f.Ground.x<1600 && f.Ground.y<790,"attempt stays in view");
                    if(i==3 && verb==6) CheckThat(f.Pose==1 && f.Lift>0,"dodge travels");
                    if(i==3 && verb==7) CheckThat(f.Pose==2 && Mathf.Abs(f.Tilt)>2,"lean on dash");
                    if(i==2 && verb==8) CheckThat(f.Lift>12 && f.Pose==4,"slam in air");
                    if(i==5 && verb==8) CheckThat(f.Lift==0 && f.Pose==5,"slam lands with the dust");
                    if(i==2 && seat==0 && verb==8) Shot("attempt-air");
                    if(i==3 && seat==0 && verb==8) Shot("attempt-drop");
                    bool show=verb==8?i==5:i==3;
                    string name=verb==8?"slam":verb==7?"dash":verb==6?"dodge":"attack";
                    if(show && (seat==0 || seat==3 && verb>=7)) {
                        Shot("attempt-"+name+seat);
                        feedback=0;
                        yield return end;
                        CheckThat(cast[seat].Ground==f.Ground && cast[seat].Pose==f.Pose,"reduced motion keeps pose and feet");
                        if(seat==0 && verb==7) Shot("attempt-quiet");
                        feedback=2;
                    }
                    if(i==8) CheckThat(f.Ground==new Vector2(tx,ty) && f.Pose==0 && f.Lift==0 && f.Tilt==0,"recover at the rolled destination");
                    if(i==8 && verb==5) {
                        // The local pose must respond even while the last authoritative move is the old attack.
                        network=true;
                        localVerb=6;
                        lastInput=Clock-.1f;
                        StageCast(new HitBeat(game,game.Now),game.Now,12);
                        network=false;
                        CheckThat(cast[seat].Step==6 && cast[seat].Pose==1 && cast[seat].Lift>20 && p.Verb==5,
                            "dodge anticipates the network echo without altering the server move");
                    }
                }
                tests++;
            }
            selected=old;
            feedback=level;
            PracticeRate=1;
            Debug.Log("FESTIVAL_ATTEMPT_OK count="+tests);
        }
        IEnumerator CheckFriends()
        {
            var labels=new string[4];
            CompactNames(new[]{"밤샘배달조장","밤샘기획조장","밤샘디자인조장","나"},labels,4);
            CheckThat(labels[0]=="1P 밤" && labels[1]=="2P 밤" && labels[2]=="3P 밤" && labels[3]=="4P 나",
                "distinguish colliding abbreviations and reserved labels");
            CompactNames(new[]{"떡볶이대장",Roster.Beasts[2]},labels,2);
            CheckThat(labels[0]=="떡볶이대장" && labels[1]=="2P 솜","duo names and opponent alias");
            // This run has a real Hongsi -> Jangdan mishap. The healing showcase need not have one.
            Practice(Showcase.Friends());
            PracticeRate=0;
            displayAt=Clock+30;
            while(game.Phase!=Phase.Result && game.Now<7400) {
                local.Tick();
                if(Showcase.Apology(game)) break;
            }
            CheckThat(Showcase.Apology(game),"argument follows friendly fire");
            yield return new WaitForEndOfFrame();
            CheckThat(game.Players[me].Cheer==0 && game.Players[me].Inputs==0,"player stays in control");
            Shot("friends");
            var recent=new HitBeat(game,Present);
            var mistake=recent.LatestBy(game,2);
            CheckThat(HandsVisible(recent) && mistake!=null && mistake.Blunder && mistake.To==1 &&
                handChange[2]==Roster.Change(mistake),"friends keep actual mishap");
            Toggle(true);
            yield return new WaitForEndOfFrame();
            Select("traySetup");
            yield return new WaitForEndOfFrame();
            Select("pause");
            yield return new WaitForEndOfFrame();
            CheckThat(!HandsVisible(recent) && !showHands,"prefer keys");
            Shot("friends-keys");
            ShowResults(true);
            yield return new WaitForEndOfFrame();
            CheckThat(HandsVisible(recent) && handChange[2]==Roster.Change(mistake),"restore same hand");
            PracticeRate=1;
            Debug.Log("FESTIVAL_FRIENDS_OK hands, duet, aliases, apology, key hints");
        }

        IEnumerator CheckSpecials()
        {
            // One unmodified practice run contains both directions of the tiger's transfer,
            // two different drum targets, an own goal and a clean two-player strike.
            Practice(Showcase.Signatures());
            PracticeRate=0;
            displayAt=Clock+60;
            var end=new WaitForEndOfFrame();
            var shots=new System.Collections.Generic.HashSet<string>();
            while(game.Phase!=Phase.Result && game.Now<7400) {
                local.Tick();
                if(!InFight) continue;
                var h=game.Latest;
                string image=Showcase.Still(game);
                if(image==null || !shots.Add(image)) continue;
                var before=Wire.Encode(game);
                yield return end;
                CheckThat(Wire.Encode(game)==before,"rendering never changes the draw");
                if(image=="duet" || image=="duet-miss") {
                    CheckThat(h.Partner!=h.From && game.Charge==0 && h.ChargeBefore==game.Capacity,"duet meter spent at contact");
                    CheckThat(cast[h.From].Pose==2 && cast[h.Partner].Pose==2 && Body(h.To).Pose==3,"both players strike together");
                    int sounded=voice;
                    yield return end;
                    CheckThat(voice==sounded,"no repeat on held duet pose");
                }
                Shot(image);
            }
            CheckThat(shots.Count==Showcase.ShotCount && game.Phase==Phase.Result,"all signature shots");
            PracticeRate=1;
            Debug.Log("FESTIVAL_TECHNIQUE_OK count="+shots.Count);
        }

        int Heard(int first,int tone)
        {
            CheckThat(voice-first<=Voices,"cue channel wrap");
            int count=0;
            for(int i=first;i<voice;i++) if(cues[i%Voices].clip==tones[tone]) count++;
            return count;
        }

        IEnumerator CheckMarket()
        {
            var end=new WaitForEndOfFrame();
            var shots=new System.Collections.Generic.HashSet<string>();
            bool quiet=silent;
            silent=false;
            Practice(Showcase.Market());
            PracticeRate=0;
            displayAt=Clock+60;
            while(game.Phase!=Phase.Result && game.Now<8000) {
                local.Tick();
                var image=Showcase.MarketStill(game);
                if(image==null || !shots.Add(image)) continue;
                var state=Wire.Encode(game);
                int sent=voice;
                yield return end;
                if(image=="pouch-hit" || image=="pouch-heal" || image=="pouch-ready") {
                    yield return end;
                    CheckThat(Heard(sent,CapsuleCue)==(image=="pouch-ready"?0:1),"capsule opens once at contact");
                }
                if(game.Phase==Phase.Draw) {
                    float limit=Clock+6;
                    while(openingWins<0 && Clock<limit) yield return end;
                    CheckOdds();
                }
                if(image=="pouch-ready") {
                    CheckThat(!game.Healing && game.Latest.Partner==game.Actor &&
                        game.Latest.Cause==Technique.Duet,"only the partner knows whose gift it is");
                }
                CheckThat(state==Wire.Encode(game),"market UI cannot alter a draw");
                Shot(image);
            }
            CheckThat(shots.Count==Showcase.MarketCount && game.Phase==Phase.Result,"twin and gift outcome captures");
            silent=quiet;
            Debug.Log("FESTIVAL_MARKET_OK count="+shots.Count+" capsule=2");
            PracticeRate=1;
        }

        IEnumerator CheckBoothLines()
        {
            int found=0;
            for(uint seed=1;seed<40 && found!=7;seed++) {
                Practice(seed);
                PracticeRate=0;
                displayAt=Clock+60;
                while(game.Phase!=Phase.Result && found!=7) {
                    local.Tick();
                    var h=game.Latest;
                    if(h==null || !h.Blunder || h.At!=game.Now || game.Phase!=Phase.Fight) continue;
                    CheckThat(BoothReply(new HitBeat(game,Present))==null,"no early line");
                    var line=BoothLine.Read(game,new HitBeat(game,Present+HitBeat.Flight));
                    int sample=h.Focus!=0 && line.Text=="귀에 팝콘 꼈어."?1:h.Partner>=0 && h.To>=0?2:
                        h.To<0 && line.Speaker<0?4:0;
                    if(sample==0 || (found&sample)!=0) continue;
                    for(int i=0;i<5;i++) local.Tick();
                    yield return new WaitForEndOfFrame();
                    CheckThat(game.Latest==h && lastRole==Roster.Actor(line.Speaker,game) &&
                        lastLine==line.Text,"wrong hit shows the speaker and reply");
                    Shot(sample==1?"quip-ear":sample==2?"quip-pair":"quip-rival");
                    found|=sample;
                }
            }
            PracticeRate=1;
            CheckThat(found==7,"friend, pair and rival quips");
            Debug.Log("FESTIVAL_QUIPS_OK no spoilers, single, pair, rival");
        }

        IEnumerator CheckEnding(string shot)
        {
            var end=new WaitForEndOfFrame();
            string before=Wire.Encode(game);
            var awards=collected;
            int keep=feedback;
            bool victory=game.Won;
            CheckThat(CanReadEnding && !endingOpen && options[0].Id=="again","rematch stays default");
            feedback=2;
            Select("ending");
            yield return end;
            CheckThat(endingOpen && CanReadEnding && !options.Exists(c=>c.Id=="again" || c.Id=="regroup" ||
                c.Id=="readSlip" || c.Id=="bingo"),"ending only");
            if(!network) Shot(shot+"-first");
            endingAt=Clock-2;
            yield return end;
            yield return end;
            CheckThat(options[0].Id=="closeEnding" && options.Count==2 && options[1].Id=="photo",
                "exit before the optional picture");
            Shot(shot);
            Select("photo");
            yield return end;
            CheckThat(PrintingPhoto && PrintedName==null && news.width==1600 && news.height==900 &&
                options[0].Id=="newsBack" && PrintCount==0,"souvenir preview never auto-saves");
            Shot(shot+"-photo");
            Select("newsBack");
            yield return end;
            CheckThat(!news && endingOpen && options[0].Id=="closeEnding","same comic after preview");
            Select("closeEnding");
            yield return end;
            if(!network) {
                feedback=0;
                Select("ending");
                yield return end;
                Shot(shot+"-still");
                Select("closeEnding");
                yield return end;
            }
            feedback=keep;
            CheckThat(!endingOpen && CanReadEnding && options[0].Id=="again" && game.Won==victory &&
                collected==awards && Wire.Encode(game)==before,"private ending never changes match data");
            Debug.Log("FESTIVAL_ENDING_OK "+(victory?"turnstile":"refund")+" network="+network);
        }

        IEnumerator CheckPassStamps()
        {
            int fresh=0,older=0,mine=0,turns=0,smallest=99;
            int stops=0,stopFont=99;
            var end=new WaitForEndOfFrame();
            for(uint seed=1;seed<=32 && (fresh&older&mine)!=63;seed++) {
                Practice(seed);
                PracticeRate=0;
                displayAt=Clock+60;
                while(game.Phase!=Phase.Result) {
                    local.Tick();
                    if(game.Phase!=Phase.Draw || game.Age!=35) continue;
                    yield return end;
                    CheckThat(RoundStart.Valid(game),"real stamps from the draw");
                    var labels=GetComponentsInChildren<UnityEngine.UI.Text>();
                    int shown=0;
                    foreach(var label in labels) {
                        if(!label.enabled || -label.rectTransform.anchoredPosition.y>92) continue;
                        int street=Array.IndexOf(Roster.Streets,label.text);
                        int number=Array.IndexOf(DuoArt.StopNumbers,label.text);
                        if(street<0 && number<0) continue;
                        int index=Math.Max(street,number);
                        int size=label.cachedTextGenerator.fontSizeUsedForBestFit;
                        float x=label.rectTransform.anchoredPosition.x-DuoArt.Pitch*index;
                        CheckThat(label.cachedTextGenerator.lineCount==1 && size>=22 &&
                            (street>=0?x>=183 && x<=196:x>=91 && x<=103),"ride pass stop "+label.text);
                        shown|=1<<(street>=0?street:number+3);
                        stopFont=Math.Min(size,stopFont);
                    }
                    CheckThat(shown==63,"all three ride numbers and destinations");
                    stops|=1<<game.Stage;
                    float w=Mathf.Min(357,1400f/game.Count);
                    for(int i=0;i<game.Count;i++) {
                        float x=800-(w+16)*game.Count/2+i*(w+16);
                        for(int j=0;j<=game.Stage+1;j++) {
                            int id=game.Starts[Mathf.Min(game.Stage,j)].Stamps[i];
                            bool previous=j<game.Stage;
                            bool help=j>game.Stage;
                            string expected=help?Roster.EffectsFor(game.Rule)[id]:Roster.Seals[id];
                            bool found=false;
                            foreach(var t in labels) {
                                if(!t.enabled || t.text!=expected) continue;
                                var pos=t.rectTransform.anchoredPosition;
                                if(pos.x<x || pos.x>x+w || -pos.y<603 || -pos.y>734) continue;
                                int size=t.cachedTextGenerator.fontSizeUsedForBestFit;
                                CheckThat(t.cachedTextGenerator.lineCount==1 && size>=(previous?17:help?18:28),
                                    "stamp readability "+id+" previous="+previous+" size="+size);
                                CheckThat(previous==(-pos.y>=690),"separate acquired and newest stamps");
                                smallest=Mathf.Min(smallest,size);
                                found=true;
                                break;
                            }
                            CheckThat(found,"stamp or effect at player "+i+" entry "+j);
                            if(previous) older|=1<<id;
                            else fresh|=1<<id;
                        }
                    }
                    string list="";
                    for(int j=0;j<=game.Stage;j++) {
                        int id=game.Starts[j].Stamps[me];
                        mine|=1<<id;
                        list+=(j==0?"":"   /   ")+Roster.Seals[id];
                    }
                    CheckThat(list==HeldSeals(),"my combat strip follows the same order");
                    if(game.Stage==2 && older!=63) Shot("pass-"+seed);
                    turns++;
                }
            }
            PracticeRate=1;
            CheckThat((fresh&older&mine)==63,"every stamp appears as new, old and on my strip");
            CheckThat(stops==7,"all three stops checked");
            Debug.Log("FESTIVAL_PASSES_OK stamps=6 draws="+turns+" fontMin="+smallest+" stops=3 stopFont="+stopFont);
        }

        void CheckParkProps()
        {
            var left=new Vector2(480,424);
            var right=new Vector2(1120,470);
            float bend=CordBend(left,right,318);
            CheckThat(bend==CordBend(right,left,318) && (left.y+right.y+bend)*.5f>=OpponentY+64,
                "crest on the arc clears the plush for both seat orders");
            CheckThat(CordBend(left,left,318)==0 && CordBend(left,right,318)<=(right-left).magnitude*.55f,
                "cord length stays local");
            using(var mesh=new UnityEngine.UI.VertexHelper()) {
                var bounds=new Rect(-80,-80,160,160);
                var strip=new Rect(0,0,DuoArt.PassWidth,DuoArt.PassHeight);
                for(int s=0;s<3;s++) for(int k=0;k<=6;k++) {
                    mesh.Clear();
                    new DuoArt(mesh,strip,255,strip.width,strip.height).Pass(s,k/6f);
                    int punched=0;
                    for(int j=0;j<mesh.currentVertCount;j++) {
                        var v=UIVertex.simpleVert;
                        mesh.PopulateUIVertex(ref v,j);
                        CheckThat(Mathf.Abs(v.position.x)<=strip.width*.5f &&
                            Mathf.Abs(v.position.y)<=strip.height*.5f,"inside the pass");
                        if(v.color.r==255 && v.color.g==246 && v.color.b==223) {
                            int slot=1+Mathf.RoundToInt(v.position.x/DuoArt.Pitch);
                            punched|=1<<slot;
                        }
                    }
                    int count=Math.Max(0,s-(k==0?1:0));
                    CheckThat(punched==(1<<count)-1,"only punch stops already visited");
                }
                CheckThat(ParkProp.Count-ParkProp.Mirror==Roster.Seals.Length,"one impression per seal");
                for(int i=0;i<(int)ParkProp.Count;i++) {
                    mesh.Clear();
                    new DuoArt(mesh,bounds,183).Draw(i);
                    CheckThat(mesh.currentVertCount>15 && mesh.currentVertCount<1500 && mesh.currentIndexCount%3==0,
                        "park prop size "+i);
                    var vertex=UIVertex.simpleVert;
                    for(int j=0;j<mesh.currentVertCount;j++) {
                        mesh.PopulateUIVertex(ref vertex,j);
                        if(Mathf.Abs(vertex.position.x)>80 || Mathf.Abs(vertex.position.y)>80 || vertex.color.a!=183)
                            CheckThat(false,"park prop vertex or fade "+i+" at "+vertex.position);
                    }
                }
            }
        }

        IEnumerator CheckDuos()
        {
            var end=new WaitForEndOfFrame();
            int was=feedback;
            PracticeRate=0;
            feedback=2;
            bool quiet=silent;
            silent=false;
            int all=(1<<Duo.Count)-1,ready=0,hurt=0,healed=0,rivals=0,blunders=0;
            for(uint seed=1;seed<=90 && (ready&hurt&healed)!=all;seed++) {
                Practice(seed);
                displayAt=Clock+60;
                while(game.Phase!=Phase.Result) {
                    local.Tick();
                    if(game.Phase!=Phase.Fight) continue;
                    if(game.Partner>=0 && game.TargetAt-game.PhaseTicks==12) {
                        int upcoming=DuoId(game.Actor,game.Partner);
                        CheckThat((uint)upcoming<Duo.Count && upcoming==DuoId(game.Partner,game.Actor),"two costumes");
                        if((ready&(1<<upcoming))!=0) continue;
                        ready|=1<<upcoming;
                        var waiting=Wire.Encode(game);
                        int sent=voice;
                        yield return end;
                        yield return end;
                        // A jump from Draw may play the round cue on the same frame.
                        CheckThat(Heard(sent,DuetCall+upcoming)==1 && lastCall==game.Roll,"one correct cue on repeated frames "+upcoming);
                        Shot("duo-"+upcoming+"-ready");
                        CheckThat(Wire.Encode(game)==waiting,"cord and call do not change a draw");
                    }
                    var hit=game.Latest;
                    if(hit==null || hit.Partner<0 || game.Now!=hit.At+5) continue;
                    int id=DuoId(hit.From,hit.Partner),bit=1<<id;
                    bool damage=hit.Delta<0;
                    if(!damage && hit.Delta==0) continue;
                    bool rival=hit.To<0;
                    if(damage && rival) rivals|=bit;
                    if(hit.Blunder) blunders|=bit;
                    if(((damage?hurt:healed)&bit)!=0) continue;
                    if(damage) hurt|=bit;
                    else healed|=bit;
                    var after=Wire.Encode(game);
                    yield return end;
                    CheckThat(CauseAt(game.Hits.Count-1).Contains(Duo.Name(id)) &&
                        new HitBeat(game,Present).Landed,"pair name at contact");
                    Shot("duo-"+id+(damage?"-hit":"-heal"));
                    if(id==Duo.PopBeat && damage) {
                        feedback=0;
                        yield return end;
                        Shot("duo-quiet");
                        feedback=2;
                    }
                    CheckThat(Wire.Encode(game)==after,"effect is presentation only");
                }
            }
            CheckThat((ready&hurt&healed)==all && rivals!=0 && blunders!=0,
                "all duet marks with attacks and healing "+ready+"/"+hurt+"/"+healed);
            silent=quiet;
            Debug.Log("FESTIVAL_DUOS_OK pairs="+Duo.Count+" instrument pair, windup, strike, recovery, reduced motion");
            PracticeRate=1;
            feedback=was;
        }

        // Run natural examples with both drum strikes, a pouch, a payback and
        // the tiger's transfer. No future answer is passed into the label.
        IEnumerator CheckChainNotes()
        {
            var end=new WaitForEndOfFrame();
            var seen=new System.Collections.Generic.HashSet<string>();
            PracticeRate=0;
            bool filmShown=false,historyShown=false;
            foreach(uint seed in new uint[]{1,2,3,5,7,8,39,70}) {
                Practice(seed);
                displayAt=Clock+60;
                while(game.Phase!=Phase.Result) {
                    local.Tick();
                    var hit=game.Latest;
                    if(game.Phase!=Phase.Fight || hit==null || hit.Order!=2 || game.Now!=hit.At+4) continue;
                    int last=game.Hits.Count-1;
                    int extra=game.Hits[last-1].Cause;
                    if(!Technique.IsExtra(extra) && hit.Cue!=SealCue.Twin) continue;
                    int mask=ChainNotes.Sources(game.Hits,last);
                    string id=hit.Cue==SealCue.Twin?"twin":extra+"-"+mask;
                    if(!seen.Add(id)) continue;
                    var before=new HitBeat(game,hit.At+1);
                    CheckThat(before.VisibleCount==last && VisibleChainEnd(before,hit.At+1)==last-1,
                        "withhold the third destination");
                    var text=ChainNotes.Explain(hit,mask);
                    CheckThat(text!=null && CauseAt(last)==text && object.ReferenceEquals(CauseAt(last),CauseAt(last)),
                        "stable cause and seal");
                    var original=Wire.Encode(game);
                    yield return end;
                    CheckThat(VisibleChainEnd(new HitBeat(game,game.Now),game.Now)==last,
                        "complete third contact");
                    Shot("reason-"+id);
                    if(mask==3 && !historyShown) {
                        inspecting=true;
                        yield return end;
                        float limit=Clock+8;
                        while(openingWins<0 && Clock<limit) yield return end;
                        CheckThat(ShowingHistory && openingWins>=0 && historyLabels[0].EndsWith(text),
                            "history names both triggers");
                        Shot("reason-history");
                        inspecting=false;
                        historyShown=true;
                    }
                    CheckThat(original==Wire.Encode(game),"read-only cause strip");
                }
                if(filmShown) continue;
                var scenes=new System.Collections.Generic.List<Moment>(game.Moments);
                scenes.AddRange(game.Incidents);
                foreach(var scene in scenes) {
                    if(scene.Hits.Count!=4 || ChainNotes.Sources(scene.Hits,2)!=3) continue;
                    var original=Wire.Encode(scene);
                    StartFilm(scene);
                    SeekFilm(2);
                    yield return end;
                    CheckThat(FilmIndex==2 && ChainNotes.Sources(review.Hits,2)==3,
                        "third contact in a real four-hit film");
                    Shot("reason-film");
                    Select("beat0");
                    yield return end;
                    CheckThat(FilmIndex==0,"first source remains clickable");
                    Select("beat1");
                    yield return end;
                    CheckThat(FilmIndex==1,"second source remains clickable");
                    Select("beat3");
                    yield return end;
                    CheckThat(FilmIndex==3 && Wire.Encode(scene)==original,"fourth contact and immutable replay");
                    CloseFilm();
                    filmShown=true;
                    break;
                }
            }
            CheckThat(seen.Count==11 && filmShown && historyShown,"all chain presentations "+seen.Count);
            Debug.Log("FESTIVAL_CHAIN_OK cases="+seen.Count+" earlier, later, both, forced, read-only film");
            PracticeRate=1;
        }

        IEnumerator CheckReturns()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            bool quiet=silent;
            silent=false;
            int recorded=0,brakes=0;
            foreach(bool rival in new[]{false,true}) {
                Practice(Showcase.ReturnPair(rival));
                displayAt=Clock+60;
                while(game.Stage==0 && game.Phase!=Phase.Result) local.Tick();
                CheckThat(game.Rule==MarketRule.Payback && game.Stage==1,"entered payback semifinal");
                for(int t=0;t<44;t++) local.Tick();
                yield return end;
                float limit=Clock+10;
                while(openingWins<0 && Clock<limit) yield return end;
                CheckOdds();
                var sheet=sheets[1];
                CheckThat(sheet.Returns!=null && sheet.Sample.PaidBoth>0 &&
                    sheet.Sample.PaidBoth<=Math.Min(sheet.Sample.PaidDamage,sheet.Sample.PaidHeal),
                    "effective return estimates");
                if(!rival) {
                    Shot("pay-rules");
                    ToggleDetails();
                    yield return end;
                    CheckThat(detailsOpen,"details open on payback");
                    Shot("pay-odds");
                    ToggleDetails();
                }
                int shown=0;
                while(game.Stage==1 && game.Phase!=Phase.Result) {
                    local.Tick();
                    if(game.Phase!=Phase.Fight || game.Latest==null) continue;
                    var hit=game.Latest;
                    var beat=new HitBeat(game,game.Now);
                    bool wind=game.Cause==Technique.Payback;
                    if(!wind && hit.Cause!=Technique.Payback) continue;
                    int dt=game.Now-hit.At;
                    if(wind && dt<HitBeat.Flight) {
                        CheckThat(VisibleReturns(beat)==shown,"keep stamp until source lands");
                        continue;
                    }
                    if(wind && dt==HitBeat.Flight) {
                        int bit=Technique.PaybackKind(hit);
                        CheckThat(bit!=0 && (shown&bit)==0,"each effective source only once");
                        shown|=bit;
                    }
                    CheckThat(VisibleReturns(beat)==shown,"two public payback stamps");
                    if(wind && game.TargetAt-game.PhaseTicks==1) {
                        int sent=voice;
                        yield return end;
                        yield return end;
                        CheckThat(Heard(sent,BrakeCue)==1,"record cue once before contact");
                        brakes++;
                    }
                    if(!(wind?dt==11:dt==1 || dt==5)) continue;
                    var original=Wire.Encode(game);
                    bool healing=wind?game.Healing:hit.From<0;
                    string stem="pay-"+(rival?"rival-":"team-")+(healing?"heal-":"hit-");
                    if(!wind) {
                        CheckThat((hit.To<0)==rival && beat.Landed==(dt==5),"keep recipient until contact");
                        if(dt==1) CheckThat(beat.Team==(rival?game.Team:game.Team-hit.Delta) &&
                            beat.Enemy==(rival?game.Enemy-hit.Delta:game.Enemy),"no early HP update");
                    }
                    yield return end;
                    if(wind) CheckThat(recordRect.width>0 && !recordRect.Overlaps(numberRect),
                        "the waiting record must leave the original amount visible");
                    Shot(stem+(wind?"ready":dt==1?"flight":"land"));
                    recorded++;
                    CheckThat(original==Wire.Encode(game),"drawing returns must not change match state");
                }
                CheckThat(shown==3 && (game.Stage==1 || game.Repaid==0),"reset on entering final");
            }
            silent=quiet;
            CheckThat(brakes==4 && recorded==12,"two signs, two sides, three times");
            Debug.Log("FESTIVAL_PAYBACK_OK shots="+(recorded+2)+" returnCues="+brakes+" source, hidden HP, odds, both recipients");
            PracticeRate=1;
        }

        IEnumerator CheckOpeningTables()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0;
            foreach(int rule in new[]{MarketRule.First,MarketRule.Knot,MarketRule.Tonic}) {
                uint seed=1;
                while(seed<512 && new Match(seed,0,1,2,3).State.Rule!=rule) seed++;
                CheckThat(seed<512,"find a natural opening");
                Practice(seed);
                displayAt=Clock+30;
                for(int t=0;t<42;t++) local.Tick();
                var before=Wire.Encode(game);
                yield return end;
                float limit=Clock+10;
                while(openingWins<0 && Clock<limit) yield return end;
                CheckOdds();
                CheckThat(before==Wire.Encode(game),"odds preview must not advance the room");
                string name=rule==MarketRule.First?"plain":rule==MarketRule.Knot?"knot":"tonic";
                Shot("ticket-"+name);
                SkipReveal();
                inspecting=true;
                yield return end;
                CheckThat(ShowingHistory && InFight,"history opens at the first exchange");
                CheckOdds();
                if(rule!=MarketRule.First) Shot("history-"+name);
                inspecting=false;
            }
            PracticeRate=1;
            Debug.Log("FESTIVAL_TABLES_OK standard, knot, tonic, live history, rollback");
        }

        IEnumerator CheckCard(string title)
        {
            var end=new WaitForEndOfFrame();
            var before=Wire.Encode(game);
            Select("bingo");
            yield return end;
            int available=0;
            foreach(var spot in game.Bingo) if(spot.At>0) available++;
            CheckThat(bingoOpen && !albumOpen && options.Count==1+available && HasCard &&
                bestBingo>=new BingoView(game.Bingo).Total,"personal best and shared card");
            Shot(title);
            for(int i=0;i<Bingo.Count;i++) {
                var stamp=game.Bingo[i];
                if(stamp.At==0) {
                    CheckThat(!options.Exists(c=>c.Id=="stamp"+i),"empty square has no button");
                    continue;
                }
                Select("stamp"+i);
                yield return end;
                var contact=new HitBeat(review,FilmTick);
                CheckThat(!bingoOpen && filmCell==i && pausedAt>=0 && FilmIndex==markedHit &&
                    contact.Landed && contact.Hit.At==stamp.At && contact.Hit.From==stamp.From &&
                    contact.Hit.To==stamp.To && contact.Hit.Delta==stamp.Delta,"correct bingo witness");
                if(title=="bingo-full" && stamp.Kind==Bingo.Flowers) Shot("bingo-step");
                if(title=="bingo-full" && shelf.Count<ClipShelf.Limit) {
                    Select("storeFilm");
                    CheckThat(shelf[0].Mark==markedHit || shelfNote==WriteMessage(ShelfWrite.Already),"save bingo impact");
                }
                int chosen=markedHit;
                var first=film.Hits[0].At;
                Select("repeat");
                yield return end;
                CheckThat(filmCell==i && markedHit==chosen && film.Hits[0].At==first && pausedAt<0,
                    "repeat this chain instead of the round highlight");
                Select("return");
                yield return end;
                CheckThat(bingoOpen && film==null && filmCell<0 && options.Count==available+1,"back to bingo");
            }
            Debug.Log("FESTIVAL_STAMPS_OK clips="+available);
            Select("closeBingo");
            yield return end;
            CheckThat(!bingoOpen && Wire.Encode(game)==before,"card is read-only");
        }

        IEnumerator CheckFullCard()
        {
            // Run an actual seed through the normal combat code. No hand-written awards.
            var end=new WaitForEndOfFrame();
            Practice(Showcase.FullCard());
            PracticeRate=0;
            bool simultaneous=false,decisive=false;
            while(game.Phase!=Phase.Result && game.Now<8000) {
                local.Tick();
                if(game.Phase==Phase.Draw && game.Age==1) {
                    yield return end;
                    float limit=Clock+6;
                    while(openingWins<0 && Clock<limit) yield return end;
                    CheckOdds();
                }
                if(game.Phase==Phase.Fight && game.Age==0) {
                    inspecting=game.Stage==0;
                    yield return end;
                    if(inspecting) Shot("title-history");
                    inspecting=false;
                }
                if(game.Stage==2 && game.Phase==Phase.Replay && game.Age==4) {
                    yield return end;
                    var contact=new HitBeat(game,Present);
                    CheckThat(contact.Burst && contact.Receipt && !contact.Recap,"live finisher with visible HP change");
                    Shot("decisive");
                    decisive=true;
                }
                if(game.Latest?.At!=game.Now || game.Phase!=Phase.Fight || simultaneous) continue;
                var now=new BingoView(game.Bingo);
                if(now.NewLines<2 || now.LastAt!=game.Now) continue;
                CheckThat(VisibleBingo(game.Now+HitBeat.Flight-.1f).Total==now.Total-now.NewLines &&
                    VisibleBingo(game.Now+HitBeat.Flight).Total==now.Total,"bingo contact cutoff");
                for(int i=0;i<5;i++) local.Tick();
                yield return end;
                CheckThat(lastChime==now.LastAt,"line chime at visible stamp");
                CheckThat(ribbonX==0 || FreeRibbon(ribbonX),"bingo leaves players and numbers visible");
                Shot("bingo-hit");
                inspecting=true;
                yield return end;
                Shot("bingo-live");
                inspecting=false;
                simultaneous=true;
            }
            yield return end;
            CheckThat(simultaneous && decisive && game.Phase==Phase.Result && bestBingo==8,"complete card");
            yield return CheckCard("bingo-full");
            Debug.Log("FESTIVAL_BINGO_OK lines=8 simultaneous=true");
            PracticeRate=1;
        }

        IEnumerator CheckFilm(bool all)
        {
            var end=new WaitForEndOfFrame();
            var baseline=Wire.Encode(game);
            int n=all?game.Moments.Count:1;
            for(int i=0;i<n;i++) {
                Select("film"+i);
                yield return end;
                CheckThat(film!=null && film.Stage==i && screenView==null && game.Phase==Phase.Result,"open review");
                var moment=film;
                float length=FilmLength;
                int j=film.Hits.IndexOf(film.Headline);
                filmStart=Clock-length*(j+.36f)/film.Hits.Count;
                yield return end;
                Shot("film"+i);
                CheckStore();
                Select("hold");
                float still=FilmProgress;
                yield return end;
                yield return end;
                CheckThat(pausedAt>=0 && FilmProgress==still,"pause holds one exact instant");
                if(all && i==0) yield return ProbeNews("news",false);
                for(int k=0;k<film.Hits.Count;k++) {
                    Select("beat"+k);
                    yield return end;
                    var beat=new HitBeat(review,FilmTick);
                    CheckThat(pausedAt>=0 && FilmIndex==k && beat.Landed && beat.Hit.At==film.Hits[k].At &&
                        Mathf.Abs(beat.Age-4)<.01f && lastShot==beat.Hit.At*2+1,"inspect landed strike");
                    if(all && i==2 && k==film.Hits.Count-1) {
                        Shot("film-step");
                        CheckStore();
                        yield return end;
                        Shot("stored");
                    }
                }
                SeekFilm(film.Hits.Count);
                CheckThat(FilmIndex==film.Hits.Count-1,"stay on last hit");
                SeekFilm(-1);
                CheckThat(FilmIndex==0,"stay on first hit");
                float resume=FilmProgress;
                Select("hold");
                yield return end;
                CheckThat(pausedAt<0 && FilmProgress>resume,"resume playback");
                filmStart=Clock-length-.1f;
                yield return end;
                CheckThat(FilmProgress==1 && FilmIndex==film.Hits.Count-1,"end on last hit");
                Select("hold");
                yield return end;
                CheckThat(FilmProgress<1 && pausedAt<0,"restart finished clip");
                Select("repeat");
                yield return end;
                CheckThat(film==moment || film.Headline.At==moment.Headline.At,"same chain");
                Select("return");
                yield return end;
                CheckThat(film==null && baseline==Wire.Encode(game),"review never mutates the actual result");
            }
            Debug.Log("FESTIVAL_FILM_OK count="+n);
        }

        // Test the old real-time queue at 20 game ticks per second. With
        // a background CPU limit a single rendered frame can span both the
        // 350 ms recovery and the 420 ms expiry. Keep the real input code.
        int tapTick=-1;
        void BeginTapTest()
        {
            tapTick=Mathf.CeilToInt(Clock*Frame.Rate);
            PracticeRate=0;
        }

        IEnumerator WaitForTap(bool hold=false)
        {
            var end=new WaitForEndOfFrame();
            var player=game.Players[me];
            int count=player.Inputs;
            int queued=buffered;
            for(int i=1;i<=Frame.MoveTicks+1 && player.Inputs==count;i++) {
                local.Tick();
                tapTick++;
                yield return end;
                if(hold) CombatInput(0,1);
                else ReadFightControls(k=>false,k=>false);
                if(i<Frame.MoveTicks) CheckThat(buffered==queued && player.Inputs==count,"tap pending until recovery");
            }
            CheckThat(player.Inputs==count+1 && player.Verb==queued && buffered==0,
                "apply tap once after recovery "+queued+" count="+player.Inputs+" verb="+player.Verb);
        }

        void EndTapTest()
        {
            tapTick=-1;
            PracticeRate=1;
        }

        IEnumerator CheckTrainer(uint seed)
        {
            var end=new WaitForEndOfFrame();
            Practice(seed);
            yield return end;
            SkipReveal();
            yield return end;
            CheckThat(InFight && coaching && learned==0,"no unprompted lesson credit");
            Shot("coach-start");
            BeginTapTest();
            CombatInput(0,1);
            CombatInput(7,0);
            CheckThat(buffered==7 && game.Players[me].Verb==1,"queued Q after movement");
            yield return end;
            CheckThat((learned&1)==1 && (learned&8)==0 && buffered==7,"observe movement but no queued Q yet");
            yield return WaitForTap();
            yield return end;
            EndTapTest();
            CheckThat((learned&8)!=0,"first confirmed special");
            float deadline=Clock+21;
            Shot("coach-step");
            ToggleCoach();
            CheckThat(!coaching && (learned&9)==9,"hide guide");
            ReadCoach();
            CheckThat(!coaching && (learned&9)==9,"remember dismissed guide");
            ToggleCoach();
            foreach(int gesture in new[]{5,6,8}) {
                while(!TryPlay(gesture)) {
                    CheckThat(Clock<deadline && InFight,"gesture on court");
                    yield return end;
                }
                yield return end;
                CheckThat((learned&(1<<(gesture-4)))!=0,"confirmed lesson out of order");
            }
            SendCheer(4);
            yield return end;
            CheckThat((learned&63)==63,"movement, swing, evade, Q/E, reaction");
            while((learned&128)==0) {
                CheckThat(Clock<deadline && InFight,"actual roll");
                yield return end;
            }
            CheckThat(!string.IsNullOrEmpty(receipt),"observed contact");
            Shot("coach-draw");
            inspecting=true;
            yield return end;
            CheckThat((learned&64)==0,"no credit for an instant tab");
            yield return new WaitForSecondsRealtime(.39f);
            yield return end;
            inspecting=false;
            yield return end;
            CheckThat(coaching && learned==Finished,"all eight cues");
            Shot("coach-finish");
            yield return new WaitForSecondsRealtime(2.9f);
            yield return end;
            CheckThat(!coaching,"guide closes on completion");
            ReadCoach();
            CheckThat(!coaching && learned==Finished,"completed tutorial stays closed");
            ToggleCoach();
            CheckThat(coaching && learned==0,"can replay guide");
            ToggleCoach();
            Debug.Log("FESTIVAL_COACH_OK 8 steps | buffered input, live receipt, hold, restart");
        }

        IEnumerator CheckConnectionEdits()
        {
            var end=new WaitForEndOfFrame();
            if(page!=Page.Home) ExitRoom();
            string original=address,name=nickname;
            try {
                foreach(bool online in new[]{true,false}) {
                    RoomBrowser(online); yield return end;
                    foreach(bool host in new[]{false,true}) {
                        creating=host;
                        Go(Page.Lost); yield return end;
                        Activate("retry"); yield return end;
                        CheckThat(page==Page.Connect && options[focus].Id==(host?"open":"join") && link==null,
                            "retry keeps role");
                    }
                }
                address=Wire.Local;
                code="ABCD23"; edit="code";
                PasteLan("broken#wrong");
                CheckThat(edit=="" && code=="ABCD23" && options[focus].Id=="paste","invalid LAN paste disarms previous code");
                PasteLan("bad://wrong#XWYZ23");
                CheckThat(address==Wire.Local && options[focus].Id=="paste","invalid LAN address");
                PasteLan("192.168.0.13:7777#xyza23");
                CheckThat(code=="XYZA23" && address=="192.168.0.13:7777" && options[focus].Id=="join" && !focusMouse,
                    "valid LAN pastes require join confirmation");
                string Host()=>"192.168.0.7:9900";
                CheckThat(InviteAddress("127.0.0.1:7777",Host)=="192.168.0.7:7777" &&
                    InviteAddress("wss://localhost:2345",Host)=="wss://192.168.0.7:2345" &&
                    InviteAddress(address,Host)==address,"LAN invite retains port and protocol");
                Activate("nick");
                NicknameInput("하","느",false,false,false);
                NicknameInput("","",true,false,false);
                CheckThat(nickname=="하","IME backspace keeps committed syllable");
                NicknameInput("","늘",false,true,false);
                CheckThat(edit=="nick","composition has Enter first");
                NicknameInput("늘\r","",false,true,false);
                CheckThat(edit=="" && nickname=="하늘","commit final syllable on Return");
                Debug.Log("FESTIVAL_CONNECTION_EDITS_OK retry=4 lan=6 ime=3");
            } finally {
                nickname=name; address=original; creating=false; internet=true; ExitRoom();
            }
            yield return end;
        }

        IEnumerator CheckDrawnLevels()
        {
            var end=new WaitForEndOfFrame();
            int[] draws={0,1,2,3,4,5,5};
            int drawn=0;
            int initial=shiftLevel;
            float speed=PracticeRate;
            bool wasExpanded=detailedBattle;
            detailedBattle=fullPreview=false;
            PracticeRate=0;
            try {
                foreach(bool adventure in new[]{false,true}) {
                    drawn=0;
                    probeDifficulty=()=>draws[drawn++];
                    nightMode=adventure;
                    Go(Page.Draft); yield return end;
                    CheckThat(drawn==0 && !options.Exists(c=>c.Id=="shift0"),"draft has no manual level");
                    for(int i=0;i<draws.Length;i++) {
                        Activate(i==0?"start":"again");
                        yield return end;
                        CheckThat(game.Turn.Level==draws[i] && drawn==i+1 && OnNight==adventure,"one roll per new game");
                        yield return end;
                        CheckThat(game.Turn.Level==draws[i] && drawn==i+1,"stable on paint");
                        if(i==4) Shot(adventure?"adventure-draw":"quick-draw");
                    }
                    Practice(331);
                    CheckThat(drawn==draws.Length && game.Turn.Level==5,"fixed replay retains roll");
                    game=null; local=null; Go(Page.Home); yield return end;
                }
                probeDifficulty=null;
                int seen=0;
                for(int i=0;i<384;i++) {
                    int value=DrawDifficulty();
                    CheckThat(Shift.Valid(value),"random level in range");
                    seen|=1<<value;
                }
                CheckThat(seen==(1<<Shift.Count)-1,"six levels available");
                Debug.Log("FESTIVAL_DRAWN_LEVELS_OK modes=2 draws=14 repeat=2 samples=384");
            } finally {
                probeDifficulty=null;
                PracticeRate=speed;
                detailedBattle=fullPreview=wasExpanded;
                shiftLevel=initial;
            }
        }

        IEnumerator Check()
        {
            var end=new WaitForEndOfFrame();
            // Unity can run startup coroutines before the first Update while showing its splash.
            while(!UnityEngine.Rendering.SplashScreen.isFinished || options.Count==0) yield return null;
            yield return null;
            yield return end;
            CheckThat(page==Page.Home && Screen.width>=800 && Screen.height>=450,"home");
            if(kind=="turns") {
                if(Input.Walk) yield return Walkthrough();
                else if(Arg("search")=="yes") yield return CheckCinemaSearch();
                else if(Arg("actions")=="yes") yield return CheckActions();
                else if(Arg("reveals")=="yes") yield return CheckDelayedTickets();
                else if(Arg("duets")=="yes") yield return CheckDuets(false);
                else if(Arg("sparks")=="yes") yield return CheckSparks(false);
                else if(Arg("simple")=="yes") yield return CheckSimpleBattle();
                else if(Arg("brief")=="yes") yield return CheckBriefing();
                else if(Arg("tutorial")=="yes") yield return CheckTutorial();
                else if(Arg("endcard")=="yes") yield return CheckResultTicket();
                else if(Arg("entrance")=="yes") {
                    yield return CheckEntrance();
                    yield return CheckConnectionEdits();
                    yield return CheckDrawnLevels();
                }
                else if(Arg("bands")=="yes") yield return CheckBands();
                else if(Arg("waiver")=="yes") yield return CheckWaiver();
                else if(Arg("broadcast")=="yes") yield return CheckBroadcasts();
                else yield return CheckTurns();
            } else if(kind=="night") {
                // These stand-alone film checks advance one tick at a time,
                // just like CheckTurns. A slow rendered frame must not also
                // advance the match while a probe inspects an airborne hit.
                if(Arg("signatures")=="yes" || Arg("tunes")=="yes" || Arg("kicks")=="yes" || Arg("dodges")=="yes" || Arg("charms")=="yes" || Arg("drinks")=="yes" || Arg("rescues")=="yes" || Arg("bonuses")=="yes" || Arg("tandems")=="yes" || Arg("transfers")=="yes" || Arg("ribbons")=="yes" ||
                    Arg("masks")=="yes" || Arg("recipes")=="yes") PracticeRate=0;
                if(Arg("gauges")=="yes") yield return CheckGauges();
                else if(Arg("sight")=="yes") yield return CheckSight();
                else if(Arg("streets")=="yes") yield return CheckStreets();
                else if(Arg("decks")=="yes") yield return CheckDecks();
                else if(Arg("pictures")=="yes") yield return CheckPictures();
                else if(Arg("hands")=="yes") yield return CheckHands();
                else if(Arg("finishes")=="yes") yield return CheckFinishes();
                else if(Arg("highlights")=="yes") yield return CheckHighlights();
                else if(Arg("bonuses")=="yes") yield return CheckBonuses();
                else if(Arg("signatures")=="yes") yield return CheckSignatures();
                else if(Arg("tunes")=="yes") yield return CheckTunes();
                else if(Arg("kicks")=="yes") yield return CheckKicks();
                else if(Arg("dodges")=="yes") yield return CheckDodges();
                else if(Arg("charms")=="yes") yield return CheckCharms();
                else if(Arg("drinks")=="yes") yield return CheckDrinks();
                else if(Arg("rescues")=="yes") yield return CheckRescues();
                else if(Arg("tandems")=="yes") yield return CheckTandems();
                else if(Arg("transfers")=="yes") yield return CheckTransfers();
                else if(Arg("ribbons")=="yes") yield return CheckRibbons();
                else if(Arg("masks")=="yes") yield return CheckMasks();
                else if(Arg("recipes")=="yes") yield return CheckMenuTrials();
                else if(Arg("parades")=="yes") yield return CheckParadePlay();
                else if(Arg("booths")=="yes") yield return CheckDetours(true);
                else if(Arg("detours")=="yes") yield return CheckDetours();
                else yield return CheckNight();
            } else if(kind=="press") {
                yield return CheckPress();
            } else if(kind=="crowd") {
                yield return CheckCrowd();
            } else if(kind=="sound") {
                yield return RecordSound();
            } else if(kind=="marathon") {
                yield return CheckMarathon();
            } else if(kind=="profile") {
                yield return Arg("turnprofile")=="yes"?ProfileLiveTurns():CheckPerformance();
            } else if(kind=="album") {
                if(!string.IsNullOrEmpty(Arg("previous"))) yield return CheckPreviousOpening(Arg("previous"));
                yield return CheckBindingRestore();
                int expected=int.Parse(File.ReadAllText(Path.Combine(folder,"album.txt")));
                CheckThat(readStory,"crew comic stayed read across launch");
                CheckThat(collected==expected && expected>0 && fresh==0,"album persisted across launch");
                CheckThat(bestBingo==8,"saved bingo record");
                yield return CheckShelfReboot();
                Select("book");
                yield return end;
                Select("album");
                yield return end;
                Shot("loaded");
                for(int i=0;i<Keepsakes.Count;i++) PlayerPrefs.SetInt(AlbumKey(i),i==1?-1:2);
                PlayerPrefs.SetInt(ProfileKey("bingo"),99);
                ReadAlbum();
                CheckThat(collected==0 && bestBingo==0,"ignore malformed album flags and card record");
                PlayerPrefs.DeleteKey(ProfileKey("bingo"));
                for(int i=0;i<Keepsakes.Count;i++) PlayerPrefs.DeleteKey(AlbumKey(i));
                PlayerPrefs.Save();
                Debug.Log("FESTIVAL_ALBUM_OK collected="+Keepsakes.Total(expected));
            } else if(kind=="clip") {
                if(Arg("turnclip")=="yes") yield return RecordTurns();
                else if(Arg("rivalclip")=="yes") yield return RecordRivals();
                else if(Arg("footworkclip")=="yes") yield return RecordFootwork();
                else if(Arg("entryclip")=="yes") yield return RecordEntries();
                else if(Arg("fallclip")=="yes") yield return RecordCrewFalls();
                else if(Arg("impactclip")=="yes") yield return RecordImpacts();
                else if(Arg("duetclip")=="yes") yield return CheckDuets(true);
                else if(Arg("sparkclip")=="yes") yield return CheckSparks(true);
                else if(Arg("comebackclip")=="yes") yield return RecordComeback();
                else if(Arg("crewclip")=="yes") yield return RecordCrew();
                else if(Arg("paceclip")=="yes") yield return RecordPace();
                else if(Arg("reviewclip")=="yes") yield return RecordReview();
                else if(Arg("gestureclip")=="yes") yield return RecordGestures();
                else if(Arg("returnclip")=="yes") yield return RecordGestures(true);
                else if(Arg("splashclip")=="yes") yield return RecordSplash();
                else if(Arg("rulingclip")=="yes") yield return RecordRulings();
                else if(Arg("clauseclip")=="yes") yield return RecordSignals(true);
                else if(Arg("signalclip")=="yes") yield return RecordSignals();
                else if(Arg("stuntclip")=="yes") yield return RecordStunts();
                else if(Arg("goldclip")=="yes") yield return RecordGold();
                else if(Arg("nightclip")=="yes") yield return RecordNight();
                else yield return Arg("combat")=="yes"?RecordCombat():Arg("court")=="yes"?RecordCourt():RecordPreview();
            } else if(kind=="solo") {
                CheckThat(FirstShift && options[focus].Id=="solo","first visit points to solo");
                Shot("home");
                yield return CheckTitleLights();
                yield return CheckLobbyTickets();
                Select("settings");
                yield return end;
                CheckThat(menu && showGuide && !options.Exists(c=>c.Id=="solo"),"guide cannot click through");
                CheckThat(!readStory && coaching && learned==0,"new players see the input guide");
                PlayerPrefs.SetInt(LegacyStoryKey,1);
                ReadCoach();
                CheckThat(!readStory && !coaching && learned==0,"legacy player gets new comic only");
                PlayerPrefs.DeleteKey(LegacyStoryKey);
                PlayerPrefs.SetInt(ParkStoryKey,1);
                ReadCoach();
                CheckThat(!readStory && !coaching && learned==0,"park player gets new comic only");
                PlayerPrefs.SetInt(LessonKey,EnabledFlag|9);
                ReadCoach();
                CheckThat(!readStory && coaching && learned==9,"keep active coach when updating");
                PlayerPrefs.DeleteKey(ParkStoryKey);
                PlayerPrefs.DeleteKey(LessonKey);
                ReadCoach();
                CheckThat(coaching && learned==0,"fresh guide restored");
                Debug.Log("FESTIVAL_OPENING_OK new, returning and partially learned");
                Select("coach");
                yield return end;
                CheckThat(!coaching,"settings toggle");
                if(silent) { Select("mute"); yield return end; }
                for(int i=0;i<10;i++) {
                    AdjustAudio("musicDown");
                    AdjustAudio("effectsDown");
                }
                yield return end;
                CheckThat(musicLevel==0 && effectsLevel==0 && tune.volume==0 && EffectVolume==0 &&
                    Array.TrueForAll(cues,s=>s.volume==0) && Array.TrueForAll(parts,s=>s.volume==0),"both audio floors");
                CheckThat(Slider(0)==0 && Slider(5)==.25f && Slider(10)==1 &&
                    CloseScore(false,25,100,100,100) && CloseScore(true,34,100,100,100) &&
                    !CloseScore(false,34,100,100,100) && !CloseScore(true,80,100,36,100) &&
                    CloseScore(false,75,100,5,20),"gain curve and tension thresholds");
                foreach(var part in parts) {
                    CheckThat(part.loop && part.clip.samples==tune.clip.samples && part.clip.frequency==Hz &&
                        part.isPlaying,"synchronized looping part");
                }
                for(int i=0;i<7;i++) { Select("effectsUp"); yield return end; }
                CheckThat(tune.volume==0 && EffectVolume>0,"independent effects");
                for(int i=0;i<4;i++) { Select("musicUp"); yield return end; }
                CheckThat(tune.volume>0 && Mathf.Abs(EffectVolume-EffectsGain*.49f)<.001f,"independent music");
                Shot("settings");
                Select("mute");
                yield return end;
                CheckThat(silent && tune.volume==0 && EffectVolume==0 && musicLevel==4 && effectsLevel==7 &&
                    Array.TrueForAll(cues,s=>s.volume==0) && Array.TrueForAll(parts,s=>s.volume==0),"temporary mute");
                Select("mute");
                yield return end;
                for(int i=0;i<10;i++) {
                    AdjustAudio("musicUp");
                    AdjustAudio("effectsUp");
                }
                CheckThat(!silent && PlayerPrefs.GetInt("festival.effects")==10 && PlayerPrefs.GetInt("festival.music")==10,"audio ceilings");
                Debug.Log("FESTIVAL_MIX_OK timing, thresholds, gain, mute");
                Select("pause");
                yield return end;
                Select("pause");
                yield return end;
                CheckThat(menu && !showGuide && options.Exists(c=>c.Id=="quit"),"home exit confirmation");
                Select("pause");
                yield return end;
                Select("book");
                yield return end;
                Shot("book");
                Select("shelf");
                yield return end;
                CheckThat(page==Page.Shelf && shelf.Writable && shelf.Count==0,"empty local shelf");
                Shot("shelf-empty");
                Select("leaveShelf");
                yield return end;
                CheckThat(page==Page.Book,"shelf returns to book");
                Select("album");
                yield return end;
                CheckThat(albumOpen && collected==0 && fresh==0,"empty album isolated from other profiles");
                Shot("blank");
                Select("closeAlbum");
                yield return end;
                Select("origin");
                yield return end;
                CheckThat(page==Page.Opening && !candyChime,"book opens fresh comic");
                Shot("opening-first");
                Select("continue");
                yield return end;
                CheckThat(page==Page.Book && book==0,"early exit returns to book");
                readStory=false;
                for(int i=0;i<4;i++) {
                    CheckThat(book==i && !market,"crew page order "+i);
                    if(i!=0) Shot("book"+i);
                    Select("bookNext");
                    yield return end;
                }
                CheckThat(book==0,"book wrap");
                Select("market");
                yield return end;
                for(int i=0;i<4;i++) {
                    if(i==2 || i==3) Shot("market"+i);
                    Select("bookNext");
                    yield return end;
                }
                CheckThat(market && book==0,"market wrap");
                Select("back");
                yield return end;
                Select("solo");
                yield return end;
                CheckThat(page==Page.Opening,"opening");
                yield return new WaitForSecondsRealtime(EnrollAt+.13f);
                yield return end;
                CheckThat(candyChime,"candy chime");
                Shot("opening-gong");
                yield return new WaitForSecondsRealtime(ConditionAt-EnrollAt);
                yield return end;
                Shot("opening");
                Select("continue");
                yield return end;
                CheckThat(page==Page.Draft,"continue to draft");
                ReadCoach();
                CheckThat(!coaching,"opening respects an explicitly disabled coach");
                PlayerPrefs.DeleteKey(LessonKey);
                readStory=false;
                ReadCoach();
                CheckThat(coaching,"new profile before comic");
                Select("origin"); yield return end;
                Select("continue"); yield return end;
                ReadCoach();
                CheckThat(coaching && learned==0,"watching the comic cannot suppress the first lesson");
                ToggleCoach();
                Select("origin");
                yield return end;
                CheckThat(page==Page.Opening && !candyChime,"replay resets comic");
                Select("continue");
                yield return end;
                CheckThat(page==Page.Draft && readStory && PlayerPrefs.GetInt(CrewStoryKey,0)==1,"replay returns to draft");
                CheckThat(CardPose(0,2)==4 && CardPose(.14f,2)==5 && CardPose(.3f,2)==2 &&
                    CardPose(0,1)==2 && CardPose(.18f,0)==2,"crew preview timing and reduced effects");
                int savedFeedback=feedback;
                feedback=2;
                for(int i=0;i<4;i++) {
                    Select("hero"+i);
                    yield return end;
                    CheckThat(selected==i && PoseFrame.HasPoses(Roster.Art[i]),"crew selection "+i);
                    if(i==2) {
                        Shot("draft-windup");
                        pickedAt=Clock-.14f;
                        yield return end;
                        Shot("draft-finish");
                    }
                    pickedAt=-1;
                    yield return end;
                    if(i!=0) Shot("draft"+i);
                }
                feedback=savedFeedback;
                Select("hero0");
                pickedAt=-1;
                yield return end;
                Shot("draft");
                Debug.Log("FESTIVAL_CREW_OK picks=4 preview, reduced effects and book");
                Select("coach");
                yield return end;
                yield return CheckTrainer(1);
                Activate("redraft");
                yield return end;
                Confirm("hero"+selected);
                yield return end;
                CheckThat(game.Phase==Phase.Draw && game.Count==4,"practice");
                Select("pause");
                int freeze=LiveTick;
                float still=Present;
                yield return new WaitForSecondsRealtime(.23f);
                yield return end;
                CheckThat(menu && freeze==LiveTick && still==Present,"pause");
                Shot("pause");
                SkipReveal();
                CheckThat(game.Phase==Phase.Draw && LiveTick==freeze && !CanSkip,"cannot skip while paused");
                int original=feedback;
                for(int i=1;i<=3;i++) {
                    Activate("feedback");
                    yield return end;
                    CheckThat(feedback==(original+6-i)%3 && freeze==LiveTick,"shake and flash setting");
                    if(feedback==0) Shot("reduced");
                }
                Select("pause");
                uint win=FindSeed(true),loss=FindSeed(false);
                CheckThat(win!=0 && loss!=0,"catalog");
                Debug.Log("FESTIVAL_MATCHES "+win+" / "+loss);
                // Hold movement, tap a special and then attack within the same cooldown.
                Practice(win);
                yield return end;
                Select("readMore");
                yield return end;
                int studied=LiveTick;
                float studyUntil=Clock+8;
                while(openingWins<0 && Clock<studyUntil) yield return end;
                CheckOdds();
                yield return new WaitForSecondsRealtime(.32f);
                yield return end;
                CheckThat(studyOdds && studied==LiveTick && game.Age>=Reading.Settled && CanSkip,"study full cards");
                Shot("study");
                Select("oddsMore");
                yield return end;
                CheckThat(detailsOpen && studyOdds && LiveTick==studied && CanSkip,"details in held draw");
                Shot("odds-detail");
                Select("oddsMore");
                yield return end;
                CheckThat(!detailsOpen && studyOdds && LiveTick==studied,"back to stamps");
                Select("pause");
                yield return end;
                CheckThat(studyOdds && !CanRead && LiveTick==studied,"hold through settings");
                Select("pause");
                yield return end;
                Select("readMore");
                yield return new WaitForSecondsRealtime(.14f);
                yield return end;
                CheckThat(!studyOdds && LiveTick>studied,"resume draw countdown");
                Select("oddsMore");
                yield return end;
                int autoReadAt=LiveTick;
                yield return new WaitForSecondsRealtime(.18f);
                yield return end;
                CheckThat(detailsOpen && studyOdds && LiveTick==autoReadAt,"opening detail holds the solo draw");
                Select("skip");
                CheckThat(!studyOdds,"start from held draw");
                Debug.Log("FESTIVAL_READING_OK hold, guide, resume, start");
                var ordinary=new Match(win,0,1,2,3);
                while(ordinary.State.Phase==Phase.Draw) ordinary.Tick();
                CheckThat(Wire.Encode(ordinary.State)==Wire.Encode(game) && !CanSkip && InFight,"identical first fighting tick");
                Debug.Log("FESTIVAL_GUIDE_OK");
                yield return end;
                CheckThat(!detailsOpen && !CanInspect,"automatic close when the fight begins");
                BeginTapTest();
                CombatInput(0,1);
                CombatInput(7,1);
                CombatInput(5,1);
                ReadFightControls(k=>k==keys[2],k=>false);
                var user=game.Players[me];
                CheckThat(buffered==5 && user.Inputs==1 && user.Verb==1,"one pending action");
                yield return WaitForTap(true);
                CheckThat(user.Inputs==2 && user.Verb==5 && buffered==0,"attack before held movement");
                ReadFightControls(k=>k==keys[0],k=>false);
                ReadFightControls(k=>k==keys[3],k=>false);
                CheckThat(buffered==4,"latest movement tap remembered");
                yield return WaitForTap();
                CheckThat(user.Inputs==3 && user.Verb==4 && buffered==0,"one released tap");
                ReadFightControls(k=>k==keys[3] || k==keys[FightKeys.Slam],k=>true);
                CheckThat(buffered==8,"simultaneous movement and special");
                Toggle();
                CheckThat(buffered==0,"menu clears pending tap");
                Toggle();
                CombatInput(7,0);
                CheckThat(buffered==7,"expiry example queued");
                tapTick+=Frame.Rate/2;
                CombatInput(0,0);
                CheckThat(buffered==0 && user.Inputs==3,"discard a tap older than 420 ms");
                EndTapTest();
                Debug.Log("FESTIVAL_BUFFER_OK released, priority, replace, cancel, expiry");
                yield return CheckAttempts();
                yield return CheckLandings();
                yield return CheckStrike(false);
                yield return CheckStrike(true);
                yield return CheckFriends();
                yield return CheckChorus();
                yield return CheckSpecials();
                yield return CheckOpeningTables();
                yield return CheckMarket();
                yield return CheckReturns();
                for(int run=0;run<2;run++) {
                    Practice(run==0?win:loss);
                    PracticeRate=run==0?4f:10f;
                    int intros=0,battles=0,replays=0,lastEstimate=-1;
                    bool flower=false,combo=false,preview=false,history=false,ticket=false,prize=false;
                    float limit=Clock+128;
                    while(game.Phase!=Phase.Result) {
                        yield return end;
                        CheckThat(Clock<=limit && page==Page.Game,"end timeout");
                        int stage=game.Stage;
                        if(game.Phase==Phase.Draw && intros==stage && game.Age>34) {
                            // The accelerated loss can finish its introduction
                            // before the actual background simulation returns.
                            float speed=PracticeRate;
                            PracticeRate=0;
                            float readyBy=Mathf.Min(limit,Clock+10);
                            while(openingWins<0 && Clock<readyBy) yield return end;
                            PracticeRate=speed;
                            CheckThat(openingWins>=0 && oddsStage==stage,"opening simulation "+stage);
                            CheckOdds();
                            lastEstimate=openingWins;
                            intros++;
                            if(run==0) {
                                Debug.Log("FESTIVAL_ODDS_OK stage="+stage+" team="+game.Team+" wins="+openingWins+" odds="+estimate+" title="+titleEstimate);
                                Shot("event"+stage);
                            }
                        }
                        if(game.Phase==Phase.Fight) {
                            CheckThat(intros==stage+1 && lastEstimate==openingWins,"opening estimate persists in fight");
                            TryPlay(1+game.BasicCount%8);
                            var h=game.Latest;
                            int ago=h==null?200:game.Now-h.At;
                            if(run==0 && battles==stage && game.Age>14) {
                                Shot("arena"+stage);
                                battles++;
                            }
                            if(run==0 && !preview && game.Spotlight && game.TargetAt-game.PhaseTicks>12) {
                                Shot("broadcast");
                                preview=true;
                            }
                            if(run==0 && !flower && stage==2 && ago>=2 && ago<9 && h.From==0 && h.To<0 && h.Delta>0) {
                                Shot("peony");
                                flower=true;
                            }
                            if(run==0 && !ticket && game.Double && game.TargetAt-game.PhaseTicks<21 && game.TargetAt-game.PhaseTicks>6) {
                                Shot("ticket");
                                ticket=true;
                            }
                            if(run==0 && !prize && ago>=2 && ago<12 && h.Double) {
                                Shot("double");
                                prize=true;
                            }
                            if(run==0 && !combo && ago>=2 && ago<9 && h.Order>=2) {
                                Shot("combo");
                                combo=true;
                            }
                            if(run==0 && game.Stage==2 && !history && game.Hits.Count>=7 && ago>=2) {
                                inspecting=true;
                                history=true;
                            } else if(inspecting) {
                                CheckOdds();
                                Shot("history");
                                inspecting=false;
                            }
                        }
                        if(game.Phase==Phase.Replay && replays==stage && game.Age>28) {
                            if(run==0) Shot("replay"+stage);
                            replays++;
                        }
                    }
                    CheckThat(game.Won==(run==0) && game.Players[me].Inputs>0,"outcome");
                    if(run==0) CheckThat(game.Players[me].Cheer==0 && Array.TrueForAll(game.Players,p=>p.Inputs>0),"automatic teammates");
                    if(run==0) CheckThat(intros==3 && battles==3 && replays==3 && flower && combo && preview && history && ticket && prize,"missing showcase");
                    yield return end;
                    Shot(run==0?"win":"loss");
                    yield return CheckEnding(run==0?"ending-turnstile":"ending-refund");
                    yield return CheckReceipt(run==0?"receipt":"receipt-loss");
                    for(int i=0;i<=game.Stage;i++) CheckThat(roundForecasts[i]!=null && titleForecasts[i]!=null,"all visited rounds in the results");
                    yield return CheckCard(run==0?"bingo":"bingo-loss");
                    if(run==0) {
                        Select("album");
                        yield return end;
                        CheckThat(albumOpen && collected>0 && collected==fresh && collected==Keepsakes.Earned(game,me),"local player awards");
                        Shot("album");
                        Select("closeAlbum");
                        yield return end;
                        Collect();
                        CheckThat(!albumOpen && fresh==0,"collect each sticker only once");
                        yield return CheckFilm(true);
                        Select("again");
                        yield return end;
                        CheckThat(game.Stage==0 && game.Phase==Phase.Draw && roundForecasts[1]==null &&
                            roundForecasts[2]==null && titleForecasts[1]==null && titleForecasts[2]==null &&
                            new BingoView(game.Bingo).Marked==0,"fresh retry");
                    }
                }
                // A replay fixture reaches its own result. Check the first-match
                // awards above before allowing another game to earn stickers.
                yield return CheckFinishTickets();
                yield return CheckPassStamps();
                yield return CheckBoothLines();
                yield return CheckChainNotes();
                CheckParkProps();
                yield return CheckDuos();
                yield return CheckFullCard();
                yield return CheckFullShelf();
                File.WriteAllText(Path.Combine(folder,"first-clip.json"),Wire.Encode(shelf[0]));
                File.WriteAllText(Path.Combine(folder,"album.txt"),collected.ToString());
                Select("redraft");
                yield return end;
                CheckThat(page==Page.Draft && game==null && local==null,"new hero after a loss");
                Select("back");
                yield return end;
                CheckThat(page==Page.Home,"exit");
                yield return CheckBindings();
            } else {
                int people=int.Parse(Arg("people"));
                bool waitForWindows=int.TryParse(Arg("boot-wait"),out int bootWait) &&
                    bootWait>0 && bootWait<=330 && kind!="latejoin";
                int targetHero=kind=="host"?0:kind=="guest"?2:kind=="guest2"?1:3;
                bool external=Arg("internet")=="yes";
                bool expedition=Arg("night")=="yes";
                if(expedition && kind=="host") {
                    Select("nightHome"); yield return end;
                    Select("nightInvite");
                } else Select("multi");
                yield return end;
                CheckThat(page==Page.Connect && internet && !options.Exists(c=>c.Id=="host"),"code-only default");
                selected=targetHero;
                if(!external) {
                    Select("mode");
                    yield return end;
                    CheckThat(!internet && options.Exists(c=>c.Id=="host"),"manual server still available");
                    address="127.0.0.1:"+int.Parse(Arg("port"));
                }
                if(kind=="host" || kind=="guest") {
                    Select("nick");
                    yield return end;
                    CheckThat(naming,"nickname field focus");
                    EnterNickname(kind=="host"?"떡볶이대장":ProbeGuestName,true);
                    CheckThat(Wire.IsName(nickname),"nickname entered");
                    edit="";
                    yield return end;
                }
                if(kind=="host") {
                    Shot("connect");
                    if(external) {
                        Select("join");
                        CheckThat(page==Page.Connect && link==null,"missing code rejected");
                        yield return CheckInviteEditing();
                    }
                    Select("open");
                } else {
                    string key=File.ReadAllText(Path.Combine(folder,"join.txt"));
                    if(external) {
                        string copied="  "+Wire.ShowInvite(key).ToLowerInvariant()+"  ";
                        if(kind=="guest") {
                            string posterNickname=nickname;
                            int pasteReads=0;
                            Select("back");
                            yield return end;
                            CheckThat(page==Page.Home && !network && TitlePaste(k=>k==KeyCode.V,
                                k=>k==KeyCode.LeftControl,()=>{ pasteReads++; return copied; }),"paste the host invitation on the poster");
                            yield return end;
                            CheckThat(page==Page.Connect && network && internet && !focusMouse &&
                                edit=="" && link==null && room==null && nickname==posterNickname && pasteReads==1,
                                "confirmation before joining, keep the nickname");
                            Debug.Log("FESTIVAL_LIVE_PASTE_OK reads=1 submitted=0");
                        } else {
                            PasteInternet(copied);
                            yield return end;
                        }
                        CheckThat(code==key && options[focus].Id=="join","paste invitation and focus join");
                        Shot("code");
                    } else code=key;
                    if(waitForWindows) yield return WaitForWindows(people,bootWait);
                    Select("join");
                }
                // Time joining, trading, the briefing and reconnect separately.
                float window=external?110:55;
                float started=Clock,until=started+window;
                yield return end;
                if(external && page==Page.Waiting) Shot("waiting");
                while(page!=Page.Lobby) {
                    yield return end;
                    CheckThat(Clock<until && page!=Page.Lost,"lobby "+problem);
                }
                if(external) CheckThat(Wire.IsInvite(code) && invite==Wire.ShowInvite(code) && Hosting==(kind=="host"),"private invitation");
                if(kind=="latejoin") {
                    yield return ReopenedGame(people);
                    ExitRoom();
                    yield return end;
                    FinishProbe();
                    yield break;
                }
                if(kind=="host") {
                    File.WriteAllText(Path.Combine(folder,"join.txt"),code);
                    if(waitForWindows) {
                        yield return WaitForWindows(people,bootWait);
                        started=Clock;
                        until=started+window;
                    }
                }
                while(room.Seats.Length<people) {
                    yield return end;
                    CheckThat(Clock<until && page==Page.Lobby,"partner");
                }
                float gathered=Clock;
                until=gathered+window;
                Shot("lobby");
                if(external && kind=="host") {
                    Select("exit");
                    yield return end;
                    CheckThat(page==Page.Lobby && Clock<closeUntil,"host closure needs a second press");
                    closeUntil=noticeUntil=0;
                }
                if(kind=="host" || kind=="guest") {
                    if(kind=="guest") {
                        while(room.Seats[0].Want!=3) {
                            yield return end;
                            CheckThat(Clock<until && page==Page.Lobby,"wait for trade");
                        }
                        int readyMask=0;
                        foreach(var p in room.Seats) if(p.Ready) readyMask|=1<<p.Hero;
                        string offer=InspectLobby(1,readyMask,out int hintSize);
                        CheckThat(offer.Contains(TradeName(room.Seats[0])) && offer.Contains("1번으로 교환 수락"),
                            "received trade names the requester and hero key");
                        Debug.Log("FESTIVAL_OFFER_OK number=1 font="+hintSize);
                        Shot("offer");
                    }
                    targetHero=kind=="host"?2:0;
                    // Navigation alone must not send a swap request.
                    CheckThat(!StaffKeys(k=>k==KeyCode.RightArrow),"lobby arrows stay local");
                    var chooseKey=(kind=="host"?KeyCode.Keypad1:KeyCode.Alpha1)+targetHero;
                    CheckThat(options.Exists(c=>c.Id=="pick"+targetHero && c.Active) &&
                        StaffKeys(k=>k==chooseKey),"lobby trade key "+chooseKey);
                    while(selected!=targetHero) {
                        yield return end;
                        CheckThat(Clock<until && page==Page.Lobby,"trade page="+page+" expired="+(Clock>=until));
                    }
                    CheckThat(room.Seats[me].Name==nickname && room.Seats[me].Want==0,"kept name");
                    Debug.Log("FESTIVAL_TRADE_KEY kind="+kind+" key="+chooseKey+" hero="+selected);
                    Shot("traded");
                }
                if(expedition) {
                    yield return CheckNightRoom(people,targetHero,external);
                    FinishProbe();
                    yield break;
                }
                int[] forecasts={-1,-1,-1};
                int[] titles={-1,-1,-1};
                var details=new string[3];
                bool late=Arg("late")=="yes";
                string nextFight=Path.Combine(folder,"next-fight.ready");
                void CaptureForecast()
                {
                    if(page!=Page.Game || game==null) return;
                    for(int i=0;i<=game.Stage;i++) {
                        if(stagedWins[i]<0) continue;
                        if(forecasts[i]>=0) {
                            CheckThat(forecasts[i]==stagedWins[i] && titles[i]==stagedTitles[i],
                                "preserve every previously published estimate");
                            continue;
                        }
                        if(i==game.Stage && game.Phase==Phase.Draw) {
                            if(game.Age<Reading.Settled) continue;
                            CheckOdds();
                            if(i==0 || kind=="host") Shot("odds"+i);
                        } else CheckThat(i>0 && roundForecasts[i]!=null && titleForecasts[i]!=null,
                            "only a later round may be restored after the start");
                        forecasts[i]=stagedWins[i];
                        titles[i]=stagedTitles[i];
                        CheckSheet(i);
                        details[i]=string.Join("/",sheets[i].Occurred)+"-"+string.Join("/",sheets[i].Ends);
                        if(sheets[i].Returns!=null) {
                            var f=sheets[i].Sample;
                            details[i]+="-return/"+f.PaidDamage+"/"+f.PaidHeal+"/"+f.PaidBoth;
                            Debug.Log("FESTIVAL_RETURN_ODDS damage="+f.PaidDamage+" heal="+f.PaidHeal+" both="+f.PaidBoth);
                        }
                    }
                }
                yield return SetRoomPace();
                float briefing=Clock;
                until=briefing+window;
                Select("ready");
                bool requested=false,readTogether=false,waitingShown=false;
                while(!InFight) {
                    yield return end;
                    CaptureForecast();
                    CheckThat(!CanSkip && !FirstPreview && !options.Exists(c=>c.Id=="skip"),"no solo fast forward in room");
                    if(CanRead && readTogether && !waitingShown && Readers.Ready(me) && Readers.Count==people-1) {
                        CheckThat(ReadingGuide(Readers)==NameOf(0)+" 확인 중" && ReadingAction(Readers).Contains("준비 취소"),
                            "last reader and undo shown to the other seats, host online="+room.Seats[0].Online);
                        waitingShown=true;
                        if(kind=="guest") Shot("reading-ready");
                    }
                    if(CanRead && kind=="host" && !requested) {
                        Select("readMore");
                        // Start in the shipping layout. Inspect individual ready
                        // markers and the full forecast on the host's ticket.
                        if(ShortPreview) Select("viewDraw");
                        requested=true;
                    }
                    if(CanRead && Readers.Used && !readTogether && forecasts[0]>=0 && game.Age>=Reading.Settled &&
                        (kind!="host" || Readers.Count==people-1 && Readers.Remaining<Reading.Extra-8)) {
                        CheckThat(Readers.Reader==1 && !Readers.Ready(me) && Readers.Remaining>0 &&
                            !options.Exists(c=>c.Id=="readMore" && c.Active),"one shared extension");
                        if(kind=="host") {
                            if(!OnNight) {
                                int readyLabels=0;
                                foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>())
                                    if(label.isActiveAndEnabled && label.text=="준비 완료") readyLabels++;
                                CheckThat(readyLabels==people-1 && !studyOdds && ReadingGuide(Readers).Contains("바로 시작") &&
                                    ReadingAction(Readers).Contains("준비 완료"),"room ready row "+readyLabels);
                                foreach(var option in options)
                                    CheckThat(!option.Bounds.Overlaps(new Rect(40,740,1520,43)),"ready row covered by "+option.Id);
                            }
                            Shot("reading");
                            Select("oddsMore");
                            yield return end;
                            CheckThat(detailsOpen && Readers.Used && !Readers.Ready(me),"shared extra time in details");
                            Shot("odds-detail");
                        }
                        Select("readReady");
                        readTogether=true;
                    }
                    CheckThat(Clock<until && page!=Page.Lost,"start page="+page+" expired="+(Clock>=until)+" "+problem);
                }
                CheckThat(readTogether && !Readers.Used && Readers.Count==0,"unanimous start and clear votes");
                Debug.Log("FESTIVAL_ROOM_TIMES joined="+Mathf.RoundToInt(gathered-started)+
                    " lobby="+Mathf.RoundToInt(briefing-gathered)+" briefing="+Mathf.RoundToInt(Clock-briefing)+
                    " total="+Mathf.RoundToInt(Clock-started));
                until=Clock+window;
                CheckRoomPace();
                yield return CheckLiveSummary();
                Debug.Log("FESTIVAL_READY_OK extension, votes, start, slots="+people);
                CheckThat(game.Count==people && selected==targetHero && forecasts[0]>=0 && !detailsOpen,"seats and forecast");
                CheckThat(HasCard && Bingo.Valid(game),"network bingo card");
                int initialSeat=me;
                coaching=false;
                bool together=Arg("chorus")=="yes";
                if(game.Turn!=null) automatic=true;
                SendCheer(together?3:targetHero+1);
                while(Array.Exists(game.Players,p=>p.Cheer!=(together?3:p.Hero+1))) {
                    yield return end;
                    CheckThat(Clock<until && InFight,"shared reaction");
                }
                if(together) {
                    yield return end;
                    var group=Chorus.Read(game,3,Present);
                    CheckThat(group.Count==people && group.Members==(1<<people)-1 && chimesPlayed==1,
                        "all clients have the same cheering party");
                    Debug.Log("FESTIVAL_CHORUS_OK online="+group.Count+" joined="+group.Started);
                }
                Shot("cheer");
                Debug.Log("FESTIVAL_CHEER_OK "+people);
                while(!ObservedRoomOpening(game)) {
                    CheckThat(Clock<until && InFight,"network move page="+page+" phase="+game?.Phase+
                        " hits="+game?.BasicCount+" step="+game?.Turn?.Step+" expired="+(Clock>=until)+" "+problem);
                    TryPlay(7);
                    yield return end;
                }
                CheckThat(page==Page.Game && Clock<until,"network action before disconnect");
                Debug.Log("FESTIVAL_ROOM_OPEN_OK seats="+game.Count+" phase="+game.Phase+" hits="+game.BasicCount);
                Shot("match");
                until=Clock+(late?190:window);
                if(kind=="guest") {
                    link.Dispose();
                    while(page!=Page.Lost) { yield return end; CheckThat(Clock<until,"disconnect"); }
                    Shot("lost");
                    CheckThat(recovery.Queued && room!=null,"automatic return offered");
                    if(late) {
                        Select("cancelRecovery");
                        yield return end;
                        CheckThat(page==Page.Lost && !recovery.Queued && !recovery.Dialing,"cancel auto retry");
                        Shot("cancelled");
                        Select("resume");
                        RequestExit();
                        yield return end;
                        CheckThat(page==Page.Lost && room!=null && room.Self==initialSeat && !recovery.Queued,
                            "cancel preserves seat for retry");
                        while(!File.Exists(nextFight)) {
                            CheckThat(page==Page.Lost && Clock<until,"remain away through a whole draw");
                            yield return end;
                        }
                        Select("resume");
                    } else {
                        while(page==Page.Lost) {
                            CheckThat(recovery.Queued && Clock<until,"automatic return started");
                            yield return end;
                        }
                        CheckThat(recovery.Attempts==1,"automatic recovery consumed only one dial");
                    }
                    while(page!=Page.Game || openingWins<0 || (game.Phase!=Phase.Result && !InFight)) {
                        yield return end;
                        CaptureForecast();
                        CheckThat(Clock<until && page!=Page.Lost,"resume");
                    }
                    CaptureForecast();
                    CheckThat(me==initialSeat && game.Players[me].Inputs>0 && room.Run==1,"restored seat");
                    CheckOdds();
                    CheckThat(openingWins==forecasts[game.Stage] && titleWins==titles[game.Stage],"preserve opening estimates on reconnect");
                    Shot("recovered");
                    Debug.Log("FESTIVAL_REJOIN_OK auto="+!late+" dial="+recovery.Attempts);
                    if(late) {
                        CheckThat(game.Stage>0 || game.Phase==Phase.Result,"waited through the next draw");
                        Debug.Log("FESTIVAL_LATE_OK stage="+game.Stage+" opening="+openingWins+" titles="+titleWins);
                    }
                    File.WriteAllText(Path.Combine(folder,"returned.txt"),"ok");
                    yield return new WaitForSecondsRealtime(.7f);
                } else {
                    while(!File.Exists(Path.Combine(folder,"returned.txt"))) {
                        CaptureForecast();
                        if(late && kind=="host" && ((game.Stage>0 && InFight) || game.Phase==Phase.Result) &&
                            !File.Exists(nextFight)) File.WriteAllText(nextFight,"ready");
                        yield return end;
                        CheckThat(Clock<until,"wait for resume");
                    }
                    yield return new WaitForSecondsRealtime(.3f);
                    CheckThat(Array.Exists(room.Seats,p=>p.Hero==0 && p.Online && p.Name==ProbeGuestName),"partner did not return");
                }
                string rematch="";
                if(Arg("full")=="yes") {
                    until=Clock+380;
                    bool readHands=false;
                    int checkedAt=-1;
                    while(game.Phase!=Phase.Result) {
                        CheckThat(Clock<until && page==Page.Game,"online result "+problem);
                        CaptureForecast();
                        if(InFight) TryPlay(1+(targetHero+game.BasicCount)%8);
                        if(game.Latest!=null && game.Latest.At!=checkedAt) {
                            CheckCaption(game.Latest);
                            checkedAt=game.Latest.At;
                        }
                        if(InFight && !readHands && game.BasicCount>=6 && HandsVisible(new HitBeat(game,Present))) {
                            Shot("hands");
                            readHands=true;
                        }
                        yield return end;
                    }
                    for(int stage=0;stage<=game.Stage;stage++) {
                        while(stagedWins[stage]<0 && Clock<until) yield return end;
                        CaptureForecast();
                        CheckThat(forecasts[stage]>=0,"missed stage forecast");
                    }
                    // Persist only the final gameplay frame, never the handshake or rejoin ticket.
                    File.WriteAllText(Path.Combine(folder,kind+"-final.json"),Wire.Encode(game));
                    Shot("result");
                    if(ShortResult) {
                        Select("viewResult");
                        yield return end;
                        CheckThat(fullResult,"open the complete room record");
                    }
                    if(game.Turn!=null) yield return CheckFinishReplay("online");
                    yield return CheckEnding("ending");
                    yield return CheckReceipt("receipt");
                    yield return CheckCard("bingo");
                    Select("album");
                    yield return end;
                    CheckThat(albumOpen && collected==Keepsakes.Earned(game,me),"online personal stickers");
                    Select("closeAlbum");
                    yield return end;
                    yield return CheckFilm(false);
                    yield return CheckScreening(people);
                    if(Arg("result-gap")=="yes") yield return CheckResultGap(people);
                    if(Arg("regroup")=="yes") yield return CheckRegroup(people);
                    else {
                        Select("again");
                        until=Clock+15;
                        while(room.Run==1) {
                            yield return end;
                            CheckThat(Clock<until && page==Page.Game,"rematch "+problem);
                        }
                        CheckThat(room.Run==2 && game.Count==people && game.Stage==0 && game.Phase==Phase.Draw &&
                            !Readers.Used && Readers.Count==0,"same-room rematch");
                        CheckThat(HasCard && new BingoView(game.Bingo).Marked==0 && !bingoOpen &&
                            roundForecasts[1]==null && roundForecasts[2]==null && titleForecasts[1]==null &&
                            titleForecasts[2]==null && sheets[1]==null && sheets[2]==null,"empty rematch card and fresh forecasts");
                        yield return new WaitForSecondsRealtime(.6f);
                        while(openingWins<0 && game.Phase==Phase.Draw && Clock<until) yield return end;
                        CheckOdds();
                        CheckThat(game.Phase==Phase.Draw,"rematch forecast before starting");
                    }
                    rematch=" rematch="+openingWins+"/"+titleWins;
                }
                File.WriteAllText(Path.Combine(folder,kind+"-odds.txt"),string.Join(",",forecasts)+" titles="+string.Join(",",titles)+" events="+string.Join(",",details)+rematch);
                if(external) Debug.Log("FESTIVAL_INTERNET_OK "+kind+" "+people);
                ExitRoom();
                yield return end;
            }
            FinishProbe();
        }

        void FinishProbe()
        {
            CheckThat(!failed,"unhandled error");
            RoomImpactReport();
            Debug.Log("FESTIVAL_PROBE_OK "+kind+" "+Screen.width+"x"+Screen.height);
            Application.Quit(0);
        }
#endif
    }
}
