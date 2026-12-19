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
        // Each bar lists the bass, three notes for the electric piano, and a short
        // answer from the crane machine. MIDI pitches, zero is an eighth-note rest.
        static readonly int[,] BoardwalkSong={
            {41,57,60,64,  0,72, 0,76, 72, 0,69,67},
            {40,55,59,62, 71, 0,69, 0, 67, 0, 0,64},
            {38,53,57,60, 65, 0,69, 0, 72,69, 0,65},
            {36,52,55,59, 67, 0, 0,64, 62, 0,60, 0},
            {41,57,60,64,  0,72, 0,76, 72, 0,69,67},
            {40,55,59,62, 71, 0,74, 0, 79,76, 0,71},
            {38,53,57,60, 69, 0, 0,65, 67,69, 0,72},
            {43,53,59,62, 71, 0, 0, 0, 67, 0, 0, 0},
            {41,57,60,64, 76, 0, 0,72,  0,69, 0,67},
            {40,55,59,62,  0,67,71, 0, 74, 0,71,67},
            {41,57,60,64, 69, 0, 0,72,  0,74,76, 0},
            {43,55,59,62, 79, 0, 0, 0, 74, 0, 0,71},
            {45,55,60,64,  0,72,76, 0, 79,76, 0,72},
            {40,55,59,62,  0,71, 0,67, 74, 0, 0, 0},
            {38,53,57,60, 69, 0,72, 0, 65,69, 0,72},
            {43,53,59,62, 71, 0,67, 0, 62, 0, 0, 0}
        };

        static int ScoreLength => Hz*2*BoardwalkSong.GetLength(0);
        static float Pitch(int midi) => 440f*Mathf.Pow(2,(midi-69)/12f);

        // Short electric piano notes with a bell on the attack. The moving
        // claw shares the same pitches but holds a round carousel-organ tone.
        static void Keys(float[] samples,float start,float hz,float length,float gain,bool organ=false)
        {
            int first=Mathf.RoundToInt(start*Hz),count=Mathf.RoundToInt(length*Hz);
            double a=2*Math.PI*hz/Hz;
            double release=1.0/(Hz*(organ?.083:.041));
            double decay=1,fade=Math.Exp(-(organ?1.6:3.8)/(Hz*length));
            for(int i=0;i<count;i++) {
                double phase=a*i;
                double edge=Math.Min(1,i/(organ?720.0:160))*Math.Min(1,(count-i)*release);
                double wave=organ?
                    .76*Math.Sin(phase)+.21*Math.Sin(phase*2.006)+.13*Math.Sin(phase*3):
                    .79*Math.Sin(phase+.62*decay*Math.Sin(2.003*phase))+.16*Math.Sin(2.012*phase);
                samples[(first+i)%samples.Length]+=(float)(gain*edge*decay*wave);
                decay*=fade;
            }
        }

        static void Backbeat(float[] track,float at)
        {
            // A pair of claps behind a short, dry snare.
            Note(track,at,182,.23f,.34f,1);
            Note(track,at+.008f,510,.11f,.22f,3);
            Note(track,at+.021f,589,.14f,.19f,3);
        }

        static void SongBar(float[] song,float[] kit,int bar)
        {
            float at=bar*2;
            float bass=Pitch(BoardwalkSong[bar,0]);
            bool pickup=(bar&3)==3;
            // Bass and short offbeat chords leave room for the actual hits.
            Keys(song,at,bass,.67f,.39f);
            Keys(song,at+.875f,bass*1.5f,.24f,.21f);
            Keys(song,at+1.125f,bass*2,.41f,.27f);
            if(!pickup) Keys(song,at+1.75f,bass,.21f,.19f);
            for(int i=1;i<=3;i++) {
                float tone=Pitch(BoardwalkSong[bar,i]);
                Keys(song,at+.25f+i*.006f,tone,.49f,.17f);
                Keys(song,at+1.375f+i*.004f,tone,pickup?.64f:.39f,.131f);
            }
            for(int i=0;i<8;i++) {
                int midi=BoardwalkSong[bar,4+i];
                if(midi==0) continue;
                float length=i==7 || BoardwalkSong[bar,i+5]==0?.55f:.27f;
                float tone=Pitch(midi);
                Keys(song,at+.25f*i,tone,length,.36f);
                if(i==0 || i==4) Keys(song,at+.25f*i+.375f,tone,.35f,.067f);
            }

            Note(kit,at,74,.36f,.53f,1);
            Note(kit,at+.875f,79,.28f,.46f,1);
            Note(kit,at+1.25f,74,.34f,.47f,1);
            Backbeat(kit,at+.5f);
            Backbeat(kit,at+1.5f);
            for(int i=0;i<4;i++) Note(kit,at+.25f+i*.5f,918,i==3?.19f:.092f,.155f,3);
            if(pickup) Note(kit,at+1.875f,181,.12f,.27f,1);
        }

        void BuildScore()
        {
            var song=new float[ScoreLength];
            var kit=new float[ScoreLength];
            for(int bar=0;bar<BoardwalkSong.GetLength(0);bar++) SongBar(song,kit,bar);
            tune=Source();
            beat=Source();
            tune.clip=Clip("폐장 5분 전",song);
            beat.clip=Clip("파도랜드",kit);
            tune.loop=beat.loop=true;
            BuildParts();
        }

        static void KioskBar(float[] track,int bar)
        {
            // Short ascending token chimes. Leave a hole on the last beat for the drop.
            float at=bar*2;
            float a=Pitch(BoardwalkSong[bar,1])*2;
            float b=Pitch(BoardwalkSong[bar,3])*2;
            Note(track,at+.125f,a,.28f,.29f);
            Note(track,at+.25f,b,.23f,.25f,2);
            Note(track,at+.75f,b,.22f,.18f);
            if((bar&1)==0) return;
            Note(track,at+1.125f,a,.22f,.25f,2);
            Note(track,at+1.25f,b,.32f,.29f);
            Note(track,at+1.75f,b*1.5f,.28f,.15f);
        }

        static void BumperBar(float[] track,int bar)
        {
            // A pair of short syncopated synth stabs, followed by a turntable brake.
            float at=bar*2;
            for(int i=0;i<2;i++) {
                float t=at+.375f+i;
                float root=Pitch(BoardwalkSong[bar,0]+12);
                Keys(track,t,root,.21f,.35f,true);
                Keys(track,t,root*1.5f,.24f,.17f,true);
                Note(track,t+.25f,root,.18f,.21f,1);
                Note(track,t+.375f,1298,.09f,.17f,3);
            }
            if((bar&1)!=0) VinylBrake(track,at+1.68f,.28f,.21f);
        }

        static void CraneBar(float[] track,int bar)
        {
            // The last prize answers the hook on a small carousel organ.
            float at=bar*2;
            float third=Pitch(BoardwalkSong[bar,1]);
            float color=Pitch(BoardwalkSong[bar,3]);
            Keys(track,at,third,.88f,.256f,true);
            Keys(track,at+.75f,color,.32f,.24f,true);
            Keys(track,at+1,Pitch(BoardwalkSong[bar,2]),.7f,.246f,true);
            if((bar&1)==0) Keys(track,at+1.68f,third*2,.27f,.19f,true);
        }

        void BuildParts()
        {
            string[] names={"매표소 마감","범퍼카 야간권","마지막 한 장","집게 출동"};
            for(int part=0;part<parts.Length;part++) {
                // Six loops start on the same sample. Tails wrap through the next downbeat.
                var track=new float[ScoreLength];
                for(int bar=0;bar<BoardwalkSong.GetLength(0);bar++) {
                    if(part==0) KioskBar(track,bar);
                    else if(part==1) BumperBar(track,bar);
                    else if(part==2) CraneBar(track,bar);
                    else for(int i=0;i<4;i++) {
                        float at=bar*2+i*.5f;
                        Note(track,at,72,.27f,.55f,1);
                        Note(track,at+.18f,115,.18f,.32f,1);
                        if(i%2==1) Note(track,at+.375f,313,.08f,.23f,3);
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
