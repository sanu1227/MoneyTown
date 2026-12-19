using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // All parts run from one audio clock. Silent parts stay on the same beat during a scene change.
        const int Urgent=3;
        readonly AudioSource[] parts=new AudioSource[4];
        readonly float[] levels=new float[4];
        bool closeFinish;
        float backing=1;
        static readonly float[] ScaleNotes={196,220,294,330,392,440,587,659,784};
        static readonly int[] MarketMotif={
            2,4,5,4, 2,1,0,1, 2,2,4,6, 5,4,2,1,
            4,5,6,5, 4,2,4,1, 2,0,1,2, 4,1,2,2
        };

        // A short scoop, a steady reed tone, then a little vibrato at the end of the breath.
        static void Reed(float[] samples,float start,float hz,float seconds)
        {
            int first=(int)(start*Hz),count=(int)(seconds*Hz);
            double phase=0;
            for(int i=0;i<count;i++) {
                double t=i/(double)Hz;
                double bend=1-.095*Math.Exp(-t*53)+.009*Math.Sin(2*Math.PI*5.7*t)*Math.Min(1,t*5);
                phase+=2*Math.PI*hz*bend/Hz;
                double reed=Math.Sin(phase)+.25*Math.Sin(phase*2)+.34*Math.Sin(phase*3)+.09*Math.Sin(phase*5);
                double breath=Math.Min(1,t*23)*Math.Min(1,(count-i)/(.096*Hz))*(.7+.3*Math.Exp(-t*8));
                samples[(first+i)%samples.Length]+=(float)(.159*breath*reed);
            }
        }

        void BuildParts()
        {
            string[] names={"매표소 마감","범퍼카 야간권","마지막 한 장","집게 출동"};
            for(int part=0;part<parts.Length;part++) {
                // Each phrase lasts eight 4/4 bars at 120 bpm. Wrap the tails at sample zero.
                var track=new float[Hz*16];
                for(int bar=0;bar<8;bar++) {
                    float at=bar*2;
                    int first=bar*4;
                    float root=ScaleNotes[MarketMotif[first]];
                    if(part==0) {
                        // A pair of high coin strokes answer the strings on the offbeats.
                        Note(track,at+.375f,root*2,.25f,.29f,2);
                        Note(track,at+.50f,root*3,.16f,.20f,2);
                        if(bar%2==1) {
                            Note(track,at+1.375f,root*3,.11f,.15f,2);
                            Note(track,at+1.625f,root*2,.18f,.21f,2);
                            Note(track,at+1.875f,root,.31f,.29f);
                        }
                    } else if(part==1) {
                        // The answering drum lands behind the downbeat, with a rim roll every second bar.
                        Note(track,at+.25f,185,.22f,.55f,1);
                        Note(track,at+.75f,93,.42f,.47f,1);
                        Note(track,at+1.25f,160,.24f,.45f,1);
                        if(bar%2==1)
                            for(int j=0;j<5;j++) Note(track,at+1.5f+j*.09375f,238,.12f,.17f+.055f*j,3);
                    } else if(part==2) {
                        // Leave alternate bars open, so the final and its announcements have room to breathe.
                        if(bar%2==0) {
                            Reed(track,at,root,.67f);
                            Reed(track,at+.75f,ScaleNotes[MarketMotif[first+1]],.24f);
                            Reed(track,at+1,ScaleNotes[MarketMotif[first+2]],.64f);
                        } else Reed(track,at+.25f,root,.59f);
                    } else for(int i=0;i<4;i++) {
                        Note(track,at+i*.5f,72,.27f,.59f,1);
                        Note(track,at+i*.5f+.18f,115,.18f,.32f,1);
                        if(i%2==1) Note(track,at+i*.5f+.375f,313,.08f,.23f,3);
                    }
                }
                parts[part]=Source();
                parts[part].clip=Clip(names[part],track);
                parts[part].loop=true;
            }
        }

        static bool CloseScore(bool wasClose,int team,int teamMax,int opponent,int opponentMax)
        {
            int threshold=wasClose?35:25;
            return team*100<=teamMax*threshold || opponent*100<=opponentMax*threshold;
        }

        void Soundtrack()
        {
            float dt=Time.unscaledDeltaTime;
#if FESTIVAL_PROBE
            if(movieFrame>=0) dt=1f/MovieFps;
#endif
            // The server may have switched to Replay while the finishing blow is still in the air.
            bool flight=page==Page.Game && game!=null && game.Phase==Phase.Replay && screenView==null &&
                Present-game.Since<HitBeat.Flight;
            bool active=!menu && (InFight || flight);
            if(active) {
                var visible=new HitBeat(game,Present);
                closeFinish=CloseScore(closeFinish,visible.Team,game.MaxTeam,visible.Enemy,game.MaxEnemy);
            } else if(!InFight) closeFinish=false;
            bool urgent=active && closeFinish;
            float intensity=active?(game.Stage==2?.92f:.65f):0;
            drums=Mathf.MoveTowards(drums,intensity,dt*1.8f);
            duck=Mathf.Max(0,duck-dt);
            float target=menu?.29f:1-.54f*Mathf.Clamp01(duck*4);
            backing=Mathf.Lerp(backing,target,1-Mathf.Exp(-dt*(backing>target?41:7)));
            float bed=silent?0:MusicGain*Slider(musicLevel)*backing;
            tune.volume=bed;
            beat.volume=bed*drums;
            for(int i=0;i<parts.Length;i++) {
                bool playing=i==Urgent?urgent:active && i==game.Stage;
                float weight=playing?(i==Urgent?.9f:i==2?1:1.1f):0;
                levels[i]=Mathf.MoveTowards(levels[i],weight,dt*1.95f);
                parts[i].volume=bed*levels[i];
            }
        }
    }
}
