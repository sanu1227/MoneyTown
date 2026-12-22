#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckPieces()
        {
            using var mesh=new UnityEngine.UI.VertexHelper();
            var vertex=new UIVertex();
            var art=new DuoArt(mesh,new Rect(-180,-180,360,360),255,360,360);
            int peak=0;
            for(int i=0;i<(int)MaterialHit.Count;i++)
            for(int step=1;step<20;step++)
            for(int type=0;type<4;type++) {
                mesh.Clear();
                art.ToyPieces((MaterialHit)i,type%2==0?1:-1,step/20f,type<2);
                peak=Mathf.Max(peak,mesh.currentVertCount);
                CheckThat(mesh.currentVertCount>0 && mesh.currentIndexCount%3==0,"defeat particles");
                for(int k=0;k<mesh.currentVertCount;k++) {
                    mesh.PopulateUIVertex(ref vertex,k);
                    var p=vertex.position;
                    if(!(Mathf.Abs(p.x)<180 && Mathf.Abs(p.y)<180))
                        CheckThat(false,"toy break bounds "+i+" "+step+" "+p);
                }
            }
            Debug.Log("FESTIVAL_TOY_MESH styles=8 frames=608 peak="+peak);
            CheckThat(peak<1600,"bounded toy fragments");
        }

        IEnumerator CheckToyBreaks()
        {
            CheckPieces();
            var end=new WaitForEndOfFrame();
            var routes=new NightRoutes(10751);
            int materials=0,clears=0,pieces=0,groups=0,secondary=0,reduced=0;
            int cues=0,checkedGroup=0,checkedSide=0;
            int all=(1<<(int)MaterialHit.Count)-1;
            feedback=2;
            for(int run=0;run<16;run++) {
                var m=Match.ForNight((uint)(71020+run*51),new[]{0,1,2,3},routes.Next(),31).WithTurns(true,run%3);
                game=m.State;
                Go(Page.Game);
                turnJournal.Reset();
                displayAt=Clock+600;
                int at=-1,flags=0,tag=0,count=0,index=0;
                string shot=null;
                int guard=80000;
                while(game.Phase!=Phase.Result && --guard>0) {
                    if(game.Picking) for(int i=0;i<4;i++) m.Stamp(i,game.Turn.Id,5+i);
                    m.Tick();
                    if(!InFight || !Street || game.Picking || game.Latest==null) continue;
                    var beat=new HitBeat(game,game.Now);
                    if(!beat.Damaging || beat.Hit.To>=0 || beat.Age<0) continue;
                    if(beat.Age==0) {
                        int unit=FallenUnit(beat);
                        if(unit<0) continue;
                        var pack=Trip.Pack;
                        int mask=0;
                        for(int i=0;i<pack.Count;i++)
                            if(pack.Down[i]==beat.Hit.At && pack.Lane[i]>=0) mask|=1<<i;
                        bool group=NightCatalog.Bits(mask)>1;
                        bool side=unit!=pack.Trail[beat.Index].To;
                        clears++;
                        pieces+=NightCatalog.Bits(mask);
                        if(group) groups++;
                        if(side) secondary++;
                        var kind=RivalImpact.Agent(Trip.UnitArt(unit));
                        CheckThat(kind!=MaterialHit.None && (mask&(1<<unit))!=0,"downed actor");
                        int flag=1<<(int)kind;
                        if((materials&flag)!=0 && (!group || checkedGroup>0) && (!side || checkedSide>0)) continue;
                        at=beat.Hit.At;
                        tag=flag;
                        flags=mask;
                        shot=group && checkedGroup==0?"group":side && checkedSide==0?"side":kind.ToString();
                        index=FirstToyFloor+(int)kind;
                        count=cueCounts[index];
                        yield return end;
                        CheckThat((toyPrints&mask)==0 && cueCounts[index]==count,"pause before toy pieces "+shot);
                    }
                    if(beat.Hit.At!=at) continue;
                    if(beat.Age==2) {
                        yield return end;
                        CheckThat(cueCounts[index]==count+1 && (toyPrints&flags)==flags,"launch on release "+shot);
                    }
                    if(beat.Age==4) {
                        yield return end;
                        CheckThat((toyPrints&flags)==flags,"keep broken pieces "+shot);
                        Shot("break-"+shot);
                        for(int mode=1;mode>=0;mode--) {
                            feedback=mode;
                            yield return end;
                            CheckThat(toyPrints==0,"no burst in reduced mode");
                            reduced++;
                        }
                        feedback=2;
                        yield return end;
                        CheckThat(cueCounts[index]==count+1,"single break sound "+shot);
                        cues++;
                        if(shot=="group") checkedGroup++;
                        if(shot=="side") checkedSide++;
                        materials|=tag;
                        at=-1;
                    }
                }
                CheckThat(guard>0,"finish material coverage");
            }
            Debug.Log("FESTIVAL_TOYS_OK materials="+NightCatalog.Bits(materials)+" clears="+clears+
                " pieces="+pieces+" groups="+groups+" side="+secondary+" sounds="+cues+" reduced="+reduced);
            CheckThat(materials==all && checkedGroup==1 && checkedSide==1 && cues>=8 && clears>100,"toy coverage");
        }
    }
}
#endif
