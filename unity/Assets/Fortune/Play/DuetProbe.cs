#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Test the outlines without any actor, hue, damage or camera change.
        // Redraw after a seek to catch accidental dependence on a shared pool,
        // a random stream or frame time. Also exercise the unlit fallback.
        void CheckDuetInk()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var p=new Vector2(800,415);
            var feet=p+new Vector2(0,117);
            int maximum=0;
            int Draw(int source,int partner,int verb,float motion,bool luminous,
                bool finish=false,float shift=0,bool miss=false)
            {
                mesh.Clear();
                var ink=new SparkInk(mesh,new Rect(932,298,92,52),luminous);
                ink.Impact(p,Vector2.right,feet,feet+Vector2.right*shift,source,partner,verb,SparkColors.For(source),
                    motion+(finish?2.4f:HitBeat.HeavyHold),motion,1,1,true,finish,miss,false,false);
                int n=mesh.currentVertCount;
                maximum=Mathf.Max(maximum,n);
                CheckThat(n>100 && n<24000 && mesh.currentIndexCount%3==0,"duet topology "+n);
                int shape=7;
                UIVertex vertex=default;
                for(int i=0;i<n;i++) {
                    mesh.PopulateUIVertex(ref vertex,i);
                    var v=vertex.position;
                    if(!(v.sqrMagnitude<64000000 && vertex.uv0.sqrMagnitude<576))
                        CheckThat(false,"non-finite or unbounded spark "+source+"/"+partner+"/"+verb);
                    shape=unchecked(shape*31+Mathf.RoundToInt(v.x));
                    shape=unchecked(shape*31+Mathf.RoundToInt(v.y));
                }
                return shape;
            }
            for(int pass=0;pass<2;pass++) {
                bool lit=pass==1;
                var outlines=new System.Collections.Generic.HashSet<int>();
                void Inspect(int style,int mate,int verb)
                {
                    int opened=Draw(style,mate,verb,2.6f,lit);
                    int held=Draw(style,mate,verb,0,lit);
                    CheckThat(held!=opened && opened==Draw(style,mate,verb,2.6f,lit) && outlines.Add(opened),
                        "distinct, animated and repeatable "+style+"/"+mate+"/"+verb+"/"+lit);
                }
                for(int hero=0;hero<4;hero++) {
                    for(int move=5;move<=8;move++) Inspect(hero,-1,move);
                    for(int mate=hero+1;mate<4;mate++) Inspect(hero,mate,0);
                }
                for(int rival=4;rival<=6;rival++) Inspect(rival,-1,0);
                for(int material=0;material<(int)MaterialHit.Count;material++) Inspect(RivalImpact.First+material,-1,0);
                CheckThat(outlines.Count==33,"crew, duets, quick rivals and night materials");
                // Moving just the predicted landing point must make no
                // difference in mid-air. Rewind through the exact touchdown.
                for(int side=0;side<2;side++) {
                    int Print(float t,float shift) => Draw(1,2,0,HitBeat.ToFloor+t,lit,true,shift,side==1);
                    int first=Print(0,0),spray=Print(1.8f,0);
                    CheckThat(Print(-.01f,0)==Print(-.01f,135) && first!=Print(0,135) &&
                        spray!=first && spray!=Print(1.8f,135) && first==Print(0,0),
                        "landing starts at the feet "+lit+"/"+side);
                }
            }
            Debug.Log("FESTIVAL_SURF_OK win=1 loss=1 fallback=1 early=0 rewind=1");
            Debug.Log("FESTIVAL_DUET_INK_OK shapes=33 lit=1 fallback=1 seek=1 peak="+maximum);
        }

        // Re-deal genuine matches. The reel and the assertions share the same
        // inputs, clocks and render path. No combat outcomes are injected.
        UnityEngine.UI.Text hitShout;

        IEnumerator CheckDuets(bool record)
        {
            const int nightStart=9,finalStart=nightStart+(int)MaterialHit.Count,scenes=finalStart+7;
            const int step=MovieFps/Frame.Rate,frames=(finalStart*30+7*80)*step;
            (string tag,uint seed,int tick,int pair,int to,int delta)[] draws={
                ("solo0",28,136,-1,-1,-4),
                ("solo1",11,136,-1,-1,-4),
                ("solo2",1,136,-1,-1,-4),
                ("solo3",3,136,-1,-1,-4),
                ("boss0",2,484,-1,2,-8),
                ("boss1",5,1274,-1,0,-4),
                ("boss2",4,1983,-1,1,-4),
                ("aid",2,280,-1,2,4),
                ("feed",1,222,-1,-1,4),
                // For street hits the seed field indexes a NightRoutes run.
                ("felt",3,21639,-1,0,-9),
                ("steel",0,1806,-1,3,-8),
                ("water",5,14217,-1,1,-10),
                ("ice",3,13835,-1,0,-9),
                ("electric",4,4925,-1,3,-9),
                ("fire",15,5614,-1,3,-9),
                ("ticket",6,16787,-1,1,-8),
                ("wind",0,23225,-1,2,-8),
                ("end0",17,1499,0,-1,-4),
                ("end1",5,1321,1,-1,-2),
                ("end2",6,2791,2,-1,-3),
                ("end3",14,2333,3,-1,-5),
                ("end4",22,314,4,-1,-4),
                ("end5",83,2947,5,-1,-1),
                ("loss2",8,1487,2,3,-6),
                // Regular and friendly-fire contacts, outside the highlight reel.
                ("duo0",3,720,0,-1,-6),
                ("oops0",4,1407,0,1,-1),
                ("duo1",2,1129,1,-1,-6),
                ("oops1",9,930,1,2,-6),
                ("duo2",2,989,2,-1,-4),
                ("oops2",7,504,2,2,-4),
                ("duo3",3,1881,3,-1,-8),
                ("oops3",2,539,3,0,-4),
                ("duo4",2,788,4,-1,-6),
                ("oops4",2,1593,4,1,-4),
                ("duo5",2,390,5,-1,-2),
                ("oops5",12,492,5,3,-4),
            };
            if(!record) CheckDuetInk();
            var end=new WaitForEndOfFrame();
            int paid=Notes.Shifts;
            int streetMask=0,bossMask=0,helpMask=0,winMask=0,duoMask=0,missMask=0,loss=0,peak=0,frame=0;
            int drives=0,smashes=0,compressed=0,released=0;
            int protectedCrew=0,protectedBoss=0,printed=0;
            using var brush=new UnityEngine.UI.VertexHelper();
            var dots=new System.Collections.Generic.List<UIVertex>();
            PracticeRate=0;
            soloSpeed=shiftLevel=0;
            feedback=2;
            fixedCamera=silent=automatic=network=nightMode=bossTrial=false;
            effectsLevel=10;
            showHands=recordingTurns=true;
            float[] melody=null,rhythm=null;
            if(record) BeginRecording(frames,out melody,out rhythm);
            cueCounts=new int[tones.Length];
            for(int i=0;i<(record?scenes:draws.Length);i++) {
                var sample=draws[i];
                string tag=sample.tag;
                bool solo=i<4,rival=i>=4 && i<7,final=i>=finalStart && i<scenes;
                nightMode=i>=nightStart && i<finalStart;
                selected=me=solo?i:nightMode?sample.to:0;
                Match run=null;
                if(nightMode) {
                    var routes=new NightRoutes(1805);
                    int index=(int)sample.seed;
                    for(int j=0;j<index;j++) routes.Next();
                    uint seed=unchecked((uint)(70881+index*4)*2654435761u);
                    run=Match.ForNight(seed,new[]{0,1,2,3},routes.Next(),31).WithTurns(true,index%6);
                    ClearOdds();
                    local=null;
                    game=run.State;
                    Go(Page.Game);
                } else Practice(sample.seed);
                turnJournal.Reset();
                int faces=0;
                bool seen=false;
                int lead=final?20:solo?17:13;
                int count=(final?80:30)*step;
                for(int f=0;f<count;f++,frame++) {
                    if(record) movieFrame=frame;
                    else if(f%step!=0) continue;
                    int offset=f/step-lead;
                    int tick=sample.tick+offset,limit=nightMode?30000:5000;
                    while(game.Now<tick && --limit>0 && game.Phase!=Phase.Result) {
                        if(nightMode) {
                            if(game.Picking) for(int j=0;j<4;j++) run.Stamp(j,game.Turn.Id,5+j);
                            run.Tick();
                        } else if(!solo) StepPractice(local);
                        else {
                            if(game.Picking) local.Stamp(game.Turn.Id,5+i);
                            local.Tick();
                        }
                    }
                    CheckThat(game.Now==tick && limit>0,"duet timeline "+tag+"/"+tick);
                    turnJournal.Observe(game);
                    displayAt=record?Clock-(f%step)/(float)MovieFps:Clock+90;
                    int answer=FirstDuetAnswer+sample.pair;
                    int heard=sample.pair<0?0:cueCounts[answer];
                    if(!record) { sparkSample=default; hitShout=null; }
                    yield return end;
                    var b=renderBeat;
                    var h=b.Hit;
                    int vertices=ui.SparkVertices;
                    peak=Mathf.Max(peak,vertices);
                    CheckThat(vertices<24000,"ink mesh budget "+tag+"/"+tick+"/"+vertices);
                    if(!record && (offset==0 || offset==1) && b.Damaging && b.Heavy && b.Motion==0) {
                        CheckThat(sparkSample.size>0,"contact star "+tag);
                        int hero=h.To<0?-1:game.Players[h.To].Hero;
                        int hidden=CoveredFeatures(brush,dots,Body(h.To),hero);
                        CheckThat(hidden==0,"covered expression "+tag+"/"+offset+" mask="+hidden);
                        if(hero<0) protectedBoss|=1<<game.Stage;
                        else protectedCrew|=1<<hero;
                        printed++;
                    }
                    if(!record && offset==-1) {
                        for(int seat=0;seat<game.Count;seat++)
                            CheckThat(cast[seat].Drawing!=PoseFrame.Smash && cast[seat].Drawing!=PoseFrame.Crumple,
                                "no early impact cel "+tag);
                        if(solo) {
                            CheckThat(cast[i].Drawing==PoseFrame.Drive,"drive before contact "+tag);
                            drives|=1<<i;
                            Shot("drive-"+tag);
                        }
                    }
                    if(!record && offset==3 && sample.to>=0 && sample.delta<0 && !final) {
                        CheckThat(cast[sample.to].Drawing==3 && b.Motion>0,"release after recoil "+tag);
                        released|=1<<game.Players[sample.to].Hero;
                    }
                    if(stageLights!=null && !b.Landed) {
                        CheckThat(!stageLights.Resolved && stageLights.GestureId==0 &&
                            stageLights.RivalId<0 && stageLights.CrashId<0 && stageLights.DuetId<0,"no result in flight "+tag);
                    }
                    if(sample.pair>=0 && offset>=-1 && offset<=3)
                        CheckThat(cueCounts[answer]==heard+(offset==0 && f%step==0?1:0),
                            "duet answer once on contact "+tag+"/"+tick);
                    if(offset==0 && f%step==0) {
                        if(!record && sample.pair>=0 && h.Delta<0 && !smallAmount) {
                            CheckStripLabel(hitShout,h.To>=0?"오발!":"합!");
                            CheckThat(hitShout.cachedTextGenerator.fontSizeUsedForBestFit>=30,
                                "duet stamp legibility "+tag);
                        }
                        CheckThat(b.Landed && !b.Recap && h.At+HitBeat.Flight==tick &&
                            h.Delta==sample.delta && h.To==sample.to && b.Thrown==final,
                            "original draw "+tag+"/"+tick);
                        CheckThat(ui.FlareReady && ui.FloorLit && numberRect.width>0 && stageLights!=null &&
                            stageLights.Resolved && stageLights.DrawnVertices>200 && stageLights.DuetId==sample.pair,
                            "visible contact "+tag+"/"+vertices);
                        if(nightMode) {
                            int material=i-nightStart;
                            CheckThat(Street && h.From<0 && h.Source==0 && b.Heavy &&
                                stageLights.CrashId==material && NightMaterial(b)==(MaterialHit)material,
                                "street impact "+tag+"/"+tick);
                            streetMask|=1<<material;
                        }
                        if(solo) {
                            CheckThat(stageLights.GestureId==5+i && h.From==i &&
                                cast[i].Drawing==PoseFrame.Smash,"gesture and strike "+tag);
                            smashes|=1<<i;
                        }
                        if(h.To>=0 && b.Damaging) {
                            CheckThat(cast[h.To].Drawing==PoseFrame.Crumple,"hold on contact "+tag);
                            compressed|=1<<game.Players[h.To].Hero;
                        }
                        if(rival) {
                            CheckThat(stageLights.RivalId==i-4 && h.From<0,"rival "+tag);
                            bossMask|=1<<(i-4);
                        }
                        if(h.Delta>0) {
                            CheckThat(stageLights.HealId==(h.To<0?8:7) && stageLights.GestureId==0,
                                "different candy for the two sides "+tag);
                            helpMask|=h.To<0?2:1;
                        }
                        if(sample.pair>=0) {
                            CheckThat(h.Cause==Technique.Duet && h.Partner>=0 &&
                                DuoId(h.From,h.Partner)==sample.pair,"pair identity "+tag);
                            if(final) {
                                if(h.To<0) winMask|=1<<sample.pair;
                                else loss++;
                            } else if(h.To<0) duoMask|=1<<sample.pair;
                            else missMask|=1<<sample.pair;
                        }
                        seen=true;
                        Debug.Log("FESTIVAL_DUET_HIT tag="+tag+" tick="+tick+" frame="+frame+
                            " from="+h.From+" partner="+h.Partner+" to="+h.To+" delta="+h.Delta+" vertices="+vertices);
                    }
                    if(ui.CloseUps>0) {
                        CheckThat(b.Recap && b.Thrown && ui.CutClear(numberRect) &&
                            stageLights!=null && stageLights.DuetId==sample.pair,"clear replay "+tag+"/"+tick);
                        faces=Mathf.Max(faces,ui.CloseUps);
                    }
                    if(record) {
                        Shot("shot"+frame.ToString("D4"));
                        WriteBed(melody,rhythm);
                    } else if(offset==0 || offset==4 || offset==7 || final && (offset==34 || offset==39))
                        Shot("duet-"+tag+"-"+offset);
                    if(!record && offset==1 && (solo || final || tag=="oops0" || tag=="oops4")) Shot("hold-"+tag);
                    if(!record && final && offset==9) Shot("drop-"+tag);
                    if(!record && final && offset==11) Shot("foam-"+tag);
                    if(!record && solo && offset==9) {
                        CheckThat(cast[i].Drawing==PoseFrame.Brace,"catch the weight "+tag);
                        Shot("catch-"+tag);
                    }
                    if(!record && tag=="end3" && offset==4) {
                        int team=game.Team,other=game.Enemy,sound=cueCounts[answer];
                        for(int level=0;level<3;level++) {
                            feedback=level;
                            yield return end;
                            bool full=level==2;
                            CheckThat(game.Now==tick && game.Team==team && game.Enemy==other &&
                                renderBeat.Hit==h && numberRect.width>0 && cueCounts[answer]==sound,
                                "no repeat or new result after effect change "+level);
                            CheckThat(full?stageLights!=null && stageLights.DuetId==sample.pair &&
                                ui.SparkVertices==vertices:stageLights==null && ui.SparkVertices==0,
                                "restore the same duet after low and off "+level);
                            if(!full) Shot("duet-setting-"+level);
                        }
                        Debug.Log("FESTIVAL_DUET_SETTINGS_OK off=1 low=1 full=1 sounds=1");
                    }
                }
                CheckThat(seen && (!final || faces==(sample.to<0?2:1)),"faces "+tag+"/"+faces);
                CheckThat(Notes.Shifts==paid,"reel settled skipped shifts in "+tag);
            }
            cueCounts=null;
            movieFrame=-1;
            CheckThat(streetMask==255 && bossMask==7 && helpMask==3 && winMask==63 && loss==1 && Notes.Shifts==paid,
                "duet coverage "+streetMask+"/"+bossMask+"/"+helpMask+"/"+winMask+"/"+loss);
            if(!record) {
                CheckThat(duoMask==63 && missMask==63,"duet contacts "+duoMask+"/"+missMask);
                CheckThat(drives==15 && smashes==15 && compressed==15 && released==15,
                    "all contact cels "+drives+"/"+smashes+"/"+compressed+"/"+released);
                Debug.Log("FESTIVAL_WEIGHT_OK drive=4 smash=4 crumple=4 release=4 catch=4");
                CheckThat(protectedCrew==15 && protectedBoss==7,"face coverage "+protectedCrew+"/"+protectedBoss);
                Debug.Log("FESTIVAL_HOLD_FACES_OK crew=4 bosses=3 covered=0 prints="+printed);
                Debug.Log("FESTIVAL_DUETS_OK scenes="+draws.Length+" streets=8 bosses=3 heals=2 wins=6 loss=1 hits=6 misses=6 peak="+peak);
                yield break;
            }
            float volume=0;
            foreach(float value in mix) volume=Mathf.Max(volume,Mathf.Abs(value));
            CheckThat(volume>.02f && volume<1 && frame==frames,"duet mix "+frame+"/"+volume);
            SaveMix();
            Debug.Log("FESTIVAL_DUETCLIP_OK frames="+frame+" scenes="+scenes+" peak="+volume.ToString("F4"));
        }
    }
}
#endif
