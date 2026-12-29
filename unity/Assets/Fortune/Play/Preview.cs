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
        const int MovieFps=60, TotalFrames=28*MovieFps, CourtFrames=12*MovieFps;
        int movieFrame=-1;
        int[] cueCounts;
        float[][] sounds,extraParts;
        const float Center=.70710678f;
        float[] mix;

        // Export the very same generated clips at the instant the game plays each cue. AudioListener
        // stays muted on the test PC. No microphone, Windows audio session or desktop is captured.
        void WriteCue(AudioSource player,int index)
        {
            if(cueCounts!=null) cueCounts[index]++;
            if(index==SpringCue) ReadRoomSpring();
            if(movieFrame<0) return;
            MixCue(player,sounds[index],mix,movieFrame*Hz/MovieFps);
        }
        static void MixCue(AudioSource player,float[] samples,float[] mix,int offset)
        {
            float pitch=player.pitch,pan=player.panStereo,gain=player.volume;
            float left=gain*Mathf.Sqrt(.5f*(1-pan)),right=gain*Mathf.Sqrt(.5f*(1+pan));
            for(int j=0;offset+j<mix.Length/2;j++) {
                float sample=j*pitch;
                int baseIndex=(int)sample;
                if(baseIndex<0 || baseIndex>=samples.Length-1) break;
                float value=Mathf.Lerp(samples[baseIndex],samples[baseIndex+1],sample-baseIndex);
                mix[2*(offset+j)]+=left*value;
                mix[2*(offset+j)+1]+=right*value;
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
            float song=tune.volume,drum=beat.volume;
            for(int n=movieFrame*Hz/MovieFps;n<(movieFrame+1)*Hz/MovieFps;n++) {
                int phase=n%melody.Length;
                float value=(melody[phase]*song+rhythm[phase]*drum)*Center;
                mix[2*n]+=value;
                mix[2*n+1]+=value;
            }
            for(int i=0;i<extraParts.Length;i++) {
                float gain=parts[i].volume*Center;
                if(gain==0) continue;
                var samples=extraParts[i];
                for(int n=movieFrame*Hz/MovieFps;n<(movieFrame+1)*Hz/MovieFps;n++) {
                    float value=samples[n%samples.Length]*gain;
                    mix[2*n]+=value;
                    mix[2*n+1]+=value;
                }
            }
        }
        void SaveMix() => SaveMix(mix);
        void SaveMix(float[] mix)
        {
            using var w=new BinaryWriter(File.Create(Path.Combine(folder,"sound.wav")));
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36+mix.Length*2);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)2);
            w.Write(Hz);
            w.Write(Hz*4);
            w.Write((short)4);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(mix.Length*2);
            for(int i=0;i<mix.Length;i++) {
                float tail=Mathf.Clamp01((mix.Length-i)/(.38f*Hz*2));
                w.Write((short)Mathf.RoundToInt(32767*Mathf.Clamp(mix[i]*tail,-1,1)));
            }
        }

        void BeginRecording(int frames,out float[] melody,out float[] rhythm,bool music=true)
        {
            Directory.CreateDirectory(Path.Combine(folder,"frames"));
            feedback=2;
            silent=false;
            effectsLevel=10;
            musicLevel=music?10:0;
            SetVolume();
            sounds=Array.ConvertAll(tones,ReadMono);
            extraParts=Array.ConvertAll(parts,part=>ReadMono(part.clip));
            mix=new float[frames*(Hz/MovieFps)*2];
            melody=music?ReadMono(tune.clip):null;
            rhythm=music?ReadMono(beat.clip):null;
            PracticeRate=0;
        }

        void CheckParkScore(float[] melody,float[] kit)
        {
            var levels=new StringBuilder();
            void InspectTrack(float[] samples,int index)
            {
                CheckThat(samples.Length==32*Hz,"16 bars at 120 BPM");
                double sum=0,energy=0;
                float peak=0;
                for(int i=0;i<samples.Length;i++) {
                    float sample=samples[i];
                    sum+=sample;
                    energy+=sample*sample;
                    peak=Mathf.Max(peak,Mathf.Abs(sample));
                }
                float seam=Mathf.Abs(samples[samples.Length-1]-samples[0]);
                double rms=Math.Sqrt(energy/samples.Length);
                levels.Append(" part").Append(index).Append('=').Append(rms.ToString("F4"))
                    .Append('/').Append(peak.ToString("F3")).Append('/').Append(seam.ToString("F4"));
                CheckThat(rms>.008 && rms<.23 && Math.Abs(sum/samples.Length)<.004 &&
                    peak<.95f && seam<.031f,"score level, DC or seam "+levels);
            }
            InspectTrack(melody,0);
            InspectTrack(kit,1);
            for(int i=0;i<extraParts.Length;i++) InspectTrack(extraParts[i],i+2);
            for(int i=0;i<tones.Length;i++) {
                var samples=sounds[i];
                float peak=0;
                foreach(float s in samples) peak=Mathf.Max(peak,Mathf.Abs(s));
                CheckThat(samples[0]==0 && Mathf.Abs(samples[samples.Length-1])<.001f &&
                    peak>.05f && peak<.95f,"cue bounds "+i+" peak="+peak);
            }
            Debug.Log("FESTIVAL_SCORE_OK cues="+tones.Length+" rms/peak/seam"+levels);
        }

        void CheckContactAudio()
        {
            static double Power(float[] samples,int start,int limit)
            {
                double sum=0;
                int first=start*Hz/1000,last=limit*Hz/1000;
                for(int i=first;i<last;i++) sum+=samples[i]*samples[i];
                return sum/(last-first);
            }
            // Measure the fundamental after the last note in both phrases.
            static double FinalTone(float[] samples,int hz)
            {
                int first=Hz*221/1000,last=Hz*300/1000;
                double x=0,y=0;
                for(int i=first;i<last;i++) {
                    double phase=2*Math.PI*i*hz/Hz;
                    x+=samples[i]*Math.Cos(phase);
                    y+=samples[i]*Math.Sin(phase);
                }
                return (x*x+y*y)/((last-first)*(last-first));
            }
            foreach(int cue in new[]{CareCue,WrongMedicine}) {
                var candy=sounds[cue];
                bool friendly=cue==CareCue;
                double note=FinalTone(candy,friendly?1175:294);
                double other=FinalTone(candy,friendly?294:1175);
                CheckThat(note>.0001 && note>other*16 && Power(candy,0,40)>.003 &&
                    Power(candy,600,644)<.0001,"wrapper and last note "+cue+" "+note+"/"+other);
            }
            Debug.Log("FESTIVAL_CANDY_AUDIO_OK up=1175 down=294");
            int soundsChecked=0;
            for(int k=Smack;k<FinishSound;k++) {
                var hit=sounds[k];
                var rush=sounds[k-Smack+Rush];
                CheckThat(Power(hit,0,10)>.04 && Power(hit,0,25)>Power(hit,260,340)*5 &&
                    Power(rush,101,158)>Power(rush,17,66)*1.5,"contact shape "+k);
                soundsChecked++;
            }
            double quietest=1,loudest=0;
            for(int k=FirstGestureCue;k<FirstSealCue;k++) {
                var air=sounds[k];
                double energy=Power(air,90,150);
                quietest=Math.Min(quietest,energy);
                loudest=Math.Max(loudest,energy);
                CheckThat(energy>.004 && energy<.22 && energy>Power(air,0,20)*5 &&
                    Power(air,168,180)<energy*.02,"breath before impact "+k+" level="+energy+" tail="+Power(air,168,180));
                bool dash=(k-FirstGestureCue)/4==1;
                CheckThat(dash==(Power(air,31,57)>Power(air,77,89)*3),"split dash "+k);
                for(int prior=FirstGestureCue;prior<k;prior++) {
                    double delta=0;
                    for(int i=0;i<air.Length;i++) {
                        double d=air[i]-sounds[prior][i];
                        delta+=d*d;
                    }
                    CheckThat(delta>1,"distinct motions "+k+"/"+prior);
                }
                for(int pace=0;pace<=2;pace++) {
                    float rate=1+pace*.5f;
                    int wind=Mathf.FloorToInt(AirLead(rate));
                    float until=(wind+HitBeat.Flight)/(Frame.Rate*rate);
                    CheckThat(AirPitch(wind,rate)*until>=.179f,"breath ends before contact at "+rate);
                }
            }
            Debug.Log("FESTIVAL_GESTURE_AUDIO_OK motions="+(FirstSealCue-FirstGestureCue)+
                " minPower="+quietest.ToString("F4")+" maxPower="+loudest.ToString("F4"));
            for(int k=FirstSealCue;k<FirstMaterialCue;k++) {
                var hit=sounds[k];
                double edge=Power(hit,0,10);
                int index=k-FirstSealCue;
                CheckThat(edge>(index==0 || index==2?.04:.012) && Power(hit,280,340)<.0005,
                    "stamp attack "+index+" power="+edge+" tail="+Power(hit,280,340));
                for(int prior=FirstSealCue;prior<k;prior++) {
                    double delta=0;
                    for(int i=0;i<Hz/8;i++) {
                        double d=hit[i]-sounds[prior][i];
                        delta+=d*d;
                    }
                    CheckThat(delta>1,"distinct stamp sounds "+k+" and "+prior);
                }
            }
            Debug.Log("FESTIVAL_SEAL_AUDIO_OK voices="+(FirstMaterialCue-FirstSealCue));
            for(int k=FirstMaterialCue;k<FirstPartCue;k++) {
                var hit=sounds[k];
                CheckThat(Power(hit,0,10)>.04 && Power(hit,0,25)>Power(hit,260,340)*5,
                    "material transient "+k+" power="+Power(hit,0,10));
            }
            double lowPower=double.PositiveInfinity,highPower=0;
            for(int k=FirstPartCue;k<FirstBodyCue;k++) {
                var hit=sounds[k];
                double energy=Power(hit,10,125);
                lowPower=Math.Min(lowPower,energy);
                highPower=Math.Max(highPower,energy);
                CheckThat(Power(hit,0,10)>.04 && energy>.005 && Power(hit,280,340)<.0005,
                    "part contact "+k+" power="+Power(hit,0,10)+" tail="+energy);
                for(int prior=FirstPartCue;prior<k;prior++) {
                    double delta=0;
                    for(int i=Hz/40;i<Hz/7;i++) {
                        double d=hit[i]-sounds[prior][i];
                        delta+=d*d;
                    }
                    CheckThat(delta>1,"distinct equipment sounds "+k+" and "+prior);
                }
            }
            Debug.Log("FESTIVAL_PART_AUDIO_OK families="+(FirstBodyCue-FirstPartCue)+
                " minPower="+lowPower.ToString("F4")+" maxPower="+highPower.ToString("F4"));
            var spring=sounds[SpringCue];
            CheckThat(spring.Length==Hz*22/100 && Power(spring,65,84)==0 && Power(spring,209,220)==0,
                "pinball load pause and clean release");
            foreach(int start in new[]{0,84,144}) {
                double power=Power(spring,start,start+20);
                CheckThat(power>.017 && power<.033,"pinball tooth "+start);
            }
            Debug.Log("FESTIVAL_SPRING_AUDIO_OK ticks=3 duration=220ms");
            for(int count=1;count<=3;count++) {
                var stub=sounds[FirstStubCue+count-1];
                CheckThat(stub.Length==Hz*23/100 && Power(stub,0,45)==0 && Power(stub,196,230)==0,
                    "clear attack and release on stub "+count);
                for(int i=0;i<3;i++) {
                    int at=45+52*i;
                    double knock=Power(stub,at,at+18);
                    CheckThat((i<count?knock>.018 && knock<.031:knock==0) &&
                        Power(stub,at+46,at+51)==0,"distinct paper punches "+count+"/"+i);
                }
            }
            var yes=sounds[ClockOutCue];
            var no=sounds[DismissalCue];
            var coin=sounds[CoinDropCue];
            var plain=sounds[VerdictPunchCue];
            foreach(var pcm in new[]{yes,no,coin,plain})
                CheckThat(pcm.Length==Hz/2 && Power(pcm,0,12)>.014 && Power(pcm,481,500)==0,
                    "ruling contact first and clean release");
            CheckThat(FinalTone(yes,988)>FinalTone(yes,262)*16 && FinalTone(no,262)>FinalTone(no,988)*16 &&
                Power(yes,207,277)>.0006 && Power(no,207,277)>.0006 && Power(plain,125,500)==0,
                "the card answers only when the ruling was recorded");
            CheckThat(Power(coin,0,14)>Power(coin,120,134) && Power(coin,120,134)>Power(coin,196,210) &&
                Power(coin,196,210)>Power(coin,180,194)*2,"three diminishing coin bounces");
            var loop=sounds[LoopCue];
            double relative=Power(loop,0,370)*370*.73*.73/(Power(sounds[Mistake],0,666)*666*.79*.79);
            CheckThat(loop.Length==Hz*37/100 && Power(loop,0,66)==0 && Power(loop,78,122)>.05 &&
                Power(loop,243,287)<.006 && relative>.95 && relative<1.05,
                "return leaves room for weapon, energy relative to ordinary mistake "+relative);
            var opening=sounds[MissLeadCue];
            var answer=sounds[MissReplyCue];
            float tapError=0;
            for(int i=0;i<opening.Length;i++)
                tapError=Mathf.Max(tapError,Mathf.Abs(opening[i]+answer[i]-sounds[Mistake][i]));
            CheckThat(tapError<.0001f && Power(opening,0,77)==0 && Power(opening,77,118)>.01 &&
                Power(answer,0,179)==0 && Power(answer,179,230)>.01,"same two wood taps "+tapError);
            int channel=voice;
            float initialDuck=duck;
            bool initialMute=silent;
            int initialLevel=effectsLevel;
            try {
                silent=true; effectsLevel=10;
                for(int i=0;i<3;i++) Tone(FirstStubCue+i);
                Tone(LoopCue);
                Tone(MissLeadCue); Tone(MissReplyCue);
                for(int i=VerdictPunchCue;i<=CoinDropCue;i++) Tone(i);
                silent=false; effectsLevel=0;
                for(int i=0;i<3;i++) Tone(FirstStubCue+i);
                Tone(LoopCue);
                Tone(MissLeadCue); Tone(MissReplyCue);
                for(int i=VerdictPunchCue;i<=CoinDropCue;i++) Tone(i);
                CheckThat(channel==voice && duck==initialDuck,"muted return must not use a voice or lower music");
            } finally {
                silent=initialMute;
                effectsLevel=initialLevel;
            }
            Debug.Log("FESTIVAL_STUB_AUDIO_OK counts=1,2,3 delay=45ms step=52ms muted=6");
            Debug.Log("FESTIVAL_RULING_AUDIO_OK approved=988 fired=262 bounces=3 unknown=1 muted=8");
            Debug.Log("FESTIVAL_LOOP_AUDIO_OK delay=66ms duration=370ms muted=2");
            Debug.Log("FESTIVAL_DUET_AUDIO_OK lead=77ms reply=179ms muted=4 error="+tapError);
            var tear=sounds[SplitCue];
            double firstTear=Power(tear,35,61),lastTear=Power(tear,97,139);
            CheckThat(tear.Length==Hz*18/100 && Power(tear,0,35)==0 && Power(tear,82,97)==0 &&
                firstTear>.026 && firstTear<.08 && lastTear>.026 && lastTear<.08 &&
                Power(tear,152,180)<.0002,"clear first impulse, two short tears");
            Debug.Log("FESTIVAL_TEAR_AUDIO_OK delay=35ms next=97ms duration=180ms");
            CheckThat(SplitCue-FirstBodyCue==3+(int)MaterialHit.Count,"body surfaces");
            double least=double.PositiveInfinity,most=0;
            for(int k=FirstBodyCue;k<SplitCue;k++) {
                var pulse=sounds[k];
                double onset=Power(pulse,10,48);
                least=Math.Min(onset,least);
                most=Math.Max(onset,most);
                CheckThat(pulse.Length==sounds[2].Length && Power(pulse,0,8)==0 &&
                    onset>.02 && Power(pulse,320,470)<.0006,"resonant hit attack and decay "+k);
                for(int prior=FirstBodyCue-1;prior<k;prior++) {
                    var other=sounds[prior<FirstBodyCue?2:prior];
                    double delta=0;
                    for(int i=Hz/30;i<Hz/5;i++) {
                        double d=pulse[i]-other[i];
                        delta+=d*d;
                    }
                    CheckThat(delta>1,"distinct body response "+k+"/"+prior);
                }
            }
            Debug.Log("FESTIVAL_BODY_AUDIO_OK quick=3 materials=8 delay=8ms min="+least.ToString("F4")+
                " max="+most.ToString("F4"));
            var shoe=sounds[SkidCue];
            CheckThat(shoe.Length==Hz*14/100 && Power(shoe,0,14)>.02 && Power(shoe,35,67)>.006 &&
                Power(shoe,116,139)<.0004,"short heel and rubber grip");
            for(int k=FirstShoe;k<CapsuleCue;k++) {
                var floor=sounds[k];
                CheckThat(Power(floor,0,45)>.02 && Power(floor,98,150)>.002 &&
                    Power(floor,0,45)>Power(floor,345,476)*6,"landing thump and bounce "+k);
            }
            double minDifference=double.MaxValue;
            for(int hero=0;hero<4;hero++) {
                var a=sounds[FirstShoe+hero];
                for(int j=0;j<hero;j++) {
                    var b=sounds[FirstShoe+j];
                    double delta=0,first=0;
                    for(int i=0;i<Hz*18/100;i++) {
                        float d=a[i]-b[i];
                        if(i<Hz*18/1000) first=Math.Max(first,Math.Abs(d));
                        else delta+=d*d;
                    }
                    CheckThat(first<.00001,"preserve common heel "+hero+" "+first);
                    minDifference=Math.Min(minDifference,Math.Sqrt(delta/(Hz*.162)));
                }
            }
            CheckThat(minDifference>.016,"distinct crew landing accents "+minDifference);
            Debug.Log("FESTIVAL_FLOOR_CREW_OK voices=4 start=18ms min="+minDifference.ToString("F4"));
            Debug.Log("FESTIVAL_FLOOR_AUDIO_OK shoes=1 quick=3 materials="+(CapsuleCue-FirstToyFloor));
            foreach(int k in new[]{FireworkCue,BlackoutCue}) {
                var tail=sounds[k];
                double attack=Power(tail,76,184);
                CheckThat(Power(tail,0,56)==0 && attack>.001 && attack>Power(tail,561,624)*6,
                    "late light tail "+k+" energy "+attack);
            }
            Debug.Log("FESTIVAL_SPARK_AUDIO_OK cues=2 delay=56ms");
            for(int k=0;k<Duo.Count;k++) {
                var cue=sounds[FirstDuetAnswer+k];
                CheckThat(Power(cue,0,50)==0 && Power(cue,50,320)>.001 &&
                    Power(cue,50,320)>Power(cue,465,594)*6,"duet attack and tail "+k);
                for(int other=0;other<k;other++) {
                    var prior=sounds[FirstDuetAnswer+other];
                    double distance=0;
                    for(int i=0;i<cue.Length;i++) distance+=Math.Abs(cue[i]-prior[i]);
                    CheckThat(distance>70,"distinct duet answers "+k+"/"+other);
                }
            }
            Debug.Log("FESTIVAL_DUET_AUDIO_OK cues="+Duo.Count+" delay=50ms");
            foreach(int k in new[]{2,FinishSound}) {
                var low=sounds[k];
                CheckThat(Power(low,0,8)==0 && Power(low,10,48)>.02 &&
                    Power(low,10,48)>Power(low,310,410)*4,"delayed impact weight "+k);
            }
            Debug.Log("FESTIVAL_CONTACT_AUDIO_OK weapons="+soundsChecked+" body=2 delay=8ms materials="+(FirstPartCue-FirstMaterialCue));
        }

        void CheckPairSounds()
        {
            var ids=new System.Collections.Generic.HashSet<int>();
            var calls=new System.Collections.Generic.HashSet<string>();
            for(int a=0;a<4;a++) for(int b=0;b<4;b++) {
                int index=Duo.Find(a,b);
                CheckThat(a!=b?(index>=0 && index<Duo.Count && index==Duo.Find(b,a)):index==-1,"duet costumes");
                if(b<=a) continue;
                CheckThat(ids.Add(index) && calls.Add(Duo.Name(index)),"distinct duet voices");
                var clip=tones[DuetCall+index];
                CheckThat(clip!=null && clip.name==Duo.Name(index) && clip.frequency==Hz,"duet audio bank");
                var samples=new float[clip.samples];
                CheckThat(clip.GetData(samples,0),"read duet samples");
                float peak=0,energy=0;
                foreach(float value in samples) {
                    peak=Mathf.Max(peak,Mathf.Abs(value));
                    energy+=value*value;
                }
                CheckThat(peak>.1f && peak<.95f && energy>2 && samples[0]==0 &&
                    Mathf.Abs(samples[samples.Length-1])<.001f,"clean duet clip "+index+" peak="+peak);
            }
            CheckThat(ids.Count==Duo.Count && Duo.Find(-1,0)<0 && Duo.Find(0,4)<0,"all and only pairs");
        }

        // Two full tournaments with different outcomes. Use the live arena to trigger every cue.
        // The listener stays muted, so this measures the stereo mix before hardware and OS effects.
        IEnumerator RecordSound()
        {
            var end=new WaitForEndOfFrame();
            Application.targetFrameRate=120;
            int frames=0;
            int[] lengths=new int[2];
            uint[] seeds={FindSeed(true),FindSeed(false)};
            for(int i=0;i<seeds.Length;i++) {
                var test=new PracticeRound(seeds[i],0);
                while(test.State.Phase!=Phase.Result && test.State.Now<7400) test.Tick();
                CheckThat(seeds[i]!=0 && test.State.Phase==Phase.Result && test.State.Won==(i==0),"sample result");
                lengths[i]=test.State.Now*MovieFps/Frame.Rate+3*MovieFps;
                frames+=lengths[i];
            }
            CheckThat(frames>=120*MovieFps && frames<=360*MovieFps,"representative duration");
            BeginRecording(frames,out var melody,out var rhythm);
            int stages=0,contacts=0,instruments=0;
            CheckParkScore(melody,rhythm);
            CheckPairSounds();
            CheckContactAudio();
            int[] played=new int[tones.Length];
            cueCounts=played;
            movieFrame=0;
            selected=0;
            for(int i=0;i<seeds.Length;i++) {
                Practice(seeds[i]);
                int last=-1;
                for(int frame=0;frame<lengths[i];frame++,movieFrame++) {
                    int tick=frame*Frame.Rate/MovieFps;
                    while(game.Now<tick && game.Phase!=Phase.Result) local.Tick();
                    displayAt=Clock-(frame/(float)MovieFps-tick/(float)Frame.Rate);
                    if(InFight) {
                        stages|=1<<game.Stage;
                        if(frame%30==12) CombatInput(1+frame/30%8,0);
                        if(frame%180==18) SendCheer(frame%360==18?1:3);
                        if(game.Latest!=null && game.Latest.At!=last) { last=game.Latest.At; contacts++; }
                    }
                    yield return end;
                    for(int p=0;p<parts.Length;p++)
                        if(parts[p].volume>.03f) instruments|=1<<p;
                    WriteBed(melody,rhythm);
                }
                CheckThat(game.Phase==Phase.Result && game.Won==(i==0),"mix honors original match");
                Debug.Log("FESTIVAL_SOUND_MATCH frames="+movieFrame+" total="+frames+" contacts="+contacts);
            }
            movieFrame=-1;
            cueCounts=null;
            float peak=0;
            int clipped=0;
            int stereo=0;
            for(int i=0;i<mix.Length;i+=2) if(Mathf.Abs(mix[i]-mix[i+1])>.005f) stereo++;
            foreach(float value in mix) {
                if(Mathf.Abs(value)>=1) clipped++;
                peak=Mathf.Max(peak,Mathf.Abs(value));
            }
            SaveMix();
            CheckThat(stages==7 && contacts>50 && peak>.02f && !float.IsNaN(peak),"missing match audio");
            int resonant=0,covered=0;
            for(int i=0;i<3;i++) {
                int count=played[FirstBodyCue+i];
                if(count>0) covered++;
                resonant+=count;
            }
            CheckThat(resonant>0 && covered>=2,"heavy blows in live audio "+resonant+"/"+covered);
            Debug.Log("FESTIVAL_BODY_LIVE_OK rivals="+covered+" hits="+resonant);
            CheckThat(played[SplitCue]>0,"paper tears in the live mix");
            Debug.Log("FESTIVAL_TEAR_LIVE_OK count="+played[SplitCue]);
            int paired=0;
            for(int i=0;i<Duo.Count;i++) paired+=played[DuetCall+i];
            CheckThat(paired>0,"live duet call coverage");
            int falls=0;
            int staff=0;
            for(int k=FirstShoe;k<NeutralFloor;k++) staff+=played[k];
            for(int k=FirstShoe;k<CapsuleCue;k++) falls+=played[k];
            Debug.Log("FESTIVAL_SOUND_OK samples="+mix.Length+" hz="+Hz+" contacts="+contacts+
                " peak="+peak.ToString("F4")+" clipped="+clipped+" stereo=2 parts="+instruments+
                " misfires="+played[Mistake]+" wrongHeals="+played[WrongMedicine]+" landings="+falls+" skids="+played[SkidCue]+
                " laughter="+played[FirstChime]+" praise="+played[FirstChime+2]+" duos="+paired+" bank="+Duo.Count);
            CheckThat(played[FirstChime]>=6 && played[FirstChime+2]>=6,"chime coverage");
            CheckThat(falls>=8 && falls<=12 && staff>0 && played[FirstRivalFloor]>0 &&
                played[FirstRivalFloor+1]>0 && played[FirstRivalFloor+2]>0,"finishing falls in mix");
            CheckThat(instruments==15 && played[Mistake]>0 && played[WrongMedicine]>0,"instrument and cue coverage");
            CheckThat(clipped==0 && peak<.89f && stereo>=Hz,"headroom and directional contact");
        }

        // One uncut run around the tiger, using only ordinary movement attempts.
        IEnumerator RecordCourt()
        {
            var frameEnd=new WaitForEndOfFrame();
            BeginRecording(CourtFrames,out var melody,out var rhythm);
            Practice(Showcase.Court(CourtFrames*Frame.Rate/MovieFps));
            while(game.Phase!=Phase.Result && !(game.Stage==2 && InFight)) local.Tick();
            CheckThat(InFight,"court match reached final");
            int start=game.Now,minX=1600,maxX=0,minY=900,maxY=0;
            bool front=false,back=false;
            for(movieFrame=0;movieFrame<CourtFrames;movieFrame++) {
                float exact=start+movieFrame*(float)Frame.Rate/MovieFps;
                while(game.Now<(int)exact) local.Tick();
                displayAt=Clock-(exact-(int)exact)/Frame.Rate;
                if(movieFrame!=0 && movieFrame%24==0) CombatInput(0,1);
                if(movieFrame==163) SendCheer(1);
                if(movieFrame==512) SendCheer(3);
                yield return frameEnd;
                CheckThat(InFight && !menu,"continuous court run");
                var p=game.Players[me];
                minX=Math.Min(minX,p.X);
                maxX=Math.Max(maxX,p.X);
                minY=Math.Min(minY,p.Y);
                maxY=Math.Max(maxY,p.Y);
                if(Math.Abs(p.X-Ring.Center)<190) {
                    front|=p.Y>600;
                    back|=p.Y<320;
                }
                CheckThat(cast[me].Size<174 && cast[BossSlot].Size<=318,"wide arena scale");
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            SaveMix();
            CheckThat(front && back && maxX-minX>1100 && maxY-minY>410,"cross both sides and depths");
            Debug.Log("FESTIVAL_COURT_OK steps="+game.Players[me].Inputs+" bounds="+minX+","+minY+".."+maxX+","+maxY);
        }

        // One real match, starting with the first customer's seal. Cut between exchanges,
        // never within the four-part mishap or a rival's two-beat move.
        // Record only actions a player can perform. Reactions follow visible hits.
        void ShowControls(int frame)
        {
            void Step(int verb) => CheckThat(TryPlay(verb),"recorded input accepted");
            void Reply(int cue)
            {
                SendCheer(cue);
                var player=game.Players[me];
                CheckThat(player.Cheer==cue && player.CheerAt==game.Now,"recorded cheer accepted");
            }
            switch(frame) {
                // 60 fps. Move, try an attack, then react to the token landing on its owner.
                case 11: case 40: case 68: Step(1); break;
                case 102: Step(6); break;
                case 270: Step(5); break;
                case 408: Step(7); break;
                case 538: case 565: Step(4); break;
                case 656: Step(7); break;
                case 948: Step(8); break;
                case 1175: case 1211: Step(2); break;
                case 1371: Step(5); break;
                case 273: Reply(1); break;   // Kiosk caught its own token
                case 725: Reply(2); break;   // Apologize for hitting Haena
                case 1111: Reply(4); break;  // Lost candy
                case 1320: Reply(3); break;  // Two friends strike the prize
                case 1448: Reply(4); break;  // Then Sihu hits us
            }
        }

        // Six independently replayable rehearsals. The camera advances by
        // one simulation tick per three captured frames, including contacts.
        IEnumerator RecordNight()
        {
            var end=new WaitForEndOfFrame();
            const int frames=43*MovieFps;
            BeginRecording(frames,out var melody,out var rhythm);
            CheckThat(Notes.Shifts==0 && Notes.Shelf==1,"clean capture book");
            int[] cuts={0,588,1104,1662,1932,2172,2415};
            int[] hands={99,36,12,3,3,3};
            int[] scenes={4,1,8,24,48,66};
            int part=0,seen=0,results=0,contacts=0,choices=0;
            selected=2;
            Select("nightHome"); yield return end;
            Select("turnFilm"); yield return end;
            for(movieFrame=0;movieFrame<frames;movieFrame++) {
                int f=movieFrame;
                if(part+1<cuts.Length && f==cuts[part+1]) part++;
                int at=f-cuts[part];
                if(part<scenes.Length) {
                    if(at==0) {
                        PlaySample(scenes[part]);
                        CheckThat(game.Picking && Trip.IsRehearsal,"opening hand in reel "+part);
                    }
                    int elapsed=at-hands[part];
                    if(elapsed<0 && at%3==0) local.Tick();
                    if(elapsed==0) {
                        if(part<2) CheckThat(game.Turn.Ready==3,"waiting for my ticket");
                        CheckThat(StampTurn(5+(part+2)%4),"reel hand "+part);
                        choices++;
                    }
                    if(elapsed>=0 && !SampleFinished) {
                        if(elapsed%3==0) local.Tick();
                        displayAt=Clock-(elapsed%3)/(float)MovieFps;
                        if(elapsed%3==0 && game.Latest!=null && game.Latest.At==game.Now) contacts++;
                    }
                    var t=game.Turn;
                    if(t.Step==TurnStep.Showing) {
                        CheckThat(TurnSample.Matches(scenes[part],t.Stub),"sample ticket "+part);
                        seen|=1<<part;
                    }
                    if(SampleFinished && part<2) {
                        CheckThat(part==0?sample.Team==80 && t.TeamChange==-79 && game.Team==1:
                            sample.Team==1 && t.TeamChange==79 && game.Team==80,"sample end "+part);
                        results|=1<<part;
                    }
                } else if(at==0) {
                    Select("turnFilmList");
                } else if(at==1) Activate("turnFilmRare");
                yield return end;
                CheckThat(!menu && (sample==null || Trip.Valid(game)),"reel interrupted "+f);
                if(part<scenes.Length && InFight && Street && !SampleFinished) CheckStreetSigns(Trip.Key);
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            CheckThat(seen==63 && choices==6 && results==3 && contacts>=10 && Notes.Shifts==0 &&
                page==Page.Cinema && !rideList,"turn reel coverage "+seen+" results="+results+" contacts="+contacts);
            float peak=0;
            foreach(float value in mix) peak=Mathf.Max(peak,Mathf.Abs(value));
            CheckThat(peak>.02f && peak<1,"reel audio "+peak);
            SaveMix();
            Debug.Log("FESTIVAL_NIGHTCLIP_OK frames="+frames+" scenes="+choices+" results=2 shifts="+Notes.Shifts+
                " contacts="+contacts+" peak="+peak.ToString("F4"));
        }

        IEnumerator RecordCombat()
        {
            var end=new WaitForEndOfFrame();
            const int frames=25*MovieFps;
            BeginRecording(frames,out var melody,out var rhythm);
            Practice(Showcase.Reel(out var at,out var contacts));
            var cuts=new int[at.Length];
            int total=0;
            for(int i=0;i<cuts.Length;i++) {
                cuts[i]=total;
                total+=Showcase.Duration[i]*MovieFps/Frame.Rate;
            }
            CheckThat(total==frames,"complete reel");
            int segment=0,seen=0;
            for(movieFrame=0;movieFrame<frames;movieFrame++) {
                if(segment+1<cuts.Length && movieFrame==cuts[segment+1]) segment++;
                float exact=at[segment]+(movieFrame-cuts[segment])*(float)Frame.Rate/MovieFps;
                while(game.Now<(int)exact && game.Phase!=Phase.Result) local.Tick();
                displayAt=Clock-(exact-(int)exact)/Frame.Rate;
                ShowControls(movieFrame);
                yield return end;
                CheckThat(InFight && !menu,"combat clip is in arena");
                var h=game.Latest;
                if(h!=null && h.At==contacts[segment] && game.Now==h.At+HitBeat.Flight) seen|=1<<segment;
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            CheckThat(seen==(1<<cuts.Length)-1,"combat clip contains all planned contacts");
            SaveMix();
            Debug.Log("FESTIVAL_COMBAT_OK scenes="+cuts.Length);
        }

        IEnumerator RecordPreview()
        {
            bool story=Arg("story")=="yes";
            var frameEnd=new WaitForEndOfFrame();
            uint seed=FindSeed(true);
            CheckThat(seed!=0,"a complete game for the park preview");
            var locate=new Match(seed,0,1,2,3);
            int[] round=new int[3];
            int giveaway=0;
            while(locate.State.Phase!=Phase.Result) {
                locate.Tick();
                var s=locate.State;
                if(s.Phase==Phase.Draw) round[s.Stage]=s.Since+Frame.IntroTicks;
                if(s.Stage==2 && s.Latest is Impact h && h.From==0 && h.To==-1 && h.Delta>0) giveaway=h.At;
            }
            int finish=locate.State.Now, replay=finish-Frame.ReplayTicks;
            int action=Math.Max(round[2],Math.Min(giveaway-48,replay-9*Frame.Rate));
            CheckThat(giveaway>action && giveaway<action+6*Frame.Rate && action+9*Frame.Rate<=replay,"highlight timing");
            int frames=story?42*MovieFps:TotalFrames;
            BeginRecording(frames,out var melody,out var rhythm);
            Debug.Log("FESTIVAL_PREVIEW "+seed+" rounds "+string.Join(",",round)+" fight "+action+" gift "+giveaway+" replay "+replay);
            // One simulation for both edits. Story lingers on the first draw
            // and lets the player open the comic and the photo after the result.
            int[] cuts=story?new[]{810,990,1230,1590,1770,1974}:new[]{390,570,810,1170,1350,1554};
            int[] ticks={round[0]+3,round[1]+3,action,replay-3*Frame.Rate,replay,finish};
            int draft=story?420:300,start=story?540:cuts[0];
            int segment=0,visits=0,forecastFrames=0;
            bool giftSeen=false,rerun=false;
            int[] attempts={5,1,6,7,5,8,4,5};
            for(movieFrame=0;movieFrame<frames;movieFrame++) {
                int n=movieFrame;
                if(n==(story?150:60)) Select("solo");
                if(n==draft) Select("continue");
                int pick=n-draft-(story?22:20);
                int step=story?24:17;
                if(pick>=0 && pick<step*4 && pick%step==0) Select("hero"+((1+pick/step)%4));
                if(n==start) {
                    CheckThat(page==Page.Draft && selected==0,"start as the chosen player");
                    Practice(seed);
                }
                if(n>=start && n<=cuts[5]) {
                    if(segment+1<cuts.Length && n==cuts[segment+1]) segment++;
                    float exact=n<cuts[0] ? (n-start)*(float)Frame.Rate/MovieFps :
                        ticks[segment]+(n-cuts[segment])*(float)Frame.Rate/MovieFps;
                    int at=Math.Min(finish,(int)exact);
                    while(game.Now<at) local.Tick();
                    displayAt=Clock-(exact-(int)exact)/Frame.Rate;
                    if(n>=cuts[0] && n<cuts[4] && (n-cuts[0])%33==0) TryPlay(attempts[(n-cuts[0])/33%attempts.Length]);
                    if(n==cuts[0]+105) SendCheer(3);
                    if(at==giveaway+4 && n<cuts[3] && !giftSeen) {
                        giftSeen=game.Latest is Impact hit && hit.At==giveaway && hit.From==0 && hit.To<0 && hit.Delta>0;
                        SendCheer(2);
                    }
                }
                if(story && n==2124) Select("ending");
                if(story && n==2340) Select("photo");
                yield return frameEnd;
                CheckThat(!menu,"preview interrupted");
                if(InFight) visits|=1<<game.Stage;
                if(CanRead && openingWins>=0 && titleWins>=0) forecastFrames++;
                if(game?.Phase==Phase.Replay) rerun=true;
                Shot("shot"+n.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            SaveMix();
            CheckThat(game.Phase==Phase.Result && game.Won && game.Now==finish && visits==7 && giftSeen && rerun,
                "preview visits every arena, a real gift, the replay and the unchanged result");
            if(story) CheckThat(forecastFrames>=3*MovieFps && endingOpen && PrintingPhoto &&
                PrintedName==null && PrintCount==0,"preview shows the public odds and an unsaved souvenir");
            Debug.Log("FESTIVAL_PREVIEW_OK frames="+frames+" odds="+forecastFrames+" story="+story);
        }
    }
}
#endif
