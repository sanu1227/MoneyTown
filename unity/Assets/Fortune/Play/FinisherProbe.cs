#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        IEnumerator CheckFinishTickets()
        {
            var end=new WaitForEndOfFrame();
            int visited=0,smallest=99,old=feedback;
            feedback=2;
            PracticeRate=0;
            for(uint seed=1;seed<=512 && visited!=15;seed++) {
                var choice=new Match(seed,0,1,2,3);
                while(choice.State.Phase!=Phase.Result) choice.Tick();
                int style=choice.State.Won?3:choice.State.Stage;
                if((visited&(1<<style))!=0) continue;
                Practice(seed);
                while(game.Phase!=Phase.Result) local.Tick();
                yield return end;
                CheckThat(game.Won==choice.State.Won && (prizeTicket!=null)==game.Won &&
                    options[0].Id=="again" && options[0].Active && CanReadEnding,"last ticket only after a win");
                string result=Wire.Encode(game);
                if(game.Won) {
                    awardedAt=Clock-.38f;
                    yield return end;
                    CheckThat(prizeTicket && PrizeTime>0 && PrizeTime<1,"animate only while dispensing");
                    Shot("prize-flight");
                    awardedAt=Clock-2;
                }
                for(int j=0;j<3;j++) {
                    bool shown=options.Exists(c=>c.Id=="film"+j && c.Active);
                    CheckThat(shown==(j<=game.Stage),"only played stages have film buttons");
                }
                while(pendingOdds[0]!=null || pendingOdds[1]!=null || pendingOdds[2]!=null)
                    yield return end;
                yield return end;
                yield return end;
                int missing=0;
                bool hint=false;
                foreach(var label in GetComponentsInChildren<UnityEngine.UI.Text>()) {
                    if(!label.isActiveAndEnabled) continue;
                    int index=System.Array.IndexOf(WaitingLines,label.text);
                    if(index>0) missing|=1<<index;
                    else if(label.text==FilmKeys[game.Stage+1]) hint=true;
                    else continue;
                    smallest=Mathf.Min(smallest,label.cachedTextGenerator.fontSizeUsedForBestFit);
                    CheckThat(smallest>=19 && label.cachedTextGenerator.lineCount==1,"readable stop and key");
                }
                int expected=game.Stage==0?6:game.Stage==1?4:0;
                CheckThat(hint && missing==expected && (!game.Won || PrizeTime==1) && renderedResult==game,
                    "no missed attractions after reaching the final, static score retained");
                Shot(game.Won?"prize-still":"stopped-"+style);
                if(game.Won) {
                    awardedAt=Clock;
                    for(feedback=1;feedback>=0;feedback--) {
                        yield return end;
                        CheckThat(PrizeTime==1 && prizeTicket,"no motion on reduced or muted feedback");
                    }
                    feedback=2;
                    awardedAt=Clock-2;
                    Select("bingo");
                    yield return end;
                    CheckThat(bingoOpen && !prizeTicket,"no retained ticket over a different panel");
                    Select("closeBingo");
                    yield return end;
                    CheckThat(!bingoOpen && prizeTicket,"prize restored after inspecting the card");
                }
                CheckThat(result==Wire.Encode(game),"ticket has no effect on match data");
                visited|=1<<style;
            }
            feedback=old;
            PracticeRate=1;
            CheckThat(visited==15,"all exit points");
            Debug.Log("FESTIVAL_LAST_TICKET_OK endings=4 min="+smallest);
        }

        IEnumerator CheckTitleLights()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var vertex=new UIVertex();
            int peak=0,frames=0;
            for(int i=0;i<8*60;i++) {
                mesh.Clear();
                new PierInk(mesh,default).Poster(i/60f,1);
                if(mesh.currentVertCount>0) frames++;
                peak=Mathf.Max(peak,mesh.currentVertCount);
                for(int j=0;j<mesh.currentVertCount;j++) {
                    mesh.PopulateUIVertex(ref vertex,j);
                    var p=vertex.position;
                    CheckThat((p.x> -300 || p.y>50) && Mathf.Abs(p.x)<=830 && Mathf.Abs(p.y)<490,
                        "no light on the nameplate or menu actions");
                }
            }
            mesh.Clear();
            new PierInk(mesh,default).Poster(0,0);
            CheckThat(mesh.currentVertCount==0 && peak<520 && frames>300,"bounded midway animation");
            int old=feedback;
            var end=new WaitForEndOfFrame();
            feedback=0;
            yield return end;
            Shot("title-off");
            feedback=1;
            yield return end;
            Shot("title-still");
            feedback=2;
            yield return end;
            CheckThat(options[0].Id=="nightHome" && options[1].Id=="solo" && options[2].Id=="multi",
                "expedition and both quick entries stay available while lights animate");
            feedback=old;
            Debug.Log("FESTIVAL_TITLE_OK frames="+frames+" peakVertices="+peak);
        }

        // Test geometry in the logical coordinate system before camera shake.
        // Nothing may cross into the central playable area.
        void CheckPierRails()
        {
            using var paint=new UnityEngine.UI.VertexHelper();
            var sample=new Match(9,0,1,2,3).State;
            sample.Phase=Phase.Fight;
            var hit=new Impact { From=0,Partner=1,To=-1,Delta=-6,At=2,Cause=Technique.Duet };
            sample.Hits.Add(hit);
            int frames=0,peak=0;
            var vertex=new UnityEngine.UIVertex();
            for(int stage=0;stage<3;stage++) for(int level=0;level<3;level++) for(int i=0;i<96;i++) {
                hit.To=i<48?-1:2;
                float tick=3+(i%48)*.25f;
                var cue=new PierCue(stage,level,tick,new HitBeat(sample,tick));
                paint.Clear();
                new PierInk(paint,cue).Draw();
                int count=paint.currentVertCount;
                if(level==0 || !cue.Visible) CheckThat(count==0,"dark marquee");
                if(tick==7 && level>0) CheckThat(count>0,"active marquee");
                for(int j=0;j<count;j++) {
                    paint.PopulateUIVertex(ref vertex,j);
                    var p=vertex.position;
                    CheckThat(Mathf.Abs(p.x)>530 || p.y>185,"clear arena center");
                }
                peak=Mathf.Max(peak,count);
                frames++;
            }
            CheckThat(peak<1200,"bounded rail mesh");
            Debug.Log("FESTIVAL_LIGHTS_OK frames="+frames+" peakVertices="+peak);
        }

        IEnumerator CheckLandings()
        {
            var end=new WaitForEndOfFrame();
            CheckPierRails();
            int old=selected,level=feedback,falls=0,contacts=0;
            bool quiet=silent,friend=false;
            selected=0;
            silent=false;
            PracticeRate=0;
            for(int run=0;run<2;run++) {
                uint seed=FindSeed(run==0);
                Practice(seed);
                displayAt=Clock+90;
                while(game.Phase!=Phase.Result && game.Now<7400) {
                    if(game.Latest!=null && game.Latest.At==game.Now) {
                        CheckCaption(game.Latest);
                        contacts++;
                    }
                    if(game.Phase!=Phase.Replay) { local.Tick(); continue; }
                    int target=game.Latest.To;
                    string label=target<0?game.Stage.ToString():"friend";
                    friend|=target>=0;
                    feedback=2;
                    int start=game.Since;
                    while(game.Now<start+2) local.Tick();
                    yield return end;
                    var contact=Body(target);
                    if(run==0) Shot("lights-start-"+game.Stage);
                    CheckThat(contact.Pose==3 && contact.Lift==0,"contact hold");
                    int hits=voice;
                    while(game.Now<start+7) local.Tick();
                    yield return end;
                    var air=Body(target);
                    CheckThat(voice==hits && air.Lift>20 && air.Pose==3,"silent flight");
                    if(run==0 || target>=0) Shot("air-"+label);
                    if(run==0) {
                        feedback=1;
                        yield return end;
                        Shot("lights-soft-"+game.Stage);
                        feedback=0;
                        yield return end;
                        Shot("lights-off-"+game.Stage);
                        feedback=2;
                    }
                    while(game.Now<start+10) local.Tick();
                    yield return end;
                    CheckThat(voice==hits+1 && lastFall==game.Latest.At*2 &&
                        (Body(target).Ground-floorContact).sqrMagnitude<.01f,"one landing cue");
                    var first=floorContact;
                    local.Tick();
                    yield return end;
                    CheckThat(first==floorContact && Body(target).Lift>0,"bounce over fixed impact");
                    if(run==0 || target>=0) Shot("floor-"+label);
                    feedback=0;
                    yield return end;
                    CheckThat(Body(target).Pose==3 && Body(target).Tint==Board.White &&
                        Body(target).Lift<air.Lift*.1f && voice==hits+1,"reduced landing");
                    if(run==0 && game.Stage==2) Shot("floor-quiet");
                    feedback=2;
                    while(game.Now<start+13) local.Tick();
                    yield return end;
                    CheckThat(voice==hits+1 && Body(target).Lift==0 && Body(target).Pose==3,"settled before recap");
                    while(game.Now<start+Frame.ReplayTicks-1) {
                        local.Tick();
                        yield return end;
                    }
                    CheckThat(lastFall==game.Latest.At*2+1 && Body(target).Lift==0,"one replay landing");
                    falls++;
                    local.Tick();
                }
                var control=new PracticeRound(seed,0);
                while(control.State.Now<game.Now && control.State.Phase!=Phase.Result) control.Tick();
                CheckThat(game.Phase==Phase.Result && game.Won==(run==0) &&
                    Wire.Encode(control.State)==Wire.Encode(game),"presentation preserved finish");
            }
            CheckThat(falls>=4 && friend,"each opponent and a player landed");
            selected=old;
            feedback=level;
            silent=quiet;
            PracticeRate=1;
            Debug.Log("FESTIVAL_LANDINGS_OK falls="+falls+" captions="+contacts);
        }
    }
}
#endif
