#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;
using C=Sillyeok.NightCatalog;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int shownPart=-1,sentPart=-1;

        void CheckPartArt()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var v=new UIVertex();
            var art=new DuoArt(mesh,new Rect(-220,-220,440,440),255,440,440);
            int peak=0,shapes=0,frames=0;
            int[] count=new int[C.Families];
            for(int code=0;code<=NightRecipe.End;code++) {
                int family=PartImpact.Family(code);
                if(code>=C.MachineBase && !NightRecipe.Is(code)) {
                    CheckThat(family<0,"special effect belongs to another action");
                    continue;
                }
                int item=code<C.FormBase?code/C.PerFamily:code<C.MachineBase?
                    (code-C.FormBase)/2%C.Families:NightRecipe.First(code-NightRecipe.Start)/C.PerFamily;
                CheckThat(family==item && (uint)family<C.Families,"wrong part family");
                int partner=PartImpact.Other(code,family);
                CheckThat((code>=C.FormBase && code<C.SuitBase && code%2==1)?
                    partner==C.Partners[family]:partner==family,"part partner mismatch");
                shapes++;
                count[family]++;
                for(int i=0;i<9;i++) {
                    float a=code*.591f+i*1.51f;
                    var axis=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    mesh.Clear();
                    art.ContactArt(PartImpact.First+code,axis,i*.124f,false);
                    CheckThat(mesh.currentVertCount>0 && mesh.currentIndexCount%3==0,"part mesh");
                    peak=Mathf.Max(peak,mesh.currentVertCount);
                    frames++;
                    for(int j=0;j<mesh.currentVertCount;j++) {
                        mesh.PopulateUIVertex(ref v,j);
                        var p=v.position;
                        if(!(Mathf.Abs(p.x)<220 && Mathf.Abs(p.y)<220))
                            CheckThat(false,"part overflow "+code+" "+i+" "+p);
                    }
                }
            }
            foreach(int n in count) CheckThat(n==C.PerFamily+2+2+3,"incomplete family art");
            CheckThat(peak<2000,"part mesh too large "+peak);
            Debug.Log("FESTIVAL_PART_MESH variants="+shapes+" frames="+frames+" peak="+peak);
        }

        IEnumerator CheckPartEffects()
        {
            CheckPartArt();
            var end=new WaitForEndOfFrame();
            var routes=new NightRoutes(2351);
            int families=0,all=(1<<C.Families)-1,kinds=0,count=0,heals=0,shots=0,reduced=0,draws=0;
            int mixed=0,tests=0,specials=0,plain=0,heard=0,locked=0;
            int cue=-1,prior=0;
            for(int run=0;run<20;run++) {
                var m=Match.ForNight((uint)(29834+run*37),new[]{0,1,2,3},routes.Next(),31).WithTurns(true,run%3);
                game=m.State;
                Go(Page.Game);
                turnJournal.Reset();
                displayAt=Clock+600;
                int at=-1,code=-1;
                string name=null;
                int guard=80000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    if(game.Picking) for(int i=0;i<4;i++) m.Stamp(i,game.Turn.Id,5+i);
                    m.Tick();
                    if(!InFight || game.Picking || game.Latest==null) continue;
                    var beat=new HitBeat(game,game.Now);
                    var h=beat.Hit;
                    if(h==null) continue;
                    if(beat.Age==-1) {
                        int part=PartSource(h);
                        if(h.Source==0 && h.Drawn>0) {
                            CheckThat(part<0,"drawn card used for basic attack");
                            draws++;
                        }
                        if(part<0) {
                            CheckThat(h.From<0 || h.Delta==0 || h.Partner>=0 || h.Tape>0 || h.Combo>0 ||
                                h.Source<=0 || (h.Source>C.MachineBase && !NightRecipe.Is(h.Source-1)) ||
                                HasRibbon(h) || BroadcastHit(h) || HasPair(h) || ClauseHit(h),"missing part");
                            continue;
                        }
                        CheckThat(part==h.Source-1 && h.From>=0 && h.Delta!=0,"wrong source");
                        int family=PartImpact.Family(part);
                        bool listen=h.Delta<0 && (heard&(1<<family))==0;
                        if(h.Delta<0) CheckThat(ImpactCue(beat)==FirstPartCue+family,"gear attack sound");
                        int kind=NightRecipe.Is(part)?4:part>=C.SuitBase?3:part>=C.FormBase?
                            (part%2==1?2:1):part%C.PerFamily==12?5:0;
                        bool paired=kind==2;
                        if(paired) mixed++;
                        if(kind>0) specials++; else plain++;
                        if(h.Delta>0) heals++;
                        count++;
                        if(!listen && (families&(1<<family))!=0 && (kinds&(1<<kind))!=0 &&
                            (shots>0 || h.Delta>=0 || h.To==h.From)) continue;
                        name=(families&(1<<family))==0?"family"+family:
                            (kinds&(1<<kind))==0?"version"+kind:"audio"+family;
                        cue=FirstPartCue+family;
                        prior=cueCounts[cue];
                        families|=1<<family;
                        kinds|=1<<kind;
                        code=part;
                        at=h.At;
                        sentPart=shownPart=-1;
                        yield return end;
                        CheckThat(shownPart<0 && cueCounts[cue]==prior,"early part hit");
                        if(h.Delta<0 && h.To!=h.From) {
                            CheckThat(sentPart==code,"missing part trail "+name);
                            if(shots<2 || paired) Shot("gear-path"+shots);
                            shots++;
                        }
                    }
                    if(at<0 || h.At!=at || beat.Age!=2) continue;
                    shownPart=-1;
                    yield return end;
                    CheckThat(shownPart==code,"part scene "+name+" code="+code+" shown="+shownPart);
                    Shot("gear-"+name);
                    bool priorCamera=fixedCamera;
                    fixedCamera=true;
                    shownPart=-1;
                    yield return end;
                    CheckThat(shownPart==code && actorShift==Vector2.zero &&
                        backdropShift==Vector2.zero,"fixed equipment effect "+name);
                    locked++;
                    if(name=="family6") Shot("gear-locked");
                    fixedCamera=priorCamera;
                    tests++;
                    for(int level=1;level>=0;level--) {
                        feedback=level;
                        shownPart=sentPart=-1;
                        yield return end;
                        CheckThat(shownPart<0 && sentPart<0,"part effects off");
                        reduced++;
                    }
                    feedback=2;
                    yield return end;
                    CheckThat(shownPart==code,"part feedback restored");
                    CheckThat(cueCounts[cue]==prior+(h.Delta<0?1:0),"one sound for damage only "+code);
                    if(h.Delta<0) heard|=1<<(cue-FirstPartCue);
                    at=-1;
                }
                CheckThat(guard>0,"part campaign terminated");
            }
            Debug.Log("FESTIVAL_PART_CUES_OK families="+C.Bits(heard)+" scenes="+tests);
            CheckThat(C.Bits(heard)>=12 && locked==tests,"varied equipment attacks with fixed camera");
            Debug.Log("FESTIVAL_PARTS_OK families="+C.Bits(families)+" kinds="+C.Bits(kinds)+" scenes="+tests+
                " paths="+shots+" reduced="+reduced+" contacts="+count+" simple="+plain+" special="+specials+
                " mixed="+mixed+" healed="+heals+" draws="+draws);
            CheckThat(families==all && kinds==63 && tests>=C.Families && shots>0 && heals>0 &&
                draws>0 && mixed>0 && reduced==tests*2,"equipment variety");
        }
    }
}
#endif
