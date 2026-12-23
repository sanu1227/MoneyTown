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

        // The same two real turns at all three speeds. A chain clears its
        // main target and a neighbour, then a splash alone clears one toy.
        IEnumerator CheckPacedBreaks()
        {
            var end=new WaitForEndOfFrame();
            int prior=soloSpeed,holds=0,checks=0,returns=0;
            for(int scene=0;scene<2;scene++)
            for(int speed=0;speed<=2;speed++) {
                soloSpeed=speed;
                int run=scene==0?0:5,land=scene==0?1823:15841;
                var route=new NightRoutes((uint)(10751+run)).Next();
                var m=Match.ForNight((uint)(71020+run*51),new[]{0,1,2,3},route,31).WithTurns(false,run%3);
                game=m.State;
                Go(Page.Game);
                turnJournal.Reset();
                displayAt=Clock+600;
                int guard=land*2;
                while(game.Now<land-1 && game.Phase!=Phase.Result && --guard>0) {
                    if(game.Picking) for(int i=0;i<4;i++) m.Stamp(i,game.Turn.Id,5+i);
                    m.Tick();
                }
                var h=game.Latest;
                var beat=new HitBeat(game,land);
                float rate=1+.5f*speed;
                CheckThat(guard>0 && Street && beat.Heavy && beat.Age==0 && TurnPace.Rate(game,speed)==rate,
                    "heavy chain at speed "+speed);
                var pack=Trip.Pack;
                int unit=FallenUnit(beat),mask=0;
                for(int i=0;i<pack.Count;i++)
                    if(pack.Down[i]==h.At && pack.Lane[i]>=0) mask|=1<<i;
                int main=pack.Trail[beat.Index].To;
                CheckThat(unit>=0 && NightCatalog.Bits(mask)==2-scene && (unit==main)==(scene==0),
                    "main and spill clear "+scene);
                int cue=FirstToyFloor+(int)RivalImpact.Agent(Trip.UnitArt(unit)),before=cueCounts[cue];
                for(int age=-1;age<=4;age++) {
                    if(age>=0) m.Tick();
                    if(age==1 || age==3) continue;
                    yield return end;
                    CheckThat(renderBeat.Hit==h && renderBeat.Age==age,"paced toy time "+age);
                    bool released=age>=4 || age==2 && speed==0;
                    CheckThat((toyPrints&mask)==(released?mask:0) && cueCounts[cue]==before+(released?1:0),
                        "one break at release "+speed+"/"+age);
                    if(age==2) {
                        float clock=2/rate;
                        var floor=probeRide.Course;
                        CheckThat(Mathf.Abs(renderBeat.ContactAge-clock)<.001f && floor!=null,
                            "floor follows contact "+speed);
                        for(int i=0;i<floor.Count;i++) {
                            var socket=floor.Spots[i];
                            if((mask&(1<<socket.Enemy))==0) continue;
                            CheckThat(socket.Down && Mathf.Abs(socket.Drop-Smooth(clock/7))<.001f &&
                                Mathf.Abs(socket.Hit-(1-clock/12))<.001f,"seat left by toy "+i);
                            checks++;
                        }
                        if(scene==0) CheckThat(Mathf.Abs(floor.Travel-clock/10)<.001f &&
                            Mathf.Abs(floor.Chain-(1-clock/12))<.001f,"chain wave "+speed);
                        CheckThat(FallAge(renderBeat,h.At-3,land+age)==5,"earlier fall keeps its clock");
                        if(!released) holds++;
                    }
                    if(scene==0 && speed!=1 && age>=2) Shot("break-pace-"+speed+"-"+age);
                }
                if(scene==0) continue;
                for(int t=4;t<RoomContact.CatchUp;t++) m.Tick();
                yield return end;
                CheckThat(renderBeat.Hit==h && renderBeat.ContactAge==RoomContact.CatchUp &&
                    cueCounts[cue]==before+1,"one exit through catch-up "+speed);
                returns++;
            }
            soloSpeed=prior;
            CheckThat(holds==4 && checks==9 && returns==3,"paced exit coverage");
            Debug.Log("FESTIVAL_PACED_BREAK_OK speeds=3 scenes=2 holds="+holds+" sockets="+checks+" caught="+returns);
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
            yield return CheckPacedBreaks();
        }
    }
}
#endif
