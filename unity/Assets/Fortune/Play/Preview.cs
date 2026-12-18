#if FESTIVAL_PROBE
using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const int MovieFps=30, TotalFrames=28*MovieFps;
        int movieFrame=-1;
        float[][] sounds;
        float[] mix;

        // Export the very same generated clips at the instant the game plays each cue. AudioListener
        // stays muted on the test PC. No microphone, Windows audio session or desktop is captured.
        void WriteCue(AudioSource player,int index)
        {
            if(movieFrame<0) return;
            var samples=sounds[index];
            int offset=movieFrame*Hz/MovieFps;
            for(int j=0;offset+j<mix.Length && j*player.pitch<samples.Length-1;j++) {
                float sample=j*player.pitch;
                int baseIndex=(int)sample;
                mix[offset+j]+=player.volume*Mathf.Lerp(samples[baseIndex],samples[baseIndex+1],sample-baseIndex);
            }
        }
        static float[] ReadMono(AudioClip clip)
        {
            float[] samples=new float[clip.samples];
            if(!clip.GetData(samples,0)) throw new InvalidDataException(clip.name);
            return samples;
        }
        void WriteBed(float[] melody,float[] rhythm)
        {
            for(int n=movieFrame*Hz/MovieFps;n<(movieFrame+1)*Hz/MovieFps;n++) {
                int phase=n%melody.Length;
                mix[n]+=melody[phase]*tune.volume+rhythm[phase]*beat.volume;
            }
        }
        void SaveMix()
        {
            using var w=new BinaryWriter(File.Create(Path.Combine(folder,"sound.wav")));
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36+mix.Length*2);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(Hz);
            w.Write(Hz*2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(mix.Length*2);
            for(int i=0;i<mix.Length;i++) {
                float tail=Mathf.Clamp01((mix.Length-i)/(.38f*Hz));
                w.Write((short)Mathf.RoundToInt(32767*Mathf.Clamp(mix[i]*tail,-1,1)));
            }
        }

        IEnumerator RecordPreview()
        {
            var frameEnd=new WaitForEndOfFrame();
            Directory.CreateDirectory(Path.Combine(folder,"frames"));
            uint seed=FindSeed(true);
            var locate=new Match(seed,0,1,2,3);
            int lastIntro=0,peony=0;
            while(locate.State.Phase!=Phase.Result) {
                locate.Tick();
                var s=locate.State;
                if(s.Stage!=2) continue;
                if(s.Phase==Phase.Draw) lastIntro=s.Since;
                if(s.Latest is Impact h && h.From==0 && h.To==-1 && h.Delta>0) peony=h.At;
            }
            int finish=locate.State.Now, replay=finish-Frame.ReplayTicks;
            int action=Math.Max(lastIntro+Frame.IntroTicks,Math.Min(peony-6*Frame.Rate,replay-13*Frame.Rate));
            CheckThat(peony>action && peony<action+13*Frame.Rate && action+13*Frame.Rate<=replay,"highlight timing");
            silent=false;
            SetVolume();
            sounds=Array.ConvertAll(tones,ReadMono);
            mix=new float[TotalFrames*Hz/MovieFps];
            var melody=ReadMono(tune.clip);
            var rhythm=ReadMono(beat.clip);
            PracticeRate=0;
            Debug.Log("FESTIVAL_PREVIEW "+seed+" intro "+lastIntro+" fight "+action+" peony "+peony+" replay "+replay);
            // Normal-speed extracts from one match. The only cuts skip two earlier rounds
            // and uneventful time around the highlight. No HP or randomness is edited.
            for(movieFrame=0;movieFrame<TotalFrames;movieFrame++) {
                int n=movieFrame;
                if(n==45) Select("solo");
                if(n==120) Select("continue");
                if(n==131) Select("hero1");
                if(n==143) Select("hero2");
                if(n==155) Select("hero3");
                if(n==167) Select("hero0");
                if(n==180) Practice(seed);
                if(n>=180) {
                    int start=n<258?180:n<648?258:n<750?648:750;
                    int first=n<258?lastIntro+56:n<648?action:n<750?replay:finish;
                    float exact=first+(n-start)*(float)Frame.Rate/MovieFps;
                    int at=Math.Min(finish,(int)exact);
                    while(game.Now<at) local.Tick();
                    displayAt=Clock-(exact-(int)exact)/Frame.Rate;
                    if(n>=258 && n<648 && (n-258)%17==0) TryPlay(1+((n-258)/17)%8);
                }
                yield return frameEnd;
                CheckThat(!menu,"preview interrupted");
                Shot("shot"+n.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            SaveMix();
            CheckThat(game.Phase==Phase.Result && game.Won,"preview reached actual result");
        }
    }
}
#endif
