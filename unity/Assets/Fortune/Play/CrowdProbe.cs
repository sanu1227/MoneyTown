#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckRollCall(bool result)
        {
            var labels=GetComponentsInChildren<UnityEngine.UI.Text>();
            int smallest=int.MaxValue;
            for(int i=0;i<game.Count;i++) {
                string name=(me==i?(result?"나  ":"나  /  "):"")+NameOf(i);
                bool found=false;
                foreach(var label in labels) {
                    if(!label.enabled || label.text!=name) continue;
                    var rect=label.rectTransform.anchoredPosition;
                    if(result && (rect.x<650 || rect.x>820)) continue;
                    var printed=label.cachedTextGenerator;
                    int size=printed.fontSizeUsedForBestFit;
                    CheckThat(printed.lineCount==1 && size>=20,
                        "full nickname on one line "+i+" size="+size+" lines="+printed.lineCount);
                    smallest=Mathf.Min(smallest,size);
                    found=true;
                    break;
                }
                CheckThat(found,"full player name "+i);
                if(!result) continue;
                var area=options.Find(c=>c.Id=="slipWho"+(i+1)).Bounds;
                CheckThat(area.xMin<=593 && area.xMax>=916 && area.yMin>=244 && area.yMax<534,
                    "the face and arrow open the same receipt");
                for(int seat=0;seat<i;seat++)
                    CheckThat(!area.Overlaps(options.Find(c=>c.Id=="slipWho"+(seat+1)).Bounds),"distinct rows");
            }
            Debug.Log("FESTIVAL_FACES_OK count="+game.Count+" result="+result+" fontMin="+smallest);
            Shot((result?"votes-":"seals-")+game.Count);
        }

        // Stress the in-game camera with real draws and movements, and the
        // maximum frequency of four simultaneous six-letter speakers.
        IEnumerator CheckCrowd()
        {
            var end=new WaitForEndOfFrame();
            Application.targetFrameRate=120;
            var names=new[]{"파도랜드단골","대관람차조종","팝콘만열통째","사탕먹고도망"};
            int frames=0,visible=0,overTags=0,overTalk=0,overHit=0,outside=0,tagTag=0,tagHit=0;
            int shown=0,distant=0,compact=0,drums=0,covered=0;
            int nearBody=0,talkBody=0,displaced=0,switched=0,priorStage=-1;
            var below=new bool[4];
            float farDrum=0;
            float maxTail=0,maxOffset=0;
            float longest=0;
            int[] groups={2,3,4,4,4,4,3,4,2};
            int sets=int.TryParse(Arg("crowds"),out int n)?Mathf.Clamp(n,1,24):1;
            for(int k=0;k<groups.Length*sets;k++) {
                priorStage=-1;
                int count=groups[k%groups.Length];
                var heroes=new int[count];
                for(int i=0;i<count;i++) heroes[i]=i;
                var match=new Match(9u+37u*(uint)k,heroes);
                network=true;
                local=null;
                game=match.State;
                room=new Report {Playing=true,State=game,Seats=new Seat[count],Self=me=k%count};
                for(int i=0;i<count;i++) room.Seats[i]=new Seat {Hero=i,Name=names[i],Online=true};
                Go(Page.Game);
                ClearOdds();
                lastPhase=-1;
                coaching=false;
                feedback=k%3;
                while(game.Phase!=Phase.Result) {
                    match.Tick();
                    if(k<3 && game.Stage==0 && game.Phase==Phase.Draw && game.Age==32) {
                        yield return end;
                        CheckRollCall(false);
                    }
                    if(game.Phase!=Phase.Fight) continue;
                    for(int i=0;i<count;i++) {
                        if((game.Now+i*3)%8==0) match.Press(i,1+(i*3+game.Now/8)%8);
                        int voiceGroup=k<groups.Length?i:k%3==0?0:k%3==1?i%2:i;
                        match.React(i,1+(voiceGroup+game.Now/Frame.CheerTicks)%4);
                    }
                    if(game.Now%4!=0) continue;
                    displayAt=Clock+60;
                    yield return end;
                    frames++;
                    int flags=0;
                    bool waiting=game.Cause==Technique.Payback && game.Latest!=null &&
                        game.Now-game.Latest.At>=4+HitBeat.Flight;
                    if(waiting) {
                        drums++;
                        farDrum=Mathf.Max(farDrum,Vector2.Distance(recordRect.center,Body(game.Actor).Chest));
                        if(recordRect.width<=0 || recordRect.Overlaps(numberRect) ||
                            recordRect.yMin<142 || recordRect.yMax>805 || recordRect.xMin<0 || recordRect.xMax>1600) {
                            covered++; flags|=64;
                        }
                    }
                    for(int i=0;i<count;i++) {
                        var box=balloons[i];
                        CheckThat(box.width>0 && box.height>0,"all speakers visible");
                        var tag=nameplates[i];
                        float gap=Vector2.Distance(box.center,tag.center);
                        float dx=Mathf.Max(0,Mathf.Abs(box.center.x-tag.center.x)-(box.width+tag.width)*.5f);
                        float dy=Mathf.Max(0,Mathf.Abs(box.center.y-tag.center.y)-(box.height+tag.height)*.5f);
                        float tail=Mathf.Sqrt(dx*dx+dy*dy);
                        float offset=Mathf.Abs(spots[i].x-tag.center.x);
                        if(offset>90) displaced++;
                        bool low=tag.center.y>spots[i].y-sizes[i]*.46f-lifts[i]*.5f;
                        if(priorStage==game.Stage && below[i]!=low) switched++;
                        below[i]=low;
                        if(box.width<128) compact++;
                        if(tail>maxTail) {
                            if(maxTail<=45 && tail>45) Shot("tail-"+frames);
                            maxTail=tail;
                        }
                        if(offset>maxOffset) {
                            if(maxOffset<=140 && offset>140) Shot("offset-"+frames);
                            maxOffset=offset;
                        }
                        if(gap>longest) longest=gap;
                        if(gap>242) {
                            if(distant==0) Shot("long-tail");
                            distant++;
                        }
                        visible++;
                        if(box.yMin<129 || box.yMax>808 || box.xMin<0 || box.xMax>1600) { outside++; flags|=8; }
                        if(box.Overlaps(numberRect)) { overHit++; flags|=4; }
                        if(waiting && (box.Overlaps(recordRect) || tag.Overlaps(recordRect))) {
                            covered++; flags|=64;
                        }
                        if(nameplates[i].Overlaps(numberRect)) { tagHit++; flags|=16; }
                        for(int j=0;j<count;j++) {
                            var body=PlayerBounds(j);
                            if(tag.Overlaps(body)) { nearBody++; flags|=128; }
                            if(box.Overlaps(body)) { talkBody++; flags|=256; }
                            if(box.Overlaps(nameplates[j])) { overTags++; flags|=1; }
                            if(j>=i) continue;
                            if(box.Overlaps(balloons[j])) { overTalk++; flags|=2; }
                            if(nameplates[i].Overlaps(nameplates[j])) { tagTag++; flags|=32; }
                        }
                    }
                    priorStage=game.Stage;
                    if((flags&~shown)!=0 || frames==1 || frames==125 || frames==126 || frames==193 || frames==237 ||
                        frames==258 || frames==286 || frames==553 || frames==711 || frames==765 || frames==12031 ||
                        frames==62233 || frames==63940) {
                        shown|=flags;
                        Debug.Log("FESTIVAL_CROWD_FRAME n="+frames+" flags="+flags+" players="+count);
                        Shot("case-"+frames);
                    }
                }
                if(k<3) {
                    room.CanRegroup=true;
                    for(int i=0;i<count;i++) {
                        var seat=room.Seats[i];
                        seat.Online=i!=3;
                        seat.Lobby=seat.Online && i%2==0;
                        seat.Ready=seat.Online && !seat.Lobby;
                    }
                    yield return end;
                    CheckRollCall(true);
                    Select("slipWho"+(me+1));
                    yield return end;
                    CheckThat(receiptOpen && receiptSeat==me,"open highlighted player from the expanded row");
                    Select("closeSlip");
                    yield return end;
                }
                if((k+1)%groups.Length==0)
                    Debug.Log("FESTIVAL_CROWD_SET done="+((k+1)/groups.Length)+" frames="+frames+
                        " bubbles="+visible+" collisions="+(overTags+overTalk+overHit+outside+tagTag+tagHit)+
                        " distant="+distant+" centerGap="+longest.ToString("F1"));
            }
            string stats="frames="+frames+" bubbles="+visible+" vsNames="+overTags+" vsSpeech="+overTalk+
                " vsNumbers="+overHit+" bounds="+outside+" nameName="+tagTag+" nameNumber="+tagHit+
                " drums="+drums+" covered="+covered+" farDrum="+farDrum.ToString("F1")+
                " far="+distant+" centerGap="+longest.ToString("F1")+" compact="+compact+
                " tail="+maxTail.ToString("F1")+" offset="+maxOffset.ToString("F1")+
                " displaced="+displaced+" switched="+switched+" tagBody="+nearBody+" speechBody="+talkBody;
            CheckThat(frames>0 && visible>2*frames,"varied exercise");
            CheckThat(overTags+overTalk+overHit+outside+tagTag+tagHit+distant+covered+nearBody+talkBody==0,stats);
            Debug.Log("FESTIVAL_CROWD_OK "+stats);
        }
    }
}
#endif
