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
            if(movieFrame<0) return;
            var samples=sounds[index];
            if(cueCounts!=null) cueCounts[index]++;
            int offset=movieFrame*Hz/MovieFps;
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
        void SaveMix()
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

        void BeginRecording(int frames,out float[] melody,out float[] rhythm)
        {
            Directory.CreateDirectory(Path.Combine(folder,"frames"));
            feedback=2;
            silent=false;
            effectsLevel=musicLevel=10;
            SetVolume();
            sounds=Array.ConvertAll(tones,ReadMono);
            extraParts=Array.ConvertAll(parts,part=>ReadMono(part.clip));
            mix=new float[frames*(Hz/MovieFps)*2];
            melody=ReadMono(tune.clip);
            rhythm=ReadMono(beat.clip);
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
            int paired=0;
            for(int i=0;i<Duo.Count;i++) paired+=played[DuetCall+i];
            CheckThat(paired>0,"live duet call coverage");
            Debug.Log("FESTIVAL_SOUND_OK samples="+mix.Length+" hz="+Hz+" contacts="+contacts+
                " peak="+peak.ToString("F4")+" clipped="+clipped+" stereo=2 parts="+instruments+
                " misfires="+played[Mistake]+" wrongHeals="+played[WrongMedicine]+" landings="+played[FloorSound]+
                " laughter="+played[FirstChime]+" praise="+played[FirstChime+2]+" duos="+paired+" bank="+Duo.Count);
            CheckThat(played[FirstChime]>=6 && played[FirstChime+2]>=6,"chime coverage");
            CheckThat(played[FloorSound]>=8 && played[FloorSound]<=12,"finishing falls in mix");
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

        // One real four-person practice route. The frame numbers are edit points,
        // not injected contacts. A change to the deal or timing must fail coverage.
        IEnumerator RecordNight()
        {
            var end=new WaitForEndOfFrame();
            const int frames=36*MovieFps;
            BeginRecording(frames,out var melody,out var rhythm);
            CheckThat(Notes.Shifts==0 && Notes.Shelf==1,"clean capture book");
            int[] cuts={120,300,480,660,840,990,1170,1350,1590,1770,2010};
            int[] ticks={0,236,6016,8028,17098,19874,20633,21311,22823,24020,24144};
            int[] steps={0,0,7,8,15,19,19,20,23,23,23};
            int part=-1,seen=0,draws=0;
            Select("nightHome");
            nightRoutes=new NightRoutes(3271);
            for(movieFrame=0;movieFrame<frames;movieFrame++) {
                int f=movieFrame;
                if(f==cuts[0]) {
                    Select("nightSolo");
                    yield return end;
                    Select("hero2");
                    Practice(3);
                }
                if(f>=cuts[0]) {
                    if(part+1<cuts.Length && f==cuts[part+1]) part++;
                    if(f==840) Select("nightClose");
                    float exact=ticks[part]+(f-cuts[part])*(float)Frame.Rate/MovieFps;
                    while(game.Now<(int)exact && game.Phase!=Phase.Result) local.Tick();
                    displayAt=Clock-(exact-(int)exact)/Frame.Rate;
                    CheckThat(Trip.Key==steps[part],"night clip segment "+part);
                    if(f==cuts[part] && game.Phase==Phase.Draw) {
                        // Let the real forecast finish before including the opening frame.
                        float deadline=Time.realtimeSinceStartup+15;
                        do {
                            yield return end;
                            CheckThat(Time.realtimeSinceStartup<deadline,"night clip forecast");
                        } while(nightKey!=Trip.Key || prediction.Battles==0);
                        draws++;
                    }
                    if(f==660) Select("nightChances");
                    if(f==1032) Select("nightWish2");
                    if(f==1230) Select("nightOpen");
                    if(f==302 || f==492 || f==1354 || f==1774) TryPlay(5);
                    if(f==1512) SendCheer(2);
                }
                yield return end;
                CheckThat(!menu,"night clip interrupted");
                var h=game?.Latest;
                if(h!=null && game.Now==h.At+HitBeat.Flight) {
                    if(h.From==me && h.Source==NightCatalog.FormBase+25 && h.Delta<0) seen|=1;
                    if(Trip.Key==7 && h.Order==3) seen|=2;
                    if(Trip.Key==20 && h.From==me && h.To<0 && h.Delta>0) seen|=4;
                    if(Trip.Key==20 && h.Order==3 && h.To==me && h.Delta<0) seen|=8;
                    if(Trip.Final && h.From<0 && h.To<0 && game.Enemy==0) seen|=16;
                }
                if(f==745 && nightSheet && nightTab==3 && Trip.Kits[me].Pieces==2) seen|=32;
                if(f==1100 && Trip.Kits[me].Wish==2) seen|=64;
                if(f==1330 && Trip.Kits[me].Unwrapped>=0 && Trip.Kits[Trip.GiftFor(me)].Unwrapped>=0) seen|=128;
                Shot("shot"+movieFrame.ToString("D4"));
                WriteBed(melody,rhythm);
            }
            movieFrame=-1;
            CheckThat(seen==255 && draws==4 && game.Phase==Phase.Result && game.Won &&
                Notes.Shifts==6 && Notes.Wall.Length==1 && Trip.Played==24,"night reel coverage "+seen+" draws="+draws);
            SaveMix();
            Debug.Log("FESTIVAL_NIGHTCLIP_OK frames="+frames+" mask="+seen+" fights="+Trip.Played+" shifts="+Notes.Shifts);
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
