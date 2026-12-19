using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        const int Hz=24000;
        const float EffectsGain=.41f,MusicGain=.25f;
        AudioSource tune,beat;
        int musicLevel,effectsLevel;
        static float Slider(int level) => level*level*.01f;
        float EffectVolume => silent?0:EffectsGain*Slider(effectsLevel);
        const int Rush=8,Smack=15,FinishSound=22;
        const int CoinCall=23,DrumCall=24,TigerCall=25,DuetCall=26,BingoCall=DuetCall+Duo.Count;
        const int Mistake=BingoCall+1,WrongMedicine=BingoCall+2,FloorSound=BingoCall+3,FirstChime=BingoCall+4,Voices=9;
        readonly AudioSource[] cues=new AudioSource[Voices];
        readonly float[] cueGain=new float[Voices];
        readonly AudioClip[] tones=new AudioClip[FirstChime+Roster.Cheers.Length];
        int voice;
        float duck,drums;
        readonly System.Random variation=new System.Random(1921);

        AudioSource Source()
        {
            var source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.spatialBlend=0;
            return source;
        }
        static AudioClip Clip(string name,float[] samples)
        {
            for(int i=0;i<samples.Length;i++) samples[i]=Mathf.Clamp(samples[i],-.95f,.95f);
            var clip=AudioClip.Create(name,samples.Length,1,Hz,false);
            clip.SetData(samples,0);
            return clip;
        }

        // Plucked strings, a resonant drumhead and the brass overtones of a small gong.
        static void Note(float[] samples,float start,float hz,float length,float gain,int type=0)
        {
            int first=(int)(start*Hz),count=(int)(length*Hz);
            double scale=2*Math.PI*hz;
            uint seed=11717;
            for(int i=0;i<count;i++) {
                double t=i/(double)Hz, a=t*scale;
                seed=unchecked(1664525u*seed+1013904223u);
                double grit=(seed/(double)uint.MaxValue-.5)*2;
                double wave;
                switch(type) {
                    case 1:
                        wave=Math.Sin(a+6*(1-Math.Exp(-t*55)))+.4*Math.Sin(a*1.56)+grit*.42*Math.Exp(-t*65);
                        break;
                    case 2:
                        wave=.64*Math.Sin(a)+.4*Math.Sin(a*2.72)+.28*Math.Sin(a*4.15)+.11*grit;
                        break;
                    case 3:
                        wave=.6*grit+.7*Math.Sin(a)+.15*Math.Sin(3.1*a);
                        break;
                    default:
                        wave=.8*Math.Sin(a)+.45*Math.Sin(a*2.006)+(.28*Math.Sin(3.02*a)+grit*.12)*Math.Exp(-t*19);
                        break;
                }
                double attack=Math.Min(1,t*500);
                double env=attack*Math.Exp(-t*5/length)*Math.Min(1,(count-i)/120.0);
                samples[(first+i)%samples.Length]+=(float)(wave*env*gain);
            }
        }
        static AudioClip ChimeSound(int cue)
        {
            // Two plucked voices answer one another. Avoid the low thump of
            // contact and the longer, brighter bell used by the bingo card.
            float a=cue==1?784:cue==2?659:cue==3?587:494;
            float b=cue==1?988:cue==2?494:cue==3?880:392;
            var s=new float[Hz*2/5];
            Note(s,0,a,.19f,.31f);
            Note(s,.0625f,b,.29f,.36f);
            Note(s,.0625f,b*.5f,.25f,.20f);
            if(cue==1 || cue==4) Note(s,.125f,a,.17f,.22f);
            return Clip(Roster.Cheers[cue-1]+" 맞장구",s);
        }

        static AudioClip MakeCue(int k)
        {
            if(k>=FirstChime) return ChimeSound(k-FirstChime+1);
            if(k==FloorSound) return LandingSound();
            if(k==Mistake || k==WrongMedicine) return BlunderSound(k);
            if(k==BingoCall) {
                var bells=new float[Hz*3/4];
                Note(bells,.06f,784,.19f,.24f);
                Note(bells,.16f,988,.21f,.23f);
                Note(bells,.26f,1175,.44f,.30f,2);
                return Clip("사고 빙고",bells);
            }
            if(k>=DuetCall) return PairCall(k-DuetCall);
            if(k>=CoinCall) return TechniqueCall(k);
            if(k>=Rush || k==2) return CombatClip(k);
            float[] s=new float[(int)(Hz*(k<2?.23f:k<6?.82f:1.48f))];
            switch(k) {
                case 0: Note(s,0,880,.105f,.33f); Note(s,.05f,1175,.13f,.28f); break;
                case 1: Note(s,0,390,.12f,.26f,3); Note(s,.033f,192,.14f,.31f,1); break;
                case 3: Note(s,0,392,.76f,.51f,2); Note(s,.13f,587,.62f,.22f,2); break;
                case 4:
                    Note(s,0,101,.38f,.46f,1); Note(s,.155f,137,.4f,.43f,1); Note(s,.32f,295,.47f,.53f,2); break;
                case 5:
                    Note(s,0,587,.39f,.39f); Note(s,.07f,880,.44f,.32f); Note(s,.15f,1175,.63f,.35f); break;
                case 6:
                    float[] win={294,392,440,587,880};
                    for(int i=0;i<win.Length;i++) Note(s,i*.139f,win[i],.79f,.40f);
                    Note(s,.56f,294,.9f,.27f,2);
                    break;
                case 7:
                    Note(s,0,392,.47f,.43f); Note(s,.22f,294,.41f,.43f);
                    Note(s,.44f,220,.67f,.39f); Note(s,.78f,98,.62f,.55f,1); break;
            }
            return Clip("장단 "+k,s);
        }
        void BuildSounds()
        {
            for(int i=0;i<cues.Length;i++) cues[i]=Source();
            for(int i=0;i<tones.Length;i++) tones[i]=MakeCue(i);
            const float step=.125f;
            float[] song=new float[Hz*16], percussion=new float[Hz*16];
            var notes=ScaleNotes;
            var figure=MarketMotif;
            for(int bar=0;bar<8;bar++) {
                int pos=bar*16;
                for(int j=0;j<4;j++) {
                    int f=figure[bar*4+j];
                    float at=(pos+j*4+(j==1?1:0))*step;
                    Note(song,at,notes[f],j==3?.81f:.59f,.32f);
                    Note(song,at+.11f,notes[f]*.5f,.74f,.13f);
                    if(j==2 || (j==3 && bar%2==0)) Note(song,at+.24f,notes[f+2],.32f,.22f);
                }
                Note(song,pos*step,notes[figure[bar*4]]*.5f,1.31f,.29f);
                foreach(int i in new[]{0,5,8,11,14}) Note(percussion,(pos+i)*step,i==0?91:139,.334f,.49f,1);
                foreach(int i in new[]{2,4,7,10,12,15}) Note(percussion,(pos+i)*step,336,.103f,.22f,3);
                if(bar%2==0) Note(percussion,pos*step,618,.76f,.20f,2);
            }
            tune=Source();
            beat=Source();
            tune.clip=Clip("파도랜드",song);
            beat.clip=Clip("마지막 한 장",percussion);
            tune.loop=beat.loop=true;
            BuildParts();
            silent=PlayerPrefs.GetInt("festival.quiet",0)!=0;
            musicLevel=Mathf.Clamp(PlayerPrefs.GetInt("festival.music",10),0,10);
            effectsLevel=Mathf.Clamp(PlayerPrefs.GetInt("festival.effects",10),0,10);
            SetVolume();
            double when=AudioSettings.dspTime+.09;
            tune.PlayScheduled(when);
            beat.PlayScheduled(when);
            foreach(var part in parts) part.PlayScheduled(when);
        }
        void Tone(int index,float gain=1,float pitch=1,float pan=0)
        {
            if(silent || effectsLevel==0) return;
            int channel=voice++%Voices;
            var speaker=cues[channel];
            cueGain[channel]=gain;
            speaker.panStereo=pan;
            bool vary=index<=2 || (index>=Rush && index<FirstChime);
            speaker.pitch=pitch*(vary?.955f+.09f*(float)variation.NextDouble():1);
            speaker.volume=EffectVolume*gain;
            speaker.clip=tones[index];
            speaker.Play();
#if FESTIVAL_PROBE
            if(index>=FirstChime) chimesPlayed++;
            WriteCue(speaker,index);
#endif
            if(index==6 || index==7) duck=1.15f;
            else if(index==FinishSound) duck=.7f;
            else if(index==2 || index==WrongMedicine || (index>=3 && index<=5)) duck=Mathf.Max(duck,.42f);
            else if(index>=Smack && index<FirstChime) duck=Mathf.Max(duck,.19f);
        }
        void SetVolume()
        {
            for(int i=0;i<Voices;i++) cues[i].volume=EffectVolume*cueGain[i];
            Soundtrack();
        }
        void AdjustAudio(string id)
        {
            int delta=id.EndsWith("Up",System.StringComparison.Ordinal)?1:-1;
            if(id=="mute") silent=!silent;
            else if(id.StartsWith("music",System.StringComparison.Ordinal)) musicLevel=Mathf.Clamp(musicLevel+delta,0,10);
            else effectsLevel=Mathf.Clamp(effectsLevel+delta,0,10);
            PlayerPrefs.SetInt("festival.quiet",silent?1:0);
            PlayerPrefs.SetInt("festival.music",musicLevel);
            PlayerPrefs.SetInt("festival.effects",effectsLevel);
            SetVolume();
            if(id=="mute" || id.StartsWith("effects",System.StringComparison.Ordinal)) Tone(0);
        }
    }
}
