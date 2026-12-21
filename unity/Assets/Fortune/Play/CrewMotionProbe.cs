#if FESTIVAL_PROBE
using System.Collections;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void CheckPoseMap()
        {
            int count=0;
            foreach(int hero in new[]{0,1,2,3})
            foreach(int pose in new[]{0,4,2,5})
            foreach(int degrees in new[]{-12,8})
            foreach(bool left in new[]{true,false})
            foreach(float size in new[]{95f,124f,172f}) {
                var f=new Figure { Ground=new Vector2(800,466),Left=left,Tilt=degrees,Pose=pose,Size=size };
                var map=new PoseMap(f,hero);
                var marks=Marks(hero,pose);
                var crop=PoseFrame.At(PoseFrame.CrewSheet(hero,pose),PoseFrame.CrewCell(hero,pose));
                bool flip=hero==3 && pose==0?!left:left;
                float scale=size/PoseFrame.Cell;
                var center=new Vector2((crop.Left+crop.Right)*.5f,(crop.Top+crop.Bottom)*.5f);
                Vector2 CanvasPoint(Vector2 pixel)
                {
                    var delta=(pixel-center)*scale;
                    var rotated=Quaternion.Euler(0,0,degrees)*new Vector3(flip?-delta.x:delta.x,-delta.y);
                    return f.Ground+new Vector2(rotated.x,-rotated.y-f.Lift+(center.y-crop.Ground)*scale);
                }
                foreach(var mark in new[]{marks.Back,marks.Front,marks.Tip})
                    CheckThat(mark.x>=crop.Left && mark.x<=crop.Right && mark.y>=crop.Top && mark.y<=crop.Bottom,
                        "pose anchor on drawing "+hero+"/"+pose);
                PlantFoot(ref f,hero);
                var foot=CanvasPoint(marks.Back).y>=CanvasPoint(marks.Front).y?marks.Back:marks.Front;
                var actual=CanvasPoint(foot);
                CheckThat(Mathf.Abs(actual.y-466)<.01f && Mathf.Abs(actual.x-800-map.FlatX(foot))<.01f,
                    "shoe planted "+hero+"/"+pose);
                CheckThat(Vector2.Distance(CanvasPoint(marks.Tip),WeaponPoint(f,hero))<.01f,"prop tip matches print");
                count++;
            }
            Debug.Log("FESTIVAL_FOOTING_OK poses="+count);
        }

        IEnumerator CheckCrewMotion()
        {
            CheckPoseMap();
            var end=new WaitForEndOfFrame();
            int seen=0;
            nightMode=bossTrial=false;
            selected=0; feedback=2; shiftLevel=0;
            for(uint seed=1;seed<14 && seen!=15;seed++) {
                Practice(seed);
                displayAt=Clock+90;
                int guard=20000;
                while(game.Phase!=Phase.Result && --guard>0 && seen!=15) {
                    StepPractice(local);
                    var h=game.Latest;
                    if(!InFight || h==null || h.Partner>=0 || h.From<0 || h.To==h.From ||
                        h.Delta>=0 || h.At!=game.Now || h.Cause==Technique.Overtime) continue;
                    int seat=h.From,hero=game.Players[seat].Hero;
                    if((seen&(1<<hero))!=0) continue;
                    int frames=0;
                    for(int age=0;age<=7;age++) {
                        if(age>0) StepPractice(local);
                        if(game.Latest!=h || !InFight) break;
                        if(age!=0 && age!=2 && age!=7) continue;
                        int before=game.Now;
                        yield return end;
                        var figure=cast[seat];
                        int expected=age==0?4:age==2?2:5;
                        CheckThat(game.Now==before && figure.Pose==expected,"brace, strike, recover "+hero+"/"+age+" got "+figure.Pose);
                        Vector2 tip=WeaponPoint(figure,hero);
                        CheckThat(tip.x>=0 && tip.x<1600 && tip.y>80 && tip.y<800,"onstage weapon "+hero+"/"+age);
                        if(age==2) CheckThat(figure.Left?tip.x<figure.Ground.x:tip.x>figure.Ground.x,"strike direction "+hero);
                        Shot("motion"+hero+"-"+age);
                        frames++;
                    }
                    if(frames==3) seen|=1<<hero;
                }
            }
            CheckThat(seen==15,"all crew reach follow-through "+seen);
            Debug.Log("FESTIVAL_CREW_MOTION_OK heroes=4 poses=12");
        }
    }
}
#endif
