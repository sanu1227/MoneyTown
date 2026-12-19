using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static AudioClip TicketSound(int id)
        {
            var cue=(Surprise)(id-RevealCue);
            float duration=id<RevealCue?.45f:cue==Surprise.Normal?.24f:cue==Surprise.Ride?.73f:cue==Surprise.Gold?5.3f:cue==Surprise.Black?2.75f:1.53f;
            var samples=new float[(int)(duration*Hz)];
            if(id==PunchCue) {
                Note(samples,0,103,.19f,.48f,1);
                Note(samples,.015f,711,.061f,.31f,3);
                Note(samples,.058f,434,.11f,.24f,1);
                Note(samples,.072f,1320,.21f,.13f,2);
            } else if(id==DealCue) {
                for(int i=0;i<4;i++) Note(samples,i*.029f,888+i*144,.076f,.19f,3);
                Note(samples,.12f,659,.19f,.20f);
            } else if(id==SpinCue) {
                for(int i=0;i<6;i++) {
                    float time=i*(.026f+.006f*i);
                    Note(samples,time,1060-78*i,.051f,.26f,2);
                    Note(samples,time,169+32*i,.057f,.24f,1);
                }
            } else if(cue==Surprise.Normal) {
                Note(samples,0,317,.14f,.28f,1);
                Note(samples,.024f,880,.203f,.21f);
            } else if(cue==Surprise.Lucky) {
                int[] notes={392,494,587,784,988,1175,1568};
                for(int i=0;i<notes.Length;i++) Note(samples,i*.073f,notes[i],.48f,.293f,i==6?2:0);
                Note(samples,.45f,196,.74f,.31f,1);
                Tambourine(samples,.48f,770,.19f);
                Note(samples,.77f,1976,.52f,.18f,2);
            } else if(cue==Surprise.Unlucky) {
                Note(samples,0,63,.58f,.43f,1);
                VinylBrake(samples,.03f,.53f,.28f);
                for(int i=0;i<3;i++) {
                    float f=278-i*46;
                    Note(samples,.44f+i*.19f,f,.47f,.34f);
                    Note(samples,.44f+i*.19f,1.04f*f,.38f,.16f,3);
                }
                Note(samples,.86f,76,.63f,.38f,1);
            } else if(cue==Surprise.Gold) {
                // Receipt printer, ascending calliope, a pause for the reveal,
                // then an awkward question and a tiny cash-drawer bell.
                for(int i=0;i<6;i++) {
                    Note(samples,i*.068f,182+27*i,.071f,.19f,3);
                    Note(samples,i*.068f,1328+67*i,.077f,.095f,2);
                }
                int[] notes={330,415,494,659,830,988,1318};
                for(int i=0;i<notes.Length;i++) {
                    float time=.49f+i*.101f;
                    Note(samples,time,notes[i],.39f,.22f);
                    Note(samples,time,notes[i]*.5f,.28f,.10f,1);
                }
                Note(samples,1.61f,98,.7f,.40f,1);
                Note(samples,1.63f,988,1.39f,.19f,2);
                Tambourine(samples,1.66f,1137,.16f);
                Whistle(samples,2.62f,618,.47f,.18f);
                Pop(samples,3.32f,286,.27f);
                Note(samples,3.86f,1661,1.16f,.14f,2);
                Note(samples,3.93f,1325,1.2f,.11f,2);
            } else if(cue==Surprise.Black) {
                VinylBrake(samples,0,.48f,.22f);
                for(int i=0;i<5;i++) Note(samples,.38f+i*.094f,275+i*110,.34f,.24f,2);
                Note(samples,1.04f,74,.87f,.42f,1);
                Note(samples,1.1f,884,1.28f,.21f,2);
                Note(samples,1.34f,875,1.08f,.15f,3);
                Pop(samples,2.1f,316,.25f);
            } else if(cue==Surprise.Odd) {
                for(int i=0;i<6;i++) Pop(samples,i*.107f,i%2==0?412+i*32:1066-i*34,.32f);
                Whistle(samples,.65f,484,.54f,.25f);
                Note(samples,1.03f,224,.32f,.36f,1);
            } else {
                Note(samples,0,164,.32f,.35f,1);
                Note(samples,.063f,740,.31f,.27f,2);
                Note(samples,.214f,554,.45f,.28f,2);
                Note(samples,.232f,277,.34f,.23f);
            }
            return Clip("추첨 "+(id-PunchCue),samples);
        }
    }
}
