using System;
using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The family changes the body and decay of one short hit. Keep the
        // initial contact independent of the low, delayed heavy-hit layer.
        static readonly int[] PartFundamental={
            122, 204, 148, 264, 114, 221, 188, 326, 178, 246, 184, 209, 302, 128, 198, 157
        };

        static AudioClip PartTap(int family)
        {
            var s=new float[Hz*9/20];
            uint seed=91187u+709u*(uint)family;
            double rim=0,low=0,phase=0;
            int pitch=PartFundamental[family];
            for(int i=0;i<Hz/5;i++) {
                double t=i/(double)Hz;
                seed=unchecked(1664525u*seed+1013904223u);
                double air=2.0*seed/uint.MaxValue-1;
                rim+=.68*(air-rim);
                low+=.19*(rim-low);
                phase+=2*Math.PI/Hz*(pitch+425*Math.Exp(-145*t));
                double click=(.94*(air-low)+.37*Math.Sin(phase*4.34))*Math.Exp(-156*t);
                double body=(.77*Math.Sin(phase)+.24*Math.Sin(phase*1.78)+.32*low)*Math.Exp(-34*t);
                s[i]=(float)((click+body)*Math.Min(1,t*4800));
            }
            switch(family) {
                case 0: // Loose firecrackers stay short of the next contact.
                    Note(s,.011f,113,.19f,.47f,3);
                    Pop(s,.049f,204,.38f);
                    Pop(s,.092f,302,.37f);
                    break;
                case 1: // The toy winds forward in two small steps.
                    Note(s,.017f,350,.091f,.4f,1);
                    Note(s,.074f,530,.078f,.39f,3);
                    Note(s,.085f,1052,.143f,.26f);
                    break;
                case 2: // Shield with a clattering rim.
                    Note(s,.008f,328,.32f,.4f,2);
                    Note(s,.012f,790,.22f,.32f,2);
                    Note(s,.065f,125,.23f,.32f,1);
                    break;
                case 3: // An overflowing bottle can cause damage too.
                    Pop(s,.021f,292,.56f);
                    Pop(s,.068f,426,.33f);
                    Note(s,.043f,875,.25f,.21f,2);
                    break;
                case 4:
                    Note(s,.014f,174,.14f,.53f,1);
                    Note(s,.072f,99,.22f,.6f,1);
                    Note(s,.079f,644,.098f,.42f,3);
                    break;
                case 5: // Two quieter impressions of the same stamp.
                    for(int i=0;i<3;i++) {
                        float t=.014f+.064f*i;
                        Note(s,t,313,.112f,.46f-.11f*i,2);
                        Note(s,t,1248,.073f,.35f-.08f*i,3);
                    }
                    break;
                case 6: // Shorting contact with a sputtering gate.
                    for(int i=0;i<6;i++)
                        Note(s,.016f+i*.019f,1172-i*159,.044f,.46f-.043f*i,3);
                    Note(s,.018f,102,.177f,.35f,1);
                    break;
                case 7: // Two clock teeth and a bell.
                    Note(s,.017f,540,.067f,.43f,3);
                    Note(s,.075f,741,.068f,.32f,3);
                    Note(s,.101f,1328,.236f,.32f,2);
                    break;
                case 8:
                    Note(s,.014f,1095,.164f,.32f,2);
                    Note(s,.049f,653,.19f,.37f,2);
                    Note(s,.089f,327,.154f,.36f,1);
                    break;
                case 9:
                    Note(s,.01f,152,.18f,.41f,1);
                    Note(s,.022f,493,.15f,.26f);
                    Note(s,.083f,741,.25f,.33f,2);
                    break;
                case 10:
                    for(int i=0;i<4;i++)
                        Note(s,.014f+i*.03f+i*i*.004f,642+145*i,.084f,.38f-i*.047f,2);
                    break;
                case 11: // Two pitches settle together.
                    Note(s,.023f,294,.255f,.32f);
                    Note(s,.047f,439,.25f,.28f);
                    Note(s,.049f,880,.116f,.23f,2);
                    break;
                case 12:
                    Note(s,.016f,1902,.12f,.32f,3);
                    Note(s,.031f,1400,.18f,.47f,2);
                    Note(s,.054f,987,.23f,.25f,2);
                    Note(s,.107f,2147,.078f,.14f,2);
                    break;
                case 13:
                    Whistle(s,.011f,391,.066f,.24f);
                    Note(s,.078f,194,.2f,.53f,2);
                    Note(s,.08f,316,.096f,.47f,1);
                    break;
                case 14:
                    Pop(s,.014f,135,.65f);
                    Whistle(s,.042f,842,.107f,.22f);
                    break;
                case 15:
                    Note(s,.01f,255,.235f,.59f,2);
                    Note(s,.021f,755,.172f,.35f,2);
                    Note(s,.087f,456,.105f,.25f,3);
                    break;
            }
            for(int i=0;i<s.Length;i++) s[i]=(float)(.91*Math.Tanh(1.49*s[i]));
            return Clip("장비 타격 "+NightCatalog.Family[family],s);
        }
    }
}
