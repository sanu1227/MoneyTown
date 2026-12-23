#if FESTIVAL_PROBE
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Stable with the scenery clock frozen. Include ink in the comparison
        // so that a lamp still responds when the spring is at rest.
        uint DeckShape(RideMotion view)
        {
            using var mesh=new VertexHelper();
            new MidwayInk(mesh,view).ShowDeck();
            CheckThat(mesh.currentVertCount>100 && mesh.currentVertCount<10000,"platform size "+view.Zone);
            var v=new UIVertex();
            unchecked {
                uint key=2166136261u;
                for(int j=0;j<mesh.currentVertCount;j++) {
                    mesh.PopulateUIVertex(ref v,j);
                    CheckThat(Mathf.Abs(v.position.x)<302 && Mathf.Abs(450-v.position.y-view.DeckY)<150,"platform bounds "+view.Zone);
                    key=key*16777619u^(uint)Mathf.RoundToInt(v.position.x*16);
                    key=key*16777619u^(uint)Mathf.RoundToInt(v.position.y*16);
                    key=key*16777619u^(uint)v.color.GetHashCode();
                }
                return key;
            }
        }

        RideMotion CheckDeckView(float tick,int level,float tray=0,float clock=3.41f) =>
            new RideMotion(game,new HitBeat(game,tick),Vector2.zero,clock,tick,level,tray,rideTargets,0);

        // At the opening draw, scan the moving attraction independently of
        // sparks, names and the static poster. These are visual margins.
        int InspectBackdrop(VertexHelper mesh,out int boss,out float worst)
        {
            var v=new UIVertex();
            int covered=0,peak=0;
            boss=0;
            worst=0;
            for(int frame=0;frame<=240;frame++) {
                mesh.Clear();
                int level=2-frame/120;
                float clock=frame%120*.15f;
                var ink=new MidwayInk(mesh,CheckDeckView(game.Now,level,1,clock));
                ink.TrackPosition(out float x,out float y);
                ink.Attraction(x,y);
                int near=0,centre=0;
                for(int j=0;j<mesh.currentVertCount;j++) {
                    mesh.PopulateUIVertex(ref v,j);
                    if(v.color.a<180) continue;
                    float px=v.position.x+800,py=450-v.position.y;
                    for(int i=0;i<=game.Count;i++) {
                        bool rival=i==game.Count;
                        var f=cast[rival?BossSlot:i];
                        if(Mathf.Abs(px-f.Ground.x)>f.Size*(rival?.36f:.31f)+12) continue;
                        float neck=f.Ground.y-f.Size*(rival?.675f:.747f);
                        // Include all phases of the idle animation, independent
                        // of how long this machine took to render the draw.
                        if(Mathf.Abs(py-neck)>f.Size*(rival?.27f:.28f)+19) continue;
                        if(rival) centre++; else near++;
                    }
                }
                if(near>0) covered++;
                if(centre>0) boss++;
                if(near+centre>peak) { peak=near+centre; worst=clock; }
            }
            return covered;
        }

        void DeckContact(bool healing)
        {
            float at=game.Latest.At+HitBeat.Flight;
            var before=CheckDeckView(at-.1f,2);
            var after=CheckDeckView(at+2,2);
            var half=CheckDeckView(at+2,1);
            var quiet=CheckDeckView(at+2,0);
            var late=CheckDeckView(at+13,2);
            int old=game.Enemy-game.Latest.Delta;
            CheckThat(before.LastQuarter==(old>0 && old*4<=game.MaxEnemy) &&
                after.LastQuarter==(game.Enemy>0 && game.Enemy*4<=game.MaxEnemy),"deck health follows presentation "+Trip.Zone);
            CheckThat(before.Pressure==0 && before.Flash==0 && quiet.Pressure==0 && quiet.Flash==0 &&
                late.Flash==0 && late.Pressure==0 && after.Pressure!=0 && after.Repair==healing &&
                (after.Pressure<0)==healing && half.Pressure==after.Pressure*.5f && after.Flash>0,
                "platform contact "+Trip.Zone);
            CheckThat(DeckShape(before)!=DeckShape(after),"visible contact "+Trip.Zone);
        }

        const int MatWidth=336,MatHeight=268;
        void CopyDeck(Texture2D sheet)
        {
            // The canvas scales against the player window. A different capture
            // target would change the crop at 800 and cut heads off at 1366.
            var frame=ParkCamera.Capture(Camera.main,Screen.width,Screen.height);
            try {
                float dx=ui.Scale/frame.width,dy=ui.Scale/frame.height;
                var region=new Color[MatWidth*MatHeight];
                for(int i=0;i<region.Length;i++) {
                    int x=i%MatWidth,y=i/MatWidth;
                    if(x<2 || x>=MatWidth-2 || y<2 || y>=MatHeight-2) region[i]=new Color32(26,21,48,255);
                    else region[i]=frame.GetPixelBilinear(.5f+(x-MatWidth*.5f)*dx*1.56f,.5f+(y*1.56f-74)*dy);
                }
                sheet.SetPixels(Trip.Zone%5*MatWidth,(5-Trip.Leg)*MatHeight,MatWidth,MatHeight,region);
            } finally { Destroy(frame); }
        }

        IEnumerator CheckDecks()
        {
            var end=new WaitForEndOfFrame();
            PracticeRate=0; automatic=false; showHands=true;
            network=false; local=null; me=2; feedback=2; nightMode=true;
            var floors=new FloorAudit();
            bool openBelt=false,openWave=false;
            int beltStart=-1,beltFrames=0;
            var drawn=new HashSet<int>();
            var hurts=new HashSet<int>();
            var heals=new HashSet<int>();
            var unique=new HashSet<uint>();
            var paths=new NightRoutes(1912);
            bool flight=false,repair=false,late=false,still=false,spared=false;
            int high=0,oldCuts=0,fresh=0,nearCrew=0,nearBoss=0;
            var sheet=new Texture2D(5*MatWidth,6*MatHeight,TextureFormat.RGB24,false);
            try {
                for(uint run=1;run<=165;run++) {
                    var match=Match.ForNight(unchecked(run*2654435761u),new[]{0,1,2,3},paths.Next(),31).WithTurns(true,0);
                    game=match.State;
                    Go(Page.Game);
                    int guard=60000;
                    while(game.Phase!=Phase.Result && --guard>0) {
                        int z=Trip.Zone;
                        if(game.Picking) {
                            var t=game.Turn;
                            if(t.CutCount>0 && t.Cuts[0].Turn+1==t.Id) {
                                if(t.Number==1) oldCuts++; else fresh++;
                                CheckThat(RecentCut(game)==(t.Number>1),"no prior-bout taunt "+z);
                            }
                            if(!Trip.Boss) {
                                CheckThat(!CheckDeckView(game.Now,2).Arena,"no boss on street");
                                string photo=t.Number==1?InspectFloorStart(floors):null;
                                if(photo!=null) { displayAt=Clock+115; yield return end; Shot(photo); }
                            }
                            else if(drawn.Add(z)) {
                                feedback=2;
                                displayAt=Clock+115;
                                yield return end;
                                var view=CheckDeckView(game.Now,2,1);
                                CheckThat(view.Arena && Mathf.Abs(view.DeckY-cast[BossSlot].Ground.y)<1,"anchor "+z);
                                unique.Add(DeckShape(view));
                                var idle=CheckDeckView(game.Now,0,1);
                                CheckThat(DeckShape(idle)==DeckShape(CheckDeckView(game.Now,0,1,38)),"quiet clock "+z);
                                using(var mesh=new VertexHelper()) {
                                    new MidwayInk(mesh,view).Draw(false);
                                    high=Mathf.Max(high,mesh.currentVertCount);
                                    int crew=InspectBackdrop(mesh,out int boss,out float sample);
                                    nearCrew+=crew;
                                    nearBoss+=boss;
                                    if(crew+boss!=0)
                                        Debug.Log("FESTIVAL_BACKDROP zone="+z+" crew="+crew+" boss="+boss+" sample="+sample);
                                    // Replay the same moments beside each rear portrait.
                                    float at=z switch { 0=>13.5f,6=>13.1f,21=>1.8f,23=>17.25f,25=>17.85f,28=>7.8f,_=>-1f };
                                    if(at>=0) {
                                        float previous=rideTime;
                                        rideTime=at;
                                        ridePrevious=Clock+1;
                                        yield return end;
                                        Shot("park-edge"+z);
                                        rideTime=previous;
                                    }
                                }
                                CopyDeck(sheet);
                                if(z==4 || z==7 || z==23 || z==29) Shot("deck-"+z);
                                if(z==18) {
                                    feedback=0; yield return end;
                                    Shot("deck-still"); still=true; feedback=2;
                                }
                            }
                            for(int i=0;i<game.Count;i++) CheckThat(match.Stamp(i,game.Turn.Id,i+5),"deck stamp");
                        } else if(!Trip.Boss && (game.Phase==Phase.Fight || game.Phase==Phase.Replay) &&
                            game.Hits.Count>0 && game.Now-game.Latest.At==4) {
                            string photo=InspectFloorHit(floors);
                            if(photo!=null) { displayAt=Clock+115; yield return end; Shot(photo); }
                        } else if(!Trip.Boss && game.Phase==Phase.Fight && Trip.Pack.LastEntry>0 &&
                            game.Now-Trip.Pack.LastEntry==10 && ((!openBelt && Trip.Goal==StreetGoal.Rush) ||
                            (!openWave && Trip.Goal==StreetGoal.Waves))) {
                            bool wave=Trip.Goal==StreetGoal.Waves;
                            if(wave) openWave=true;
                            else { openBelt=true; beltStart=game.Now; }
                            displayAt=Clock+115;
                            yield return end;
                            Shot(wave?"floor-wave-open":"floor-belt-open");
                        } else if(game.Phase==Phase.Fight && Trip.Boss && game.Hits.Count>0 && game.Now-game.Latest.At==4) {
                            var h=game.Latest;
                            if(h.To>=0 || h.Delta==0) {
                                CheckThat(CheckDeckView(game.Now,2).Flash==0,"ignore team and capped contacts");
                                spared=true;
                            } else if((h.Delta>0?heals:hurts).Add(z) ||
                                (!late && h.Delta<0 && game.Enemy*4<=game.MaxEnemy) ||
                                (!flight && h.Delta<0 && game.Enemy*4>game.MaxEnemy)) {
                                DeckContact(h.Delta>0);
                                bool low=game.Enemy*4<=game.MaxEnemy;
                                bool save=h.Delta>0?!repair:low?!late:!flight;
                                if(save) {
                                    string caption=h.Delta>0?"repair":low?"last":"hit";
                                    if(h.Delta>0) repair=true;
                                    else if(low) late=true;
                                    else flight=true;
                                    displayAt=Clock+115;
                                    yield return end;
                                    Shot("deck-"+caption);
                                }
                            }
                        }
                        if(beltStart>=0 && game.Now==beltStart+1+beltFrames && beltFrames<5 &&
                            !Trip.Boss && Trip.Goal==StreetGoal.Rush) {
                            displayAt=Clock+115;
                            yield return end;
                            Shot("floor-clamp-"+(++beltFrames));
                        }
                        match.Tick();
                    }
                    CheckThat(guard>0,"deck progression");
                    if(hurts.Count==30 && heals.Count==30 && late && floors.Ready && floors.KeyShot) break;
                }
                string status="places="+floors.Places.Count+" goals="+floors.Goals.Count+" hits="+floors.Hits+
                    " repairs="+floors.Restores+" drops="+floors.Drops+" spills="+floors.Spills+" belts="+floors.Refills+
                    " waves="+floors.Second+" keys="+floors.KeyShot+" special="+floors.Special+" vertices="+floors.High;
                CheckThat(floors.Ready && floors.KeyShot,"street mechanisms "+status);
                CheckThat(floors.Brakes>=floors.Refills*3 && beltFrames==5,"belt coverage "+beltFrames);
                Debug.Log("FESTIVAL_BELTS_OK checks="+floors.Brakes+" landings="+floors.Refills+
                    " levels=3 stills="+beltFrames);
                Debug.Log("FESTIVAL_FLOORS_OK "+status);
                Debug.Log("FESTIVAL_BACKDROP_OPEN scenes="+drawn.Count+" frames="+(241*drawn.Count)+
                    " crew="+nearCrew+" boss="+nearBoss);
                CheckThat(nearCrew==0 && nearBoss==0,"opening attraction enters a portrait margin");
                CheckThat(oldCuts>0 && fresh>0,"black box across bouts");
                CheckThat(drawn.Count==30 && unique.Count==30 && hurts.Count==30 && heals.Count==30 && high<64000 &&
                    late && repair && flight && still && spared,"platform coverage "+drawn.Count+"/"+unique.Count+
                    "/"+hurts.Count+"/"+heals.Count+" vertices="+high+" late="+late);
                if(savePrefixes==null || System.Array.Exists(savePrefixes,p=>"deck-all".StartsWith(p,System.StringComparison.Ordinal)))
                    File.WriteAllBytes(Path.Combine(folder,kind+"-deck-all.png"),sheet.EncodeToPNG());
                Debug.Log("FESTIVAL_DECKS_OK scenes="+drawn.Count+" distinct="+unique.Count+" hits="+hurts.Count+
                    " restored="+heals.Count+" quiet="+drawn.Count+" vertices="+high+" old="+oldCuts+" recent="+fresh);
            } finally { Destroy(sheet); }
        }
    }
}
#endif
