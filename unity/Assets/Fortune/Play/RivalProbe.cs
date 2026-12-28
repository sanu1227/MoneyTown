#if FESTIVAL_PROBE
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        UnityEngine.UI.Text moveAnnounced,moveListed;

        void CheckMoveInk()
        {
            var shapes=new HashSet<int>();
            var v=default(UIVertex);
            int peak=0,draws=0;
            CheckThat(RivalInkData.Count==120 && C.StageMove.Length==RivalInkData.Count,"move tables");
            using(var mesh=new UnityEngine.UI.VertexHelper()) {
                foreach(int size in new[]{31,54,108}) foreach(byte alpha in new byte[]{117,255}) {
                    var art=new DuoArt(mesh,new Rect(0,0,size,size),alpha,64,64);
                    for(int i=0;i<RivalInkData.Count;i++) {
                        mesh.Clear();
                        art.RivalMark(i);
                        int count=mesh.currentVertCount,key=7;
                        CheckThat(mesh.currentIndexCount>0 && count>30 && count<1800,"stamp budget "+i+" "+count);
                        peak=Mathf.Max(peak,count);
                        for(int j=0;j<count;j++) {
                            mesh.PopulateUIVertex(ref v,j);
                            var p=v.position;
                            if(v.color.a!=alpha || !(Mathf.Abs(p.x)<=size*.501f && Mathf.Abs(p.y)<=size*.501f))
                                CheckThat(false,"stamp outside cell "+i+" "+p);
                            if(size==108 && alpha==255) unchecked {
                                key=(key*31+Mathf.RoundToInt(p.x*16))*31+Mathf.RoundToInt(p.y*16);
                                key=key*31+v.color.r*65536+v.color.g*256+v.color.b;
                            }
                        }
                        if(size==108 && alpha==255) CheckThat(shapes.Add(key),"indistinguishable mark "+i);
                        draws++;
                    }
                }
                mesh.Clear();
                var invalid=new DuoArt(mesh,new Rect(0,0,32,32),255,64,64);
                invalid.RivalMark(-1); invalid.RivalMark(RivalInkData.Count);
                CheckThat(mesh.currentVertCount==0,"unassigned sign is empty");
            }
            Debug.Log("FESTIVAL_MOVE_ART_OK shapes="+shapes.Count+" draws="+draws+" vertices="+peak);
        }

        void CheckMoveLabels()
        {
            using(var measure=new TextGenerator()) {
                void Legible(string text,int width,int height,int size)
                {
                    var setup=moveListed.GetGenerationSettings(new Vector2(width,height));
                    setup.fontSize=setup.resizeTextMaxSize=size;
                    CheckThat(measure.Populate(text,setup) && measure.lineCount==1 &&
                        measure.characterCountVisible>=text.Length && measure.fontSizeUsedForBestFit>=17,
                        "stamp text "+text+" size="+measure.fontSizeUsedForBestFit);
                }
                for(int i=0;i<C.StageMove.Length;i++) {
                    Legible(C.StageMove[i],176,29,22);
                    Legible("↳  "+C.StageMove[i],150,33,19);
                    Legible(C.StageHint[i],530,46,22);
                }
            }
        }

        IEnumerator CheckSignatures()
        {
            var end=new WaitForEndOfFrame();
            CheckMoveInk();
            me=2; nightMode=true; automatic=false; showHands=true; network=false; local=null;
            int prefs=feedback;
            var routes=new NightRoutes(1805);
            var sample=new HashSet<string>();
            silent=false; effectsLevel=7; cueCounts=new int[tones.Length];
            CheckThat(RivalImpact.Actors.Length==C.Stage.Length && RivalImpact.Agent(-1)==MaterialHit.None &&
                RivalImpact.Agent(C.Stage.Length)==MaterialHit.None,"material tables");
            int checkedMaterials=0,before=-1;
            const int all=(1<<((int)MaterialHit.Count+1))-1;
            var seen=new HashSet<int>();
            var named=new HashSet<int>();
            int launches=0,tests=0,linked=0;
            var book=turnJournal;
            var required=new[]{"road","boss","wind","flight","strike","launch","boss-hit","ledger","frame"};
            for(int run=0;run<220;run++) {
                uint seed=unchecked((uint)(70881+run*4)*2654435761u);
                var match=Match.ForNight(seed,new[]{0,1,2,3},routes.Next(),31).WithTurns(true,run%6);
                game=match.State;
                Go(Page.Game);
                book.Reset();
                feedback=2;
                bool record=!sample.IsSupersetOf(required) || checkedMaterials!=all;
                int guard=80000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    var n=Trip;
                    var h=game.Latest;
                    if(h!=null && game.Now==h.At) {
                        int id=MoveArt(h);
                        if(h.Cause==Technique.NightSpecial && h.Source==C.Launch+1) {
                            CheckThat(n.Final && id<0 && DamageLabel(h)=="급출발","launch separate from skill");
                            launches++;
                        } else if(h.Cause==Technique.NightSpecial) {
                            var contact=Street?n.Pack.Trail[n.Pack.Trail.Count-1]:default;
                            int stage=n.Boss?n.Enemy:n.UnitArt(contact.Cast);
                            seen.Add(stage);
                            if(h.Source==C.Rival+1 && h.Order==0 && h.From<0 && (!Street || contact.Cast==contact.By)) {
                                CheckThat(stage==id && DamageLabel(h)==C.StageMove[stage],"wrong stamp "+stage);
                                named.Add(stage);
                            } else CheckThat(id<0,"do not rename a trap");
                        } else if(id>=0) {
                            int last=game.Hits.Count-1;
                            var first=game.Hits[last-h.Order];
                            CheckThat(h.Order>0 && first.Root==h.Root && first.Cause==Technique.NightSpecial &&
                                MoveArt(first)==id && h.Source==C.Rival+1 && (n.Boss ||
                                n.Pack.Trail[last].By==n.Pack.Trail[last-h.Order].Cast),"paired strike "+id);
                            linked++;
                        }
                        tests++;
                    }
                    if(!record) { match.NextNightBeat(); continue; }
                    displayAt=Clock+115;
                    book.Observe(game);
                    if(game.Phase==Phase.Draw && n.Round%3==0 && sample.Add(n.Boss?"boss":"road")) {
                        moveListed=null;
                        yield return end;
                        CheckStripLabel(moveListed,C.StageMove[Street?n.UnitArt(streetInfo):n.Enemy]);
                        CheckMoveLabels();
                        Shot(n.Boss?"sign-boss":"sign-road");
                        if(Street) {
                            for(int i=0;i<3;i++) {
                                Select("nightSpeciesNext");
                                yield return end;
                                CheckStripLabel(moveListed,C.StageMove[n.UnitArt(streetInfo)]);
                            }
                        }
                    }
                    if(game.Picking) {
                        if(!sample.Contains("frame") && book.Ready(game)) {
                            for(int i=0;i<book.Count;i++) {
                                int id=MoveArt(book[i]);
                                if(id<0 || DetailMove(book[i])!=C.StageMove[id]) continue;
                                yield return end;
                                Select("turnRecap"); yield return end;
                                Shot("sign-ledger"); sample.Add("ledger");
                                Select(PictureIds[i]); yield return end;
                                CheckThat(book.Selected==i && PhotoMove(book[i])==C.StageMove[id],"same move in replay");
                                Shot("sign-frame"); sample.Add("frame");
                                break;
                            }
                        }
                        for(int i=0;i<4;i++) match.Stamp(i,game.Turn.Id,5+i);
                    } else if(InFight && !game.Between && game.Cause==Technique.NightSpecial &&
                        game.TargetAt-game.PhaseTicks==6) {
                        bool start=n.Final && !n.Launched;
                        string key=start?"launch":"wind";
                        if(!sample.Contains(key)) {
                            moveAnnounced=null;
                            yield return end;
                            if(moveAnnounced!=null) {
                                string line=start?"급출발    ·    자해 확률 "+n.CrashChance+"%":
                                    C.StageMove[n.Boss?n.Enemy:n.UnitArt(n.Pack.Acting)];
                                CheckStripLabel(moveAnnounced,line);
                                Shot("sign-"+key);
                                sample.Add(key);
                            }
                        }
                    }
                    if(InFight && h!=null && MoveArt(h)>=0) {
                        if(game.Now==h.At+1 && h.To>=0 && sample.Add("flight")) {
                            yield return end;
                            CheckThat(headlineShown!=h,"sealed in flight");
                            Shot("sign-flight");
                        }
                        string key=n.Boss?"boss-hit":"strike";
                        if(game.Now==h.At+3 && !sample.Contains(key)) {
                            yield return end;
                            if(headlineShown==h && hitLabels[1]==C.StageMove[MoveArt(h)]) {
                                CheckFaces(h);
                                Shot("sign-"+key);
                                sample.Add(key);
                            }
                        }
                    }
                    if(InFight && h!=null && h.From<0 && h.To>=0 && h.Delta<0 &&
                        (h.Source==0 || h.Source==C.Rival+1 || h.Source==C.Fare+1) &&
                        h.Cause!=Technique.Overtime && game.Now>=h.At+1 && game.Now<=h.At+4) {
                        bool fee=h.Source==C.Fare+1;
                        int by=Street?n.Pack.Trail[n.Pack.Trail.Count-1].By:-1;
                        int actor=Street?(uint)by<n.Units?n.UnitArt(by):-1:n.Enemy;
                        var kind=fee?MaterialHit.Ticket:RivalImpact.Agent(actor);
                        var beat=new HitBeat(game,game.Now);
                        CheckThat(kind!=MaterialHit.None && beat.Hit==h && NightMaterial(beat)==kind &&
                            ImpactInk(beat)==RivalImpact.First+(int)kind && ImpactCue(beat)==FirstMaterialCue+(int)kind,
                            "material identity "+actor+" by="+by+" source="+h.Source+" "+h.Cause);
                        int flag=1<<(fee?(int)MaterialHit.Count:(int)kind);
                        if((checkedMaterials&flag)==0) {
                            string key="material-"+(fee?"fare":kind.ToString().ToLowerInvariant());
                            int since=game.Now-h.At;
                            if(since==1) {
                                before=cueCounts[ImpactCue(beat)];
                                yield return end;
                                CheckThat(!beat.Landed && headlineShown!=h && cueCounts[ImpactCue(beat)]==before,
                                    "material hidden "+key);
                                Shot(key+"-flight");
                            }
                            if(since==2) {
                                yield return end;
                                CheckThat(beat.Landed && cueCounts[ImpactCue(beat)]==before+1,"material contact "+key);
                                CheckThat(stageLights!=null && stageLights.Resolved && ui.FloorLit &&
                                    ui.SparkVertices>260 && ui.SparkVertices<24000,"material stage lights "+key);
                            }
                            if(since==4) {
                                yield return end;
                                // Road, ride and similar events use their own captions.
                                CheckThat((headlineShown==null || headlineShown==h) && visibleTurn.Hit(h.To) &&
                                    cueCounts[ImpactCue(beat)]==before+1,"material single contact "+key+
                                    " audio="+(cueCounts[ImpactCue(beat)]-before)+" hit="+visibleTurn.Hit(h.To));
                                if(headlineShown==h) CheckFaces(h);
                                Shot(key+"-hit");
                                checkedMaterials|=flag;
                            }
                        }
                    }
                    match.Tick();
                }
                CheckThat(guard>0,"signature campaign terminated");
                if(sample.IsSupersetOf(required) && seen.Count==120 && launches>0 && checkedMaterials==all) break;
                if(run%3==1) yield return end;
            }
            yield return CheckToyBreaks();
            yield return CheckPartEffects();
            feedback=prefs;
            cueCounts=null;
            CheckThat(checkedMaterials==all,"material coverage "+checkedMaterials);
            Debug.Log("FESTIVAL_MATERIAL_OK kinds="+(int)MaterialHit.Count+" actors="+C.Stage.Length+" fare=1");
            CheckThat(sample.IsSupersetOf(required) && seen.Count==120 && launches>0 && named.Count>=100 && linked>0,
                "signature coverage "+seen.Count+" named "+named.Count+" "+string.Join(",",sample));
            Debug.Log("FESTIVAL_SIGNATURES_OK unique="+seen.Count+" named="+named.Count+" launches="+launches+
                " contacts="+tests+" scenes="+sample.Count+" linked="+linked);
        }
    }
}
#endif
