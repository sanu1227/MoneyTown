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
        const int Mistake=BingoCall+1,WrongMedicine=BingoCall+2,CareCue=BingoCall+3;
        const int SkidCue=CareCue+1,FirstShoe=SkidCue+1,NeutralFloor=FirstShoe+4,FirstRivalFloor=NeutralFloor+1;
        const int FirstToyFloor=FirstRivalFloor+3,CapsuleCue=FirstToyFloor+(int)MaterialHit.Count;
        const int BrakeCue=CapsuleCue+1,FirstChime=BrakeCue+1,Voices=9;
        readonly AudioSource[] cues=new AudioSource[Voices];
        readonly float[] cueGain=new float[Voices];
        static readonly int PunchCue=FirstChime+Roster.Cheers.Length, DealCue=PunchCue+1,
            SpinCue=DealCue+1, RevealCue=SpinCue+1, FirstRideCue=RevealCue+TurnTable.Categories.Length,
            FirstBootCue=FirstRideCue+NightStunt.Props.Length, FirstSignalCue=FirstBootCue+NightMix.Soles.Length,
            FirstCaseCue=FirstSignalCue+SignalTicket.Count, FirstRoadCue=FirstCaseCue+5, FirstStampCue=FirstRoadCue+6,
            FirstBandCue=FirstStampCue+ClauseTicket.Count, BandCues=7, FirstNeutralCue=FirstBandCue+BandCues,
            FirstClapCue=FirstNeutralCue+4, FirstBagCue=FirstClapCue+NightTandem.Results,
            FirstRescueCue=FirstBagCue+NightBonus.Weights.Length,
            FirstCupCue=FirstRescueCue+NightRescue.Weights.Length;
        static readonly int FirstCharmCue=FirstCupCue+NightFizz.Weights.Length;
        static readonly int FirstCourtCue=FirstCharmCue+NightCharm.Win.Length;
        static readonly int FirstKickCue=FirstCourtCue+NightDodge.Loose.Length;
        static readonly int FirstTuneCue=FirstKickCue+NightKick.Outcomes;
        static readonly int FirstGestureCue=FirstTuneCue+NightTune.Outcomes;
        static readonly int FirstSealCue=FirstGestureCue+12;
        static readonly int FirstMaterialCue=FirstSealCue+Roster.Seals.Length;
        static readonly int FirstPartCue=FirstMaterialCue+(int)MaterialHit.Count;
        static readonly int FirstBodyCue=FirstPartCue+NightCatalog.Families;
        static readonly int SplitCue=FirstBodyCue+RivalResponse.Profiles.Length;
        static readonly int SpringCue=SplitCue+1;
        static readonly int LoopCue=SpringCue+1;
        static readonly int VerdictPunchCue=LoopCue+1,ClockOutCue=VerdictPunchCue+1,DismissalCue=VerdictPunchCue+2,CoinDropCue=VerdictPunchCue+3;
        static readonly int FirstStubCue=CoinDropCue+1;
        static readonly int MissLeadCue=FirstStubCue+3,MissReplyCue=MissLeadCue+1;
        static readonly int FireworkCue=MissReplyCue+1,BlackoutCue=FireworkCue+1;
        static readonly int FirstDuetAnswer=BlackoutCue+1;
        readonly AudioClip[] tones=new AudioClip[FirstDuetAnswer+Duo.Count];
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
            // Keep layered hits intact. Trimming individual peaks flattens the transient.
            float peak=0;
            for(int i=0;i<samples.Length;i++) peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
            if(peak>.9f) {
                float gain=.9f/peak;
                for(int i=0;i<samples.Length;i++) samples[i]*=gain;
#if FESTIVAL_PROBE
                Debug.Log("FESTIVAL_CUE_GAIN "+name+" peak="+peak+" gain="+gain);
#endif
            }
            var clip=AudioClip.Create(name,samples.Length,1,Hz,false);
            clip.SetData(samples,0);
            return clip;
        }

        // Short pluck, drum head, metallic jingle or noise burst.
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
            if(k>=FirstDuetAnswer) return DuetAnswer(k-FirstDuetAnswer);
            if(k==FireworkCue || k==BlackoutCue) return LightTail(k==FireworkCue);
            if(k==MissLeadCue || k==MissReplyCue) return ReactionSound(k);
            if(k>=FirstStubCue) return StubSound(k-FirstStubCue+1);
            if(k>=VerdictPunchCue) return VerdictSound(k);
            if(k==LoopCue) return LoopSound();
            if(k==SpringCue) return SpringSound();
            if(k==SplitCue) return TearSound();
            if(k>=FirstBodyCue) return CombatClip(2,k-FirstBodyCue);
            if(k>=FirstPartCue) return PartTap(k-FirstPartCue);
            if(k>=FirstMaterialCue) return MaterialCue((MaterialHit)(k-FirstMaterialCue));
            if(k>=FirstSealCue) return SealSound(k-FirstSealCue);
            if(k>=FirstGestureCue) return GestureAir((k-FirstGestureCue)%4,6+(k-FirstGestureCue)/4);
            if(k>=FirstTuneCue) return TuneCue(k-FirstTuneCue);
            if(k>=FirstKickCue) return KickCue(k-FirstKickCue);
            if(k>=FirstCourtCue) return CourtCue(k-FirstCourtCue);
            if(k>=FirstCharmCue) return CharmCue(k-FirstCharmCue);
            if(k>=FirstCupCue) return PourCue(k-FirstCupCue);
            if(k>=FirstRescueCue) return RescueCue(k-FirstRescueCue);
            if(k>=FirstBagCue) return BagCue(k-FirstBagCue);
            if(k>=FirstClapCue) return ClapperCue(k-FirstClapCue);
            if(k>=FirstNeutralCue) return NeutralCue(k-FirstNeutralCue);
            if(k>=FirstBandCue) return BandJingle(k-FirstBandCue);
            if(k>=FirstStampCue) return StampCue(k-FirstStampCue);
            if(k>=FirstRoadCue) return RoadSound(k-FirstRoadCue);
            if(k>=FirstCaseCue) return CaseSound(k-FirstCaseCue);
            if(k>=FirstSignalCue) return BroadcastSound(k-FirstSignalCue);
            if(k>=FirstBootCue) return BootSound(k-FirstBootCue);
            if(k>=FirstRideCue) return BoardingSound(k-FirstRideCue);
            if(k>=PunchCue) return TicketSound(k);
            if(k>=FirstChime) return ChimeSound(k-FirstChime+1);
            if(k==CapsuleCue) return CapsuleCall();
            if(k==BrakeCue) return RecordCall();
            if(k>=NeutralFloor && k<CapsuleCue) return LandingSound(k-FirstRivalFloor);
            if(k>=FirstShoe && k<NeutralFloor) return LandingSound(-1,k-FirstShoe);
            if(k==SkidCue) return ShoeBrake();
            if(k==Mistake || k==WrongMedicine || k==CareCue) return ReactionSound(k);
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
                case 3:
                    Keys(s,0,659,.29f,.41f); Keys(s,.078125f,784,.37f,.37f);
                    Keys(s,.15625f,1047,.61f,.42f); break;
                case 4:
                    Note(s,0,101,.38f,.46f,1); Note(s,.155f,137,.4f,.43f,1);
                    Keys(s,.32f,392,.35f,.36f,true); Keys(s,.32f,784,.45f,.38f,true); break;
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
            return Clip("경기 "+k,s);
        }
        void BuildSounds()
        {
            for(int i=0;i<cues.Length;i++) cues[i]=Source();
            for(int i=0;i<tones.Length;i++) tones[i]=MakeCue(i);
            BuildScore();
            silent=PlayerPrefs.GetInt("festival.quiet",0)!=0;
            musicLevel=Mathf.Clamp(PlayerPrefs.GetInt("festival.music",10),0,10);
            effectsLevel=Mathf.Clamp(PlayerPrefs.GetInt("festival.effects",10),0,10);
            SetVolume();
            double when=AudioSettings.dspTime+.09;
            tune.PlayScheduled(when);
            beat.PlayScheduled(when);
            foreach(var part in parts) part.PlayScheduled(when);
        }
        float VaryPitch(float pitch) => pitch*(.955f+.09f*(float)variation.NextDouble());
        void Tone(int index,float gain=1,float pitch=1,float pan=0)
        {
            if(silent || effectsLevel==0) return;
            int channel=voice++%Voices;
            var speaker=cues[channel];
            cueGain[channel]=gain;
            speaker.panStereo=pan;
            bool vary=index<=2 || index==LoopCue || (index>=Rush && index<FirstChime && index!=CareCue && index!=WrongMedicine) || (index>=FirstMaterialCue && index<SplitCue);
            // Preserve the timing of the short heel and prop accents.
            if(index>=FirstShoe && index<NeutralFloor) vary=false;
            speaker.pitch=vary?VaryPitch(pitch):pitch;
            speaker.volume=EffectVolume*gain;
            speaker.clip=tones[index];
            speaker.Play();
#if FESTIVAL_PROBE
            if(index>=FirstChime && index<PunchCue) chimesPlayed++;
            WriteCue(speaker,index);
#endif
            if(index>=FirstStubCue) return; // Music already follows the direct hit.
            if(index==SkidCue || index==SplitCue || index==SpringCue || (index>=FirstGestureCue && index<FirstSealCue)) return; // Quiet motion cues leave music alone.
            if(index==LoopCue) duck=Mathf.Max(duck,.19f);
            else if(index>=FirstBodyCue) duck=Mathf.Max(duck,.42f);
            else if(index>=FirstNeutralCue) duck=Mathf.Max(duck,.16f);
            else if(index>=FirstRideCue) duck=Mathf.Max(duck,.57f);
            else if(index>RevealCue) duck=Mathf.Max(duck,index==RevealCue+(int)Surprise.Clause?2.8f:index==RevealCue+(int)Surprise.Signal?2.6f:index==RevealCue+(int)Surprise.Gold?2.35f:index==RevealCue+(int)Surprise.Ride?.35f:.86f);
            else if(index==6 || index==7) duck=1.15f;
            else if(index==FinishSound) duck=.7f;
            else if(index==2 || index==WrongMedicine || index==CareCue || (index>=3 && index<=5)) duck=Mathf.Max(duck,.42f);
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
            ApplyMix(id=="mute" || id.StartsWith("effects",System.StringComparison.Ordinal));
        }

        void ApplyMix(bool preview)
        {
            PlayerPrefs.SetInt("festival.quiet",silent?1:0);
            PlayerPrefs.SetInt("festival.music",musicLevel);
            PlayerPrefs.SetInt("festival.effects",effectsLevel);
            SetVolume();
            if(preview) Tone(0);
        }
    }
}
