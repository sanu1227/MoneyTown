using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static AudioClip BroadcastSound(int scene)
        {
            var s=new float[Hz];
            switch(scene) {
                case 0: // Clocking out
                    Note(s,0,175,.18f,.28f,1);
                    Note(s,.035f,1109,.29f,.23f,2);
                    Note(s,.147f,1661,.6f,.21f,2);
                    break;
                case 1: // A hot mic and a record stop
                    Note(s,0,1384,.12f,.15f,3);
                    VinylBrake(s,.047f,.45f,.27f);
                    Pop(s,.41f,166,.20f);
                    break;
                case 2: // Party cannon
                    Note(s,0,46,.55f,.34f,1);
                    Note(s,.023f,189,.13f,.172f,3);
                    for(int j=0;j<4;j++) Pop(s,.09f+.067f*j,850-109*j,.159f);
                    break;
                case 3: // Pulse and the ward monitor
                    for(int j=0;j<2;j++) {
                        Note(s,j*.174f,86,.15f,.34f,1);
                        Note(s,j*.174f+.012f,622+j*303,.19f,.172f);
                    }
                    break;
                case 4: // A very small audience
                    for(int j=0;j<8;j++) Note(s,j*.051f,312+j%3*97,.086f,.179f,3);
                    Whistle(s,.16f,695,.44f,.15f);
                    break;
                default: // Loose change
                    for(int j=0;j<5;j++) {
                        float at=.142f*j-.014f*j*j;
                        Note(s,at,1110+j%3*317,.27f,.155f,2);
                        Note(s,at+.013f,434+j*76,.13f,.115f,1);
                    }
                    break;
            }
            return Clip("방송 사고 "+scene,s);
        }

        // Snap, ink pad and wooden desk. The return sound varies with
        // the form: time clock, pile-up, till, heart, copier and gavel.
        static void Desk(float[] s,float at,float strength)
        {
            Note(s,at,106,.29f,.33f*strength,1);
            Note(s,at+.014f,223,.13f,.19f*strength,3);
            Note(s,at+.096f,361,.063f,.12f*strength,3);
        }
        static AudioClip StampCue(int code)
        {
            var s=new float[Hz];
            Desk(s,0,1);
            switch(code) {
                case 0:
                    Note(s,.114f,1047,.57f,.25f,2); Note(s,.213f,1568,.59f,.18f,2); break;
                case 1:
                    Desk(s,.17f,.72f); Note(s,.21f,54,.54f,.34f,1); break;
                case 2:
                    for(int i=0;i<4;i++) Note(s,.107f+i*.061f,1318-163*i,.33f,.19f,2);
                    break;
                case 3:
                    Note(s,.1f,746,.149f,.22f); Note(s,.311f,988,.28f,.19f); break;
                case 4:
                    VinylBrake(s,.11f,.31f,.22f);
                    Note(s,.39f,633,.16f,.22f,3); break;
                case 5:
                    Note(s,.05f,552,.25f,.17f,1);
                    Desk(s,.285f,.85f); Desk(s,.456f,.56f); break;
            }
            return Clip("계약서   "+ClauseTicket.Names[code],s);
        }

        static int BandSound(int level,int face) => level!=NightBand.Inferno?level-1:
            face==NightBand.Cake?6:face>NightBand.Blast?5:4;
        static AudioClip BandJingle(int code)
        {
            var s=new float[Hz];
            switch(code) {
                case 0: // A paper bag opens and an apple bounces.
                    Pop(s,.01f,390,.38f);
                    Note(s,.11f,880,.21f,.24f,2);
                    Note(s,.23f,1109,.36f,.23f,2);
                    break;
                case 1:
                    for(int i=0;i<3;i++) Note(s,.02f+i*.097f,495+253*i,.24f,.23f,1);
                    break;
                case 2: // Metal brim
                    Desk(s,0,.72f);
                    Note(s,.017f,1139,.29f,.27f,2);
                    Note(s,.019f,1894,.23f,.15f,3);
                    break;
                case 3:
                    Note(s,.006f,117,.31f,.36f,1);
                    Note(s,.19f,147,.31f,.31f,1);
                    Note(s,.318f,698,.32f,.19f,2);
                    break;
                case 4:
                    Pop(s,.018f,139,.66f);
                    Note(s,.012f,69,.54f,.42f,1);
                    Desk(s,.09f,.64f);
                    break;
                case 5:
                    VinylBrake(s,.002f,.29f,.35f);
                    Pop(s,.274f,584,.23f);
                    Note(s,.32f,334,.23f,.18f,3);
                    break;
                case 6:
                    int[] bells={659,784,1047,1318,1568};
                    for(int i=0;i<bells.Length;i++) Note(s,.016f+.083f*i,bells[i],.51f,.19f,2);
                    Note(s,.328f,523,.53f,.19f);
                    break;
            }
            return Clip("완장 "+code,s);
        }
        static AudioClip TicketSound(int id)
        {
            var cue=(Surprise)(id-RevealCue);
            float duration=id<RevealCue?.45f:cue==Surprise.Normal?.24f:cue==Surprise.Ride?.73f:cue==Surprise.Mask?2.43f:cue==Surprise.Visitor?2.27f:cue==Surprise.Clause?7.18f:cue==Surprise.Signal?6.05f:cue==Surprise.Gold?5.3f:cue==Surprise.Black?2.75f:1.53f;
            var samples=new float[(int)(duration*Hz)];
            if(id==PunchCue) {
                Note(samples,0,103,.19f,.48f,1);
                Note(samples,.015f,711,.061f,.31f,3);
                Note(samples,.058f,434,.11f,.24f,1);
                Note(samples,.072f,1320,.21f,.13f,2);
            } else if(id==DealCue) {
                for(int i=0;i<4;i++) Note(samples,i*.029f,888+i*144,.076f,.19f,3);
                Note(samples,.12f,659,.19f,.20f);
            } else if(id==SpinCue) {
                for(int i=0;i<TicketPress.Count;i++) {
                    float time=TicketPress.Beat(i);
                    Note(samples,time,1060-78*i,.051f,.26f,2);
                    Note(samples,time,169+32*i,.057f,.24f,1);
                }
            } else if(cue==Surprise.Normal) {
                Note(samples,0,317,.14f,.28f,1);
                Note(samples,.024f,880,.203f,.21f);
            } else if(cue==Surprise.Lucky) {
                int[] notes={392,494,587,784,988,1175,1568};
                for(int i=0;i<notes.Length;i++) Note(samples,i*.073f,notes[i],.48f,.293f,i==6?2:0);
                Note(samples,.45f,196,.74f,.31f,1);
                Tambourine(samples,.48f,770,.19f);
                Note(samples,.77f,1976,.52f,.18f,2);
            } else if(cue==Surprise.Unlucky) {
                Note(samples,0,63,.58f,.43f,1);
                VinylBrake(samples,.03f,.53f,.28f);
                for(int i=0;i<3;i++) {
                    float f=278-i*46;
                    Note(samples,.44f+i*.19f,f,.47f,.34f);
                    Note(samples,.44f+i*.19f,1.04f*f,.38f,.16f,3);
                }
                Note(samples,.86f,76,.63f,.38f,1);
            } else if(cue==Surprise.Mask) {
                // A zip, two rubber footfalls, then a slightly flat fanfare.
                for(int i=0;i<13;i++) Note(samples,.019f*i,1280-51*i,.057f,.12f,3);
                for(int step=0;step<2;step++) {
                    Note(samples,.29f+step*.17f,144-step*32,.156f,.37f,1);
                    Note(samples,.34f+step*.17f,566-step*75,.101f,.19f,2);
                }
                int[] horn={392,494,587,784,740,587,369};
                for(int i=0;i<horn.Length;i++) {
                    float at=.71f+i*.15f+(i>=4?.24f:0);
                    Note(samples,at,horn[i],i==6?.51f:.21f,.17f,2);
                    Note(samples,at+.012f,horn[i]*.503f,.24f,.19f);
                }
            } else if(cue==Surprise.Visitor) {
                // Park gate chime, a squeaky hinge, then a short answer.
                Note(samples,0,988,.26f,.24f,2);
                Note(samples,.13f,784,.45f,.25f,2);
                Note(samples,.30f,156,.14f,.26f,1);
                for(int i=0;i<5;i++) Note(samples,.4f+i*.04f,620+i*i*39,.072f,.073f);
                Note(samples,.82f,523,.24f,.19f);
                Note(samples,1.03f,659,.26f,.19f);
                Note(samples,1.23f,784,.49f,.15f,2);
                Note(samples,1.32f,1046,.68f,.19f,2);
            } else if(cue==Surprise.Clause) {
                // The front desk flips six folders and lands its seal at
                // tick 29. The park employee hears the reply at tick 67.
                for(int i=0;i<6;i++) {
                    float t=.03f+i*.2f;
                    Note(samples,t,197+61*i,.153f,.12f,3);
                    Note(samples,t+.043f,1748-119*i,.074f,.119f,3);
                    Note(samples,t+.075f,653+67*i,.168f,.09f,2);
                }
                Desk(samples,1.45f,1.19f);
                int[] tones={523,659,784,1047,988,784,587,554};
                for(int i=0;i<tones.Length;i++) {
                    float t=(i<4?1.63f:3.35f)+(i%4)*.169f;
                    Note(samples,t,tones[i],.57f,.219f);
                    Note(samples,t,tones[i]/2f,.397f,.146f,1);
                }
                VinylBrake(samples,3.345f,.42f,.11f);
                Desk(samples,4.78f,.61f);
                Note(samples,5.03f,494,.33f,.17f,2);
                Note(samples,5.35f,440,.53f,.13f,2);
                Desk(samples,6.43f,.43f);
            } else if(cue==Surprise.Signal) {
                // A test tone, four mic handoffs and a public-address chime.
                // The red light goes on at tick 29 (1.45 s), then leave some
                // space for the team to react before the closing whistle.
                Note(samples,0,688,.12f,.17f);
                VinylBrake(samples,.035f,.27f,.12f);
                for(int i=0;i<5;i++) {
                    float at=.24f+.17f*i+.01f*i*i;
                    Pop(samples,at,245+93*i,.17f);
                    Note(samples,at+.014f,1372-i*156,.105f,.097f,2);
                }
                Note(samples,1.45f,96,.47f,.32f,1);
                Tambourine(samples,1.46f,1074,.12f);
                int[] chime={659,523,587,392};
                for(int i=0;i<4;i++) {
                    float at=1.45f+i*.215f;
                    Note(samples,at,chime[i],.62f,.23f);
                    Note(samples,at,chime[i]*2f,.48f,.055f,2);
                }
                Pop(samples,2.91f,287,.2f);
                Whistle(samples,3.24f,507,.44f,.15f);
                Note(samples,4.87f,466,.29f,.097f,2);
                Note(samples,5.12f,932,.68f,.127f);
            } else if(cue==Surprise.Gold) {
                // Receipt printer, ascending calliope, a pause for the reveal,
                // then an awkward question and a tiny cash-drawer bell.
                for(int i=0;i<6;i++) {
                    Note(samples,i*.068f,182+27*i,.071f,.19f,3);
                    Note(samples,i*.068f,1328+67*i,.077f,.095f,2);
                }
                int[] notes={330,415,494,659,830,988,1318};
                for(int i=0;i<notes.Length;i++) {
                    float time=.49f+i*.101f;
                    Note(samples,time,notes[i],.39f,.22f);
                    Note(samples,time,notes[i]*.5f,.28f,.10f,1);
                }
                Note(samples,1.61f,98,.7f,.40f,1);
                Note(samples,1.63f,988,1.39f,.19f,2);
                Tambourine(samples,1.66f,1137,.16f);
                Whistle(samples,2.62f,618,.47f,.18f);
                Pop(samples,3.32f,286,.27f);
                Note(samples,3.86f,1661,1.16f,.14f,2);
                Note(samples,3.93f,1325,1.2f,.11f,2);
            } else if(cue==Surprise.Black) {
                VinylBrake(samples,0,.48f,.22f);
                for(int i=0;i<5;i++) Note(samples,.38f+i*.094f,275+i*110,.34f,.24f,2);
                Note(samples,1.04f,74,.87f,.42f,1);
                Note(samples,1.1f,884,1.28f,.21f,2);
                Note(samples,1.34f,875,1.08f,.15f,3);
                Pop(samples,2.1f,316,.25f);
            } else if(cue==Surprise.Odd) {
                for(int i=0;i<6;i++) Pop(samples,i*.107f,i%2==0?412+i*32:1066-i*34,.32f);
                Whistle(samples,.65f,484,.54f,.25f);
                Note(samples,1.03f,224,.32f,.36f,1);
            } else {
                Note(samples,0,164,.32f,.35f,1);
                Note(samples,.063f,740,.31f,.27f,2);
                Note(samples,.214f,554,.45f,.28f,2);
                Note(samples,.232f,277,.34f,.23f);
            }
            return Clip("추첨 "+(id-PunchCue),samples);
        }
    }
}
