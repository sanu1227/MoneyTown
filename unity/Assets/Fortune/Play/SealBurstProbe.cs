#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int printedSeal=-1,headlineSeal=-1;

        void TestSealMeshes()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var vertex=new UIVertex();
            var art=new DuoArt(mesh,new Rect(-220,-220,440,440),255,440,440);
            int samples=0,peak=0;
            for(int k=0;k<Roster.Seals.Length;k++) {
                for(int i=0;i<48;i++) {
                    float a=i*1.618f;
                    var u=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    mesh.Clear();
                    art.ContactArt(DuoArt.FirstSeal+k,u,i/48f,false);
                    CheckThat(mesh.currentIndexCount>0 && mesh.currentIndexCount%3==0,"seal mesh "+k);
                    for(int j=0;j<mesh.currentVertCount;j++) {
                        mesh.PopulateUIVertex(ref vertex,j);
                        Vector3 point=vertex.position;
                        if(!(Mathf.Abs(point.x)<220 && Mathf.Abs(point.y)<220))
                            CheckThat(false,"seal outside frame "+k+"/"+i+" "+point);
                    }
                    peak=Mathf.Max(peak,mesh.currentVertCount);
                    samples++;
                }
            }
            CheckThat(peak<1400,"seal mesh budget "+peak);
            Debug.Log("FESTIVAL_SEAL_MESH_OK frames="+samples+" peak="+peak);
        }

        IEnumerator CheckSealEffects()
        {
            TestSealMeshes();
            var end=new WaitForEndOfFrame();
            nightMode=bossTrial=false;
            selected=0; shiftLevel=0; feedback=2;
            int seen=0,calm=0;
            for(uint seed=1;seed<=60 && seen!=63;seed++) {
                Practice(seed);
                displayAt=Clock+120;
                int limit=18000;
                while(game.Phase!=Phase.Result && --limit>0 && seen!=63) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.At!=game.Now || !Technique.IsSeal(h.Cause) ||
                        h.Delta==0 || (seen&(1<<h.Cause))!=0) continue;
                    int cue=FirstSealCue+h.Cause;
                    int played=cueCounts[cue];
                    yield return end;
                    CheckThat(cueCounts[cue]==played && printedSeal<0 && headlineSeal<0 && !visibleTurn.Hit(h.To),"seal hidden in flight");
                    StepPractice(local); StepPractice(local);
                    yield return end;
                    int now=game.Now;
                    CheckThat(cueCounts[cue]==played+1 && game.Latest==h && printedSeal==h.Cause && headlineSeal==h.Cause &&
                        visibleTurn.Hit(h.To) && headlineShown==h,"seal effect and label "+h.Cause);
                    CheckFaces(h);
                    Shot("seal-hit-"+h.Cause);
                    for(int i=0;i<2;i++) {
                        feedback=i;
                        yield return end;
                        CheckThat(game.Now==now && printedSeal<0 && headlineSeal==h.Cause &&
                            visibleTurn.Hit(h.To),"same seal in reduced view "+i);
                        calm++;
                    }
                    feedback=2;
                    for(int j=0;j<3;j++) StepPractice(local);
                    yield return end;
                    CheckThat(cueCounts[cue]==played+1 && printedSeal==h.Cause && headlineSeal==h.Cause,
                        "held seal, no second sound "+h.Cause);
                    Shot("seal-open-"+h.Cause);
                    seen|=1<<h.Cause;
                }
            }
            CheckThat(seen==63 && calm==12,"all stamp effects "+seen);
            Debug.Log("FESTIVAL_SEAL_HITS_OK seals=6 sounds=6 settings="+calm);
        }
    }
}
#endif
