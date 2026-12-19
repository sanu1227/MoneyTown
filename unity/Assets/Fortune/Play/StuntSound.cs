using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // Half of the boarding animation is spent in the air. Leave the last
        // fraction silent so the contact and any save get a clean attack.
        static AudioClip BoardingSound(int leg)
        {
            var s=new float[Hz*13/10];
            switch(leg) {
                case 0: // pawl, motor, dropped prize
                    Note(s,.01f,229,.16f,.7f,3);
                    for(int i=0;i<8;i++) Note(s,.092f+i*.057f,390+i*48,.073f,.36f,2);
                    Slide(s,.065f,.43f,110,274,.23f);
                    Note(s,.51f,1319,.38f,.57f,2);
                    Slide(s,.83f,.33f,542,145,.37f);
                    Pop(s,1.13f,185,.5f);
                    break;
                case 1: // bubbles crest in a short wash of filtered noise
                    for(int i=0;i<13;i++) Pop(s,.018f+.039f*i,174+i*29,.61f-i*.019f);
                    Whistle(s,.33f,643,.34f,.26f);
                    uint spray=35123;
                    float flow=0;
                    for(int j=0;j<Hz;j++) {
                        spray=unchecked(1664525u*spray+1013904223u);
                        float x=(float)j/Hz;
                        flow+=(spray/(float)uint.MaxValue-.5f-flow)*(.21f+.32f*x);
                        s[j+Hz/9]+=flow*Mathf.Sin(Mathf.PI*x)*.94f;
                    }
                    Pop(s,.85f,534,.52f); Pop(s,.934f,270,.46f);
                    break;
                case 2: // package, barcode and wrong-door bell
                    Note(s,.008f,149,.14f,.7f,1);
                    for(int i=0;i<6;i++) Note(s,.09f+i*.033f,298,.04f,.32f,3);
                    Slide(s,.275f,.093f,1174,1174,.21f);
                    Slide(s,.411f,.08f,1174,1174,.21f);
                    Note(s,.598f,784,.45f,.51f); Note(s,.598f,1568,.18f,.22f,2);
                    Note(s,.882f,622,.394f,.58f); Note(s,.882f,1244,.166f,.26f,2);
                    break;
                case 3: // two reflections trade notes, then drift out of tune
                    Note(s,.01f,1174,.52f,.55f,2);
                    Slide(s,.06f,.765f,264,562,.32f);
                    Slide(s,.104f,.762f,568,258,.285f);
                    Slide(s,.49f,.714f,421,193,.25f);
                    Note(s,.713f,587,.54f,.35f,2);
                    break;
                case 4: // drum roll, cork and a slide whistle
                    for(int i=0;i<13;i++) Note(s,.006f+i*(.072f-i*.00154f),171+7*i,.104f,.21f+i*.021f,3);
                    Note(s,.7f,91,.31f,.68f,1);
                    Pop(s,.696f,181,.71f);
                    Slide(s,.718f,.386f,496,1204,.33f);
                    break;
                default: // door, two-tone horn, slipping brakes
                    Note(s,.007f,123,.21f,.55f,1); Note(s,.147f,260,.176f,.45f,3);
                    for(int i=0;i<2;i++) {
                        float at=.24f+.265f*i,d=.143f+.214f*i;
                        Slide(s,at,d,250,258,.39f); Slide(s,at,d,315,329,.29f);
                    }
                    Slide(s,.819f,.38f,721,246,.19f);
                    Note(s,1.084f,122,.156f,.51f,1);
                    break;
            }
            float peak=.001f;
            foreach(float x in s) peak=Mathf.Max(peak,Mathf.Abs(x));
            for(int i=0;i<s.Length;i++) s[i]*=.7f/peak;
            return Clip(NightStunt.Props[leg],s);
        }

        static AudioClip BootSound(int shoe)
        {
            var s=new float[Hz*4/5];
            switch(shoe) {
                case 0: // cork and a rising fuse
                    Pop(s,.006f,165,.61f);
                    Slide(s,.057f,.44f,282,1265,.28f);
                    for(int i=0;i<5;i++) Pop(s,.432f+i*.036f,575+17*i,.47f);
                    break;
                case 1: // two-note rescue signal
                    for(int i=0;i<2;i++) {
                        Note(s,.008f+i*.3f,494,.21f,.53f,2);
                        Note(s,.158f+i*.3f,659,.26f,.51f,2);
                    }
                    break;
                case 2: // heel, toe, shuffle
                    for(int i=0;i<7;i++) {
                        float at=.01f+i*.118f-i*i*.0028f;
                        Note(s,at,i%2==0?224:453,.083f,.63f,3);
                        Note(s,at+.009f,i%2==0?112:900,.072f,.39f,2);
                    }
                    break;
                default: // a parcel arcs back with a rubbery squeak
                    Slide(s,.01f,.31f,176,804,.3f);
                    Slide(s,.32f,.31f,812,142,.34f);
                    Pop(s,.59f,237,.61f);
                    break;
            }
            float peak=.001f;
            foreach(float x in s) peak=Mathf.Max(peak,Mathf.Abs(x));
            for(int i=0;i<s.Length;i++) s[i]*=.68f/peak;
            return Clip(NightMix.Soles[shoe],s);
        }

        static void Slide(float[] s,float at,float span,float start,float finish,float gain)
        {
            int offset=(int)(at*Hz),length=(int)(span*Hz);
            double phase=0;
            for(int i=0;i<length;i++) {
                double t=i/(double)length;
                phase+=2*Math.PI*(start+(finish-start)*t*t*(3-2*t))/Hz;
                double env=Math.Min(1,i/320.0)*Math.Min(1,(length-i)/720.0);
                s[offset+i]+=(float)((Math.Sin(phase)+.273*Math.Sin(2*phase)+.15*Math.Sin(3*phase))*gain*env);
            }
        }
    }
}
