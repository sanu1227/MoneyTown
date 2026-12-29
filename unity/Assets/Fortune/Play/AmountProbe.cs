#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Run genuine solo rounds with the draw frozen at each sampled
        // instant. Measure the same number box used by names and subtitles.
        Rect healSymbol;
        // Centers of the two eyes and mouth on the original 1254 px
        // reaction sheets. Test the rotating drawing, not the idle silhouette.
        static readonly Vector2[] ReactionPoints={
            new Vector2(883,825),new Vector2(930,807),new Vector2(935,873),
            new Vector2(853,805),new Vector2(907,790),new Vector2(909,851),
            new Vector2(851,833),new Vector2(917,809),new Vector2(909,887),
            new Vector2(857,751),new Vector2(897,741),new Vector2(901,797)
        };
        static readonly Vector2[] CrumplePoints={
            new Vector2(402,255),new Vector2(451,273),new Vector2(406,287),
            new Vector2(1009,270),new Vector2(1053,286),new Vector2(1011,306),
            new Vector2(377,873),new Vector2(443,862),new Vector2(417,905),
            new Vector2(893,866),new Vector2(952,844),new Vector2(936,882)
        };
        static readonly Vector2[] SquashPoints={
            new Vector2(191,390),new Vector2(271,397),new Vector2(214,464),
            new Vector2(858,434),new Vector2(953,433),new Vector2(894,476),
            new Vector2(242,1105),new Vector2(329,1102),new Vector2(289,1149)
        };
        Vector2 ReactionPoint(Figure f,int hero,int landmark)
        {
            if(hero<0) {
                RivalDrawing(renderBeat,ref f,out string atlas,out int cell);
                CheckThat(atlas=="RivalSquash" && cell==game.Stage,"boss pressure pose "+atlas+"/"+cell);
                var boss=new PoseMap(f,PoseFrame.At(atlas,cell),!f.Left,f.Size);
                return f.Ground-Vector2.up*f.Lift+boss.Offset(SquashPoints[3*cell+landmark]);
            }
            var map=new PoseMap(f,hero);
            var marks=f.Drawing==PoseFrame.Crumple?CrumplePoints:ReactionPoints;
            return f.Ground-Vector2.up*f.Lift+map.Offset(marks[3*hero+landmark]);
        }

        bool measuringSpark;
        (int style,Vector2 origin,Vector2 direction,float size,float progress,Vector2 edge,int verb) sparkSample;

        // Rebuild the actual foreground triangles, including the unique
        // material effects. One narrow spike should not count as a full disk.
        int CoveredFeatures(UnityEngine.UI.VertexHelper mesh,System.Collections.Generic.List<UIVertex> vertices,
            Figure f,int hero,Vector2? original=null)
        {
            var s=sparkSample;
            if(original.HasValue) { s.origin=original.Value; s.edge=default; }
            float span=s.size*440;
            mesh.Clear();
            new DuoArt(mesh,new Rect(0,0,span,span),255,440,440).ContactArt(s.style,s.direction,s.progress,true,s.edge,s.verb);
            vertices.Clear();
            mesh.GetUIVertexStream(vertices);
            float Side(Vector2 a,Vector2 b) => a.x*b.y-a.y*b.x;
            int mask=0;
            for(int j=0;j<3;j++) {
                var p=ReactionPoint(f,hero,j)-s.origin;
                p.y=-p.y;
                for(int i=0;i<vertices.Count;i+=3) {
                    Vector2 a=(Vector2)vertices[i].position-p,b=(Vector2)vertices[i+1].position-p,c=(Vector2)vertices[i+2].position-p;
                    float ab=Side(a,b),bc=Side(b,c),ca=Side(c,a);
                    if(Mathf.Abs(ab+bc+ca)<.01f) continue;
                    if(ab>=0 && bc>=0 && ca>=0 || ab<=0 && bc<=0 && ca<=0) {
                        mask|=1<<j;
                        break;
                    }
                }
            }
            return mask;
        }

        // Follow individual labels at every tick, including a running team
        // crossing the launch in the third street of the staff cafeteria.
        IEnumerator CheckMovingNumbers()
        {
            var end=new WaitForEndOfFrame();
            me=2; local=null; nightMode=true;
            int count=0,samples=0,leaps=0,traced=0,closed=0,extras=0,ambiguous=0;
            float widest=0,crossingJump=0,furthest=0;
            PracticeRate=1;
            // Play all selected impacts at the logic rate. Repeat a subset
            // with both intervening 60 Hz poses on the local solo clock.
            for(int frames=1;frames<=3;frames+=2) {
                var routes=new NightRoutes(8524);
                int limit=frames==1?14:3;
                for(int run=1;run<=8;run++) {
                    if(run%4==0) continue;
                    feedback=run%3;
                    var round=new PracticeRound((uint)(169+run*31),me,routes.Next(),31,true,run%6);
                    game=round.State;
                    Go(Page.Game);
                    carry=0;
                    int last=-1,at=-1,key=-1,n=0,guard=90000;
                    var previous=Vector2.zero;
                    while(game.Phase!=Phase.Result && guard-->0) {
                        StepPractice(round);
                        if(!Street || !InFight || game.Picking || game.Latest==null) continue;
                        var beat=new HitBeat(game,game.Now);
                        if(!beat.Landed || beat.Age>11) continue;
                        var h=beat.Hit;
                        bool crossing=run==5 && h.At==6034;
                        bool toss=run==2 && h.At==402;
                        bool edge=run==2 && h.At==281;
                        if(n>=limit && h.At!=at && !crossing && !toss && !edge) {
                            if(run==5 && game.Now<=6049 || run==2 && game.Now<=416) continue;
                            break;
                        }
                        if(h.At!=at && beat.Age!=0) continue;
                        for(int frame=0;frame<frames;frame++) {
                            int moment=game.Now*3+frame;
                            carry=frame/(3f*Frame.Rate);
                            yield return end;
                            if(numberRect.width<=0) continue;
                            var offset=numberRect.center-Body(h.To).Chest;
                            if(crossing && frame==0) {
                                traced++;
                                if(frames==3 && (beat.Age==0 || beat.Age==5 || beat.Age==8)) Shot("gauge-pass"+(int)beat.Age);
                            }
                            if(toss && frames==3 && frame==0 && beat.Age%2==0) Shot("gauge-toss"+(int)beat.Age);
                            if(at!=h.At || key!=Trip.Key) { count++; n++; }
                            else if(moment-last<=3 && moment>last) {
                                float jump=Vector2.Distance(offset,previous);
                                if(jump>110 && ++leaps<=15)
                                    Debug.Log("FESTIVAL_STREET_JUMP run="+run+" at="+h.At+" age="+beat.Age+" sub="+frame+
                                        " to="+h.To+" from="+previous+" now="+offset+" compact="+smallAmount+
                                        " body="+Body(h.To).Chest+" number="+numberRect+" action="+h.From+"/"+h.Verb+
                                        " change="+h.Delta+" tossed="+beat.Thrown);
                                widest=Mathf.Max(jump,widest);
                                if(crossing) crossingJump=Mathf.Max(crossingJump,jump);
                            }
                            for(int i=0;i<game.Count;i++) if(numberRect.Overlaps(GaugeBody(i))) closed++;
                            for(int i=0;i<Trip.Units;i++)
                                if((visibleUnits&(1<<i))!=0 && unitOpacity[i]>.08f &&
                                    numberRect.Overlaps(GaugeBody(BossSlot+i))) closed++;
                            if(frame>0) extras++;
                            // A sign below a bystander can read as their damage,
                            // even if it stays outside their silhouette.
                            float distance=offset.magnitude;
                            if(h.To>=0 && h.Delta!=0) {
                                for(int i=0;i<game.Count;i++) {
                                    if(i==h.To || distance-Vector2.Distance(numberRect.center,Body(i).Chest)<=48) continue;
                                    if(++ambiguous<=8) Debug.Log("FESTIVAL_STREET_OWNER run="+run+" at="+h.At+
                                        " age="+beat.Age+" sub="+frame+" to="+h.To+" near="+i+" delta="+offset);
                                }
                            }
                            furthest=Mathf.Max(furthest,distance);
                            last=moment; previous=offset; at=h.At; key=Trip.Key; samples++;
                        }
                    }
                    CheckThat(guard>0,"street labels terminate");
                }
            }
            carry=0; PracticeRate=0;
            Debug.Log("FESTIVAL_STREET_TRAVEL contacts="+count+" frames="+samples+" extra="+extras+
                " jumps="+leaps+" widest="+widest+" crossing="+traced+" peak="+crossingJump+
                " far="+furthest+" ambiguous="+ambiguous+" overlaps="+closed);
            CheckThat(count>=100 && samples>=1200 && extras>330 && traced>=20 && closed==0 &&
                leaps==0 && ambiguous==0 && furthest<235,"follow street numbers beside moving recipients");
        }

        IEnumerator CheckArenaNumbers()
        {
            yield return CheckMovingNumbers();
            var end=new WaitForEndOfFrame();
            int windows=0,contacts=0,replayed=0,live=0,boss=0,neutral=0;
            int friends=0,opponents=0,faces=0,top=0,far=0,leaps=0;
            float longest=0,widest=0;
            int before=0,after=0,crossed=0,markedAt=-1,kicks=0;
            using var brush=new UnityEngine.UI.VertexHelper();
            var vertices=new System.Collections.Generic.List<UIVertex>();
            int screens=0,healed=0,masked=0,oldMasked=0;
            int tested=0,heroes=0,covered=0;
            PracticeRate=0; local=null; network=false; showHands=true;
            for(int run=0;run<10;run++) {
                uint seed=(uint)(run==0?32:run==1?1:run*471+201);
                me=run==0?2:run%4;
                feedback=run<2?2:run%3;
                bossTrial=nightMode=run>=6; trialZone=-1;
                int level=run<2?0:run%Shift.Count;
                var round=nightMode?PracticeRound.BossTrial(seed,me,new NightRoutes(seed+257).Next(),31,true,level,fullRules:true):
                    new PracticeRound(seed,me,turns:true,level:level);
                game=round.State;
                CheckThat(!nightMode || Trip.Boss,"boss practice");
                Go(Page.Game); displayAt=Clock+600;
                int prior=-1,last=-1,shown=0,guard=12000;
                Vector2 offset=default;
                while(game.Phase!=Phase.Result && --guard>0) {
                    StepPractice(round);
                    if((!InFight && !Replay) || game.Picking || game.Latest==null) continue;
                    var beat=new HitBeat(game,game.Now);
                    if(!beat.Landed || beat.Age>12) continue;
                    if(!Replay && (shown>=70 || beat.Age!=0 && beat.Age!=1 && beat.Age!=4 && beat.Age!=7)) continue;
                    if(!Replay) shown++;
                    healSymbol=default;
                    sparkSample=default;
                    yield return end;
                    if(numberRect.width<=0) continue;
                    var h=beat.Hit;
                    var recipient=Body(h.To);
                    var delta=numberRect.center-recipient.Chest;
                    if(sparkSample.size>0 && h.To>=0 && recipient.Pose==3) {
                        int hero=game.Players[h.To].Hero;
                        int hidden=CoveredFeatures(brush,vertices,recipient,hero);
                        tested++;
                        heroes|=1<<hero;
                        if(beat.Thrown && IsFareOrScratch(h) && beat.Age==0 && !beat.Recap) Shot("flash-receipt");
                        if(hidden!=0) covered++;
                    }
                    var key=h.At*2+(beat.Recap?1:0);
                    if(beat.Thrown && h.To>=0 && (slideEndX<220 || slideEndX>1380) &&
                        (beat.Age==4 || beat.Age==7 || beat.Age==8))
                        Shot("amount-edge-"+run+"-"+game.Now);
                    if(run==0 && beat.Age==0 && beat.Damaging && h.From==3 && kicks<2)
                        Shot("ink-kick-"+(++kicks));
                    int overlap=ui.CheckTrails(brush,vertices);
                    if((overlap&1)!=0) {
                        before++;
                        if(markedAt!=key) {
                            markedAt=key;
                            if(++crossed<=5) Shot("ink-gap-"+crossed);
                        }
                    }
                    if((overlap&2)!=0) after++;
                    if(key!=prior) contacts++;
                    else if(last+1==game.Now) {
                        float jump=Vector2.Distance(delta,offset);
                        widest=Mathf.Max(widest,jump);
                        if(jump>110) {
                            if(++leaps<=12) Debug.Log("FESTIVAL_AMOUNT_LEAP run="+run+" frame="+game.Now+" victim="+h.To+
                                " age="+beat.Age+" last="+offset+" now="+delta+" chest="+recipient.Chest+
                                " launch="+beat.Thrown+" end="+slideEndX+" compact="+smallAmount+" damage="+h.Delta);
                        }
                    }
                    prior=key; last=game.Now; offset=delta;
                    windows++;
                    if(beat.Recap) replayed++;
                    if(Replay && !beat.Recap) live++;
                    if(OnNight) boss++;
                    if(h.Delta==0) neutral++;
                    if(delta.magnitude>235) far++;
                    longest=Mathf.Max(longest,delta.magnitude);
                    bool obscured=false;
                    if(healSymbol.width>0) {
                        CheckThat(h.Delta>0,"cross without healing");
                        healed++;
                    }
                    for(int i=0;i<game.Count;i++) {
                        if(numberRect.Overlaps(GaugeBody(i))) { friends++; obscured=true; }
                        var f=cast[i];
                        var face=f.Ground-Vector2.up*(f.Lift+f.Size*.67f);
                        float r=f.Size*.205f;
                        var head=new Rect(face.x-r,face.y-r,2*r,2*r);
                        if(head.Overlaps(numberRect)) faces++;
                        if(healSymbol.width>0) {
                            if(head.Overlaps(healSymbol)) masked++;
                            if(head.Contains(recipient.Chest+Vector2.down*(recipient.Size*.15f))) oldMasked++;
                        }
                        if(head.yMin+arenaMotion.y<156 && head.xMax>355 && head.xMin<1170) top++;
                    }
                    if(numberRect.Overlaps(GaugeBody(BossSlot))) { opponents++; obscured=true; }
                    if(obscured && screens<3) Shot("amount-hit-"+(screens++));
                    if(beat.Finisher && beat.Recap && beat.Age>=7 && beat.Age<7.5f && screens<5) Shot("amount-recap-"+screens++);
                    if(run==0 && beat.Finisher && !beat.Recap && (beat.Age==0 || beat.Age==4 || beat.Age==6 || beat.Age==9))
                        Shot("amount-self-"+game.Stage+"-"+beat.Age);
                }
                CheckThat(guard>0,"end practice "+run);
            }
            Debug.Log("FESTIVAL_FLASH_TEST samples="+tested+" heroes="+heroes+" covered="+covered);
            CheckThat(tested>150 && heroes==15 && covered==0,"unobstructed hit and replay expressions");
            Debug.Log("FESTIVAL_HEAL_SIGNS samples="+healed+" formerCenters="+oldMasked+" overlaps="+masked);
            CheckThat(healed>50 && masked==0,"keep healing cross off faces");
            Debug.Log("FESTIVAL_BRUSH_GAPS windows="+windows+" crossing="+crossed+" previous="+before+" remaining="+after);
            CheckThat(before>0 && after==0,"leave a gap for the signed hit");
            Debug.Log("FESTIVAL_ARENA_AMOUNTS games=10 frames="+windows+" contacts="+contacts+" recaps="+replayed+
                " live="+live+" bosses="+boss+" neutral="+neutral+" crew="+friends+" foe="+opponents+
                " faces="+faces+" above="+top+" far="+far+" longest="+longest+" leaps="+leaps+" widest="+widest);
            CheckThat(windows>1200 && contacts>180 && replayed>400 && live>150 && boss>350 && neutral>60,
                "amount coverage");
            CheckThat(friends+opponents+faces+top+leaps+far==0,"keep amounts close and the reaction visible");
        }
    }
}
#endif
