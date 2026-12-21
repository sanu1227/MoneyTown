using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The initial knock is separate from the low thump of a heavy hit.
        // Mix procedural textures into the same 24 kHz bank as the crew.
        static AudioClip MaterialCue(MaterialHit kind) => Clip("원정 타격 "+kind,MaterialSamples(kind));

        static float[] MaterialSamples(MaterialHit kind)
        {
            var s=new float[Hz*9/20];
            uint seed=729113u+17u*(uint)kind;
            double edge=0,slow=0,phase=0;
            for(int i=0;i<s.Length;i++) {
                double t=i/(double)Hz;
                seed=unchecked(1664525u*seed+1013904223u);
                double noise=2.0*seed/uint.MaxValue-1;
                edge+=.58*(noise-edge);
                slow+=.095*(edge-slow);
                double tap=.83*(noise-slow)*Math.Exp(-146*t);
                double grain=edge-slow;
                double wave=2*Math.PI*t;
                double voice;
                switch(kind) {
                    case MaterialHit.Felt:
                        // A padded spring, rebounding with a rubbery squeak.
                        phase+=2*Math.PI*(136+552*Math.Exp(-95*t)+113*Math.Exp(-3800*(t-.072)*(t-.072)))/Hz;
                        voice=(Math.Sin(phase)+.29*Math.Sin(phase*2)+.42*slow)*Math.Exp(-21*t);
                        break;
                    case MaterialHit.Steel:
                        voice=(.7*Math.Sin(276*wave)+.56*Math.Sin(714*wave)+.42*Math.Sin(1685*wave))*Math.Exp(-17*t)
                            +(.33*Math.Sin(2860*wave)+grain)*Math.Exp(-57*t);
                        break;
                    case MaterialHit.Water:
                        phase+=2*Math.PI*(87+535*Math.Exp(-t*45))/Hz;
                        voice=(.8*Math.Sin(phase)+slow)*Math.Exp(-30*t)+
                            (1.14*grain+.39*slow)*Math.Exp(-14*t)*(.77+.24*Math.Sin(48*wave));
                        break;
                    case MaterialHit.Ice:
                        voice=(grain+.52*Math.Sin(772*wave)+.44*Math.Sin(1837*wave)+
                            .33*Math.Sin(2611*wave))*Math.Exp(-32*t);
                        break;
                    case MaterialHit.Electric:
                        phase+=2*Math.PI*(185+159*Math.Exp(-t*18)+34*Math.Sin(wave*42))/Hz;
                        double gate=.63+.37*Math.Cos(32*wave+Math.Sin(wave*12));
                        voice=(.73*Math.Tanh(4*Math.Sin(phase))+.61*grain+.19*Math.Sin(4.2*phase))*gate*Math.Exp(-15*t);
                        break;
                    case MaterialHit.Fire:
                        phase+=2*Math.PI*(99+201*Math.Exp(-t*52))/Hz;
                        voice=(.82*Math.Sin(phase)+1.3*slow)*Math.Exp(-19*t)+
                            .78*edge*Math.Exp(-13*t)*(.84+.28*Math.Sin(wave*33));
                        break;
                    case MaterialHit.Ticket:
                        // Press, ratchet, then a single short brass bell.
                        voice=(grain+.88*Math.Sin(506*wave)+.43*Math.Sin(973*wave))*Math.Exp(-96*t);
                        break;
                    default:
                        phase+=2*Math.PI*(226+915*Math.Exp(-t*15))/Hz;
                        voice=(1.21*slow+grain*.37+.43*Math.Sin(phase))*Math.Exp(-13*t);
                        break;
                }
                s[i]=(float)((tap+voice)*Math.Min(1,t*3110));
            }
            switch(kind) {
                case MaterialHit.Felt: Note(s,.06f,352,.11f,.29f); break;
                case MaterialHit.Steel: Note(s,.025f,132,.25f,.48f,1); break;
                case MaterialHit.Water: Pop(s,.037f,335,.48f); Pop(s,.094f,542,.39f); Pop(s,.146f,711,.26f); break;
                case MaterialHit.Ice:
                    Note(s,.026f,1309,.27f,.53f,2); Note(s,.059f,1828,.22f,.42f,2);
                    Note(s,.086f,846,.22f,.51f,2); Note(s,.135f,2321,.16f,.23f,2);
                    break;
                case MaterialHit.Electric: Note(s,.03f,96,.18f,.41f,1); break;
                case MaterialHit.Fire: Note(s,.051f,131,.23f,.58f,3); Pop(s,.093f,268,.31f); break;
                case MaterialHit.Ticket:
                    Note(s,.033f,287,.061f,.79f,3); Note(s,.061f,659,.244f,.68f,2);
                    Note(s,.062f,993,.24f,.38f,2);
                    break;
                case MaterialHit.Wind: Whistle(s,.018f,789,.183f,.24f); break;
            }
            for(int i=0;i<s.Length;i++)
                s[i]=(float)(.92*Math.Tanh(1.42*s[i])*Math.Min(1,(s.Length-1-i)/128.0));
            return s;
        }

        // Pick a compatible rush from the existing gestures. On a replay
        // use the recorded attacker, never the next unit in the live queue.
        int SwingStyle(int actor,HitBeat beat,bool upcoming)
        {
            if(actor>=0 || !OnNight) return Weapon(actor);
            var kind=upcoming?RivalImpact.Agent(Street?Trip.Pack.Acting>=0?
                Trip.UnitArt(Trip.Pack.Acting):-1:Trip.Enemy):NightMaterial(beat);
            switch(kind) {
                case MaterialHit.Felt: return 0;
                case MaterialHit.Ice: return 1;
                case MaterialHit.Electric: return 2;
                case MaterialHit.Wind: return 3;
                case MaterialHit.Ticket: return 4;
                case MaterialHit.Fire: return 5;
                case MaterialHit.Water: return 6;
                default: return 0;
            }
        }
    }
}
