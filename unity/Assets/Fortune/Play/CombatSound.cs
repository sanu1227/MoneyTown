using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        int lastSwing=-1;
        void SwingSound(int style) => Tone(Rush+style,.47f);
        void ExchangeSound(HitBeat beat,float wind)
        {
            if(menu && !network) return;
            var h=beat.Hit;
            // Deduplicate by event, not by object identity. Online frames are freshly deserialized.
            bool upcoming=!Replay && wind<=1.9f && game.Cause!=6;
            if(upcoming || (beat.Recap && !beat.Landed)) {
                int actor=upcoming?game.Actor:h.From;
                int id=upcoming?(game.Roll*8+game.Streak)*2:(h.Root*8+h.Order)*2+1;
                if(lastSwing!=id) {
                    lastSwing=id;
                    if(actor!=me || !IsSwing(localVerb) || Clock-lastInput>.25f) SwingSound(Weapon(actor));
                }
            }
            if(!beat.Landed) return;
            int stamp=h.At*2+(beat.Recap?1:0);
            if(lastShot==stamp) return;
            lastShot=stamp;
            if(beat.Age>5) return; // No stale thud when returning from a disconnect.
            if(!beat.Damaging) { Tone(5,h.Delta>0?1:.36f); return; }
            float pitch=beat.Recap?.885f:1;
            Tone(Smack+Weapon(h.From),beat.Heavy?.93f:.81f,pitch);
            if(beat.Heavy) Tone(beat.Finisher?FinishSound:2,.78f,pitch);
        }

        // Synthesize once at startup. Separate the rush of air, the material of the hit and its weight.
        static AudioClip CombatClip(int k)
        {
            bool air=k>=Rush && k<Smack;
            bool body=k==2 || k==FinishSound;
            int style=air?k-Rush:body?0:k-Smack;
            float length=air?.21f:k==FinishSound?.72f:.48f;
            float[] s=new float[(int)(Hz*length)];
            double lp=0,bass=0,phase=0;
            uint seed=(uint)(7833+k*33);
            double tone=style==1?186:style==2?245:style==3?126:style==4?119:style==5?90:style==6?87:103;
            for(int i=0;i<s.Length;i++) {
                double t=i/(double)Hz;
                seed=unchecked(seed*1664525u+1013904223u);
                double raw=2.0*seed/uint.MaxValue-1;
                lp+=(raw-lp)*(air?.065+.4*Math.Exp(-250*Math.Pow(t-.105,2)):.54);
                bass+=.086*(lp-bass);
                double sample;
                if(air) {
                    double x=t/length;
                    double sweep=Math.Sin(Math.PI*x);
                    double wave=(style==2 || style==6)?1+.52*Math.Sin(137*t):1;
                    double band=style==0 || style==5?bass*2.4:lp-bass;
                    phase+=Math.PI*2*(tone*(2.25-1.36*x))/Hz;
                    sample=(band*.64+lp*.15+.12*Math.Sin(phase))*sweep*sweep*wave;
                } else if(body) {
                    double low=k==FinishSound?47:64;
                    phase+=Math.PI*2*(low+161*Math.Exp(-t*57))/Hz;
                    double boom=(Math.Sin(phase)+.29*Math.Sin(phase*1.99))*Math.Exp(-t*(k==2?14:8));
                    sample=.79*boom+bass*Math.Exp(-t*12);
                    if(k==FinishSound && t>.037) sample+=.46*lp*Math.Exp(-17*(t-.037));
                } else {
                    phase+=Math.PI*2*(tone+245*Math.Exp(-t*91))/Hz;
                    double skin=Math.Sin(phase)*Math.Exp(-t*25);
                    double snap=(.83*raw+.35*lp)*Math.Exp(-t*119);
                    double wood=(.34*Math.Sin(phase*2.68)+.29*Math.Sin(phase*5.12))*Math.Exp(-t*66);
                    double grit=lp*Math.Exp(-t*(style==6?24:46));
                    sample=skin*.69+wood+snap+.78*grit;
                    if(style==2 || style==3 || style==6) sample+=.36*(raw-lp)*Math.Exp(-t*29);
                }
                s[i]=(float)(sample*Math.Min(1,t*2600)*Math.Min(1,(s.Length-i)/125.0));
            }
            if(!air && !body) switch(style) {
                case 0: Note(s,.012f,287,.17f,.65f,3); Note(s,.033f,155,.24f,.49f,1); break;
                case 1: Note(s,0,473,.47f,.73f,2); Note(s,.02f,703,.46f,.46f,2); break;
                case 2: Note(s,.019f,798,.08f,.41f,3); Note(s,.041f,367,.09f,.46f,3); break;
                case 3: Note(s,.01f,122,.24f,.48f,1); break;
                case 4: Note(s,.025f,973,.31f,.35f,2); Note(s,.072f,1537,.25f,.28f,2); break;
                case 5: Note(s,.021f,82,.45f,.64f,1); break;
                case 6: Note(s,.031f,182,.16f,.35f,3); Note(s,.064f,126,.21f,.41f,3); break;
            }
            for(int i=0;i<s.Length;i++) s[i]=(float)(.92*Math.Tanh(s[i]*1.42));
            return Clip("타격 "+k,s);
        }
    }
}
