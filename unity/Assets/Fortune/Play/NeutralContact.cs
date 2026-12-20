using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // A tether, not a stream of sweets. An absorbed attack, a full
        // recovery and a status change don't add a single HP.
        void NeutralPath(HitBeat beat,Vector2 from,Vector2 to)
        {
            if(beat.Motion>=4 || beat.FlightProgress<=0) return;
            float travel=beat.FlightProgress,bend=PathBend(beat,from,to);
            Vector2 tip=Vector2.Lerp(from,to,travel)+Vector2.down*(.5f*bend*Hop(travel));
            Vector2 mid=Vector2.Lerp(from,(from+to)*.5f+Vector2.down*bend,travel);
            float opacity=1-Smooth(beat.Motion/4);
            ui.Stroke(from,mid,tip,12,Ink,opacity);
            ui.Stroke(from,mid,tip,6,Milk,opacity);
        }

        static int ZeroInk(FloorSignal sign) =>
            sign==FloorSignal.Full?Milk:sign==FloorSignal.Trigger?Sun:sign==FloorSignal.Cancel?0xffb1c4:0x90dfff;

        void NeutralBadge(FloorSignal sign,string text,float x,float y,float opacity)
        {
            int ink=ZeroInk(sign);
            ui.Box(x-71,y-31,142,62,Ink,8,opacity);
            ui.Box(x-66,y-26,132,52,ink,7,opacity);
            ui.Box(x-61,y-22,38,44,Ink,5,opacity);
            var p=new Vector2(x-42,y);
            switch(sign) {
                case FloorSignal.Full:
                    ui.Box(p.x-11,p.y-4,22,8,ink,0,opacity);
                    break;
                case FloorSignal.Stop:
                    for(int i=-1;i<=1;i+=2) ui.Box(p.x+i*7-3,p.y-12,6,24,ink,0,opacity);
                    break;
                case FloorSignal.Cancel:
                    for(int i=-1;i<=1;i+=2) ui.Box(p.x-14,p.y-3,28,6,ink,0,opacity,45*i);
                    break;
                default:
                    for(int i=0;i<3;i++) ui.Box(p.x-14,p.y-3,28,6,ink,0,opacity,60*i);
                    break;
            }
            ui.Words(text,x-24,y-24,85,45,33,Ink,opacity:opacity);
        }

        static int NeutralIndex(FloorSignal sign) => sign==FloorSignal.Stop?0:sign==FloorSignal.Cancel?1:
            sign==FloorSignal.Trigger?2:3;

        static AudioClip NeutralCue(int i)
        {
            var s=new float[Hz/3];
            if(i==0) {
                Note(s,0,338,.12f,.35f,1);
                Note(s,.006f,1216,.24f,.28f,2);
                Note(s,.017f,1744,.15f,.17f,2);
                return Clip("방패 튕김",s);
            }
            if(i==1) {
                Note(s,0,846,.064f,.30f,3);
                Note(s,.026f,447,.085f,.34f,3);
                Note(s,.075f,207,.113f,.29f,1);
                return Clip("테이프 끊김",s);
            }
            if(i==2) {
                Note(s,0,290,.048f,.32f,1);
                Note(s,.025f,929,.16f,.28f,2);
                Note(s,.091f,929,.14f,.24f,2);
                return Clip("효과 스위치",s);
            }
            Note(s,0,440,.12f,.32f,1);
            Note(s,.08f,440,.12f,.24f,1);
            return Clip("빈 통",s);
        }
    }
}
