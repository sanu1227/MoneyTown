#if FESTIVAL_PROBE
using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The cap is removed only in an explicit, hidden QA process. Sample
        // the release-like player, with live Canvas drawing and no image capture.
        bool profiling,threadCounter,heapCounter;
        int collectStart;
        long perfStart,allocStart;
        double perfMs,allocated;
        int perfPass;
        readonly FrameTiming[] latestTiming=new FrameTiming[1];

        void BeginSample()
        {
            collectStart=GC.CollectionCount(0);
            allocStart=ManagedBytes();
            perfStart=System.Diagnostics.Stopwatch.GetTimestamp();
        }

        void EndSample()
        {
            perfMs=(System.Diagnostics.Stopwatch.GetTimestamp()-perfStart)*1000d/System.Diagnostics.Stopwatch.Frequency;
            long delta=ManagedBytes()-allocStart;
            allocated=threadCounter || (heapCounter && collectStart==GC.CollectionCount(0)) ? delta:-1;
        }

        long ManagedBytes() => threadCounter?GC.GetAllocatedBytesForCurrentThread():
            heapCounter?GC.GetTotalMemory(false):0;

        void CheckCounters()
        {
            // Some Mono players expose the allocation method but always return
            // zero. Verify both counters against a known retained allocation.
            const int bytes=1024*1024;
            GC.Collect();
            long thread=GC.GetAllocatedBytesForCurrentThread(),heap=GC.GetTotalMemory(false);
            var hold=new byte[bytes];
            long threadDiff=GC.GetAllocatedBytesForCurrentThread()-thread;
            long heapDiff=GC.GetTotalMemory(false)-heap;
            GC.KeepAlive(hold);
            threadCounter=threadDiff>=bytes;
            heapCounter=!threadCounter && heapDiff>=bytes;
            Debug.Log("FESTIVAL_PROFILE memory="+(threadCounter?"thread":heapCounter?"heap-estimate":"unavailable")+
                " test="+bytes+" thread="+threadDiff+" heap="+heapDiff);
        }

        sealed class Samples
        {
            readonly double[] values;
            double sum;
            int count;
            public Samples(int n) { values=new double[n]; }
            public void Push(double v)
            {
                if(v<0 || double.IsInfinity(v) || double.IsNaN(v)) return;
                sum+=v;
                values[count++]=v;
            }
            public double Mean => count==0?-1:sum/count;
            public double Pct(int p)
            {
                if(count==0) return -1;
                Array.Sort(values,0,count);
                return values[(count*p+99)/100-1];
            }
        }

        IEnumerator ProfileSection(string label,int count,Action<int> step=null)
        {
            var draw=new WaitForEndOfFrame();
            for(int i=0;i<72;i++) {
                FrameTimingManager.CaptureFrameTimings();
                yield return draw;
            }
            var wall=new Samples(count);
            var cpu=new Samples(count);
            var render=new Samples(count);
            var gpu=new Samples(count);
            var script=new Samples(count);
            var memory=new Samples(count);
            int collections=GC.CollectionCount(0),slow=0,timed=0;
            double last=Time.realtimeSinceStartupAsDouble;
            ulong stamp=0;
            for(int i=0;i<count;i++) {
                step?.Invoke(i);
                FrameTimingManager.CaptureFrameTimings();
                yield return draw;
                double now=Time.realtimeSinceStartupAsDouble;
                double ms=(now-last)*1000;
                wall.Push(ms);
                last=now;
                if(ms>1000d/60) slow++;
                script.Push(perfMs);
                memory.Push(allocated);
                if(FrameTimingManager.GetLatestTimings(1,latestTiming)==0) continue;
                FrameTiming values=latestTiming[0];
                if(values.frameStartTimestamp==stamp) continue;
                stamp=values.frameStartTimestamp;
                if(values.cpuMainThreadFrameTime>0) cpu.Push(values.cpuMainThreadFrameTime);
                if(values.cpuRenderThreadFrameTime>0) render.Push(values.cpuRenderThreadFrameTime);
                if(values.gpuFrameTime>0) gpu.Push(values.gpuFrameTime);
                timed++;
            }
            int gc=GC.CollectionCount(0)-collections;
            Debug.Log(string.Format(CultureInfo.InvariantCulture,
                "FESTIVAL_FRAME pass={0} scene={1} frames={2} avg={3:F3} p95={4:F3} p99={5:F3} slow={6} update={7:F3} update95={8:F3} alloc={9:F0} gc={10} timed={11} cpu95={12:F3} render95={13:F3} gpu95={14:F3}",
                perfPass,label,count,wall.Mean,wall.Pct(95),wall.Pct(99),slow,script.Mean,script.Pct(95),
                memory.Mean,gc,timed,cpu.Pct(95),render.Pct(95),gpu.Pct(95)));
        }

        IEnumerator CheckPerformance()
        {
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=-1;
            coaching=false;
            PracticeRate=0;
            CheckCounters();
            profiling=true;
            uint seed=Showcase.Reel(out var starts,out _);
            int frames=0;
            var cuts=new int[starts.Length];
            for(int i=0;i<cuts.Length;i++) {
                cuts[i]=frames;
                frames+=Showcase.Duration[i]*MovieFps/Frame.Rate;
            }
            Debug.Log("FESTIVAL_PROFILE "+Screen.width+"x"+Screen.height+" "+SystemInfo.graphicsDeviceType+
                " CPU="+SystemInfo.processorType+" GPU="+SystemInfo.graphicsDeviceName);
            var end=new WaitForEndOfFrame();
            for(perfPass=1;perfPass<=3;perfPass++) {
                Go(Page.Home);
                yield return ProfileSection("home",720);
                Practice(seed);
                yield return end;
                float until=Clock+12;
                while(openingWins<0 && Clock<until) yield return end;
                CheckThat(openingWins>=0,"opening did not settle");
                yield return ProfileSection("opening",720);
                int segment=0,seen=0;
                while(game.Now<starts[0] && game.Phase!=Phase.Result) local.Tick();
                yield return ProfileSection("fight",frames,i=>{
                    if(segment+1<cuts.Length && i==cuts[segment+1]) segment++;
                    float exact=starts[segment]+(i-cuts[segment])*(float)Frame.Rate/MovieFps;
                    while(game.Now<(int)exact && game.Phase!=Phase.Result) local.Tick();
                    displayAt=Clock-(exact-(int)exact)/Frame.Rate;
                    if(InFight) seen|=1<<segment;
                });
                CheckThat(seen==(1<<cuts.Length)-1 && InFight,"profile skipped an exchange");
                inspecting=true;
                yield return ProfileSection("history",720);
                inspecting=false;
                while(game.Phase!=Phase.Result) local.Tick();
                yield return end;
                yield return ProfileSection("results",720);
                Select("bingo");
                yield return ProfileSection("card",720);
            }
            profiling=false;
            Debug.Log("FESTIVAL_PROFILE_OK 3 passes, 6 scenes, times in ms, managed delta in bytes, -1 unavailable");
        }
    }
}
#endif
