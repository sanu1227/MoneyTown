using UnityEngine;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // One voice per stamp. The chain keeps its rhythm without layering
        // six more jingles on top of the weapon and the low heavy thump.
        static AudioClip SealSound(int seal)
        {
            var s=new float[Hz*9/20];
            if(seal==0 || seal==2) {
                // A crisp stick strike. Keep the sub bass free for a finisher.
                Note(s,0,seal==0?284:164,.107f,.73f,1);
                Note(s,0,seal==0?1260:925,.054f,.58f,3);
                if(seal==0) {
                    // Returning shards ring in reverse order.
                    Note(s,.009f,1710,.17f,.40f,2);
                    Note(s,.037f,1198,.21f,.38f,2);
                    Note(s,.073f,754,.28f,.34f,2);
                    Slide(s,.027f,.085f,942,385,.19f);
                } else {
                    // A charge breaks up in three short, falling pulses.
                    Slide(s,.003f,.14f,637,81,.34f);
                    for(int k=0;k<3;k++) {
                        Note(s,.011f+k*.042f,1404-k*475,.065f,.44f-.07f*k,3);
                        Note(s,.022f+k*.044f,272-k*62,.092f,.35f-.05f*k,1);
                    }
                }
            } else {
                // Same rising fifth for healing. The first 120 ms tell who
                // helped, even when a name or a balloon covers the art.
                Note(s,0,587,.28f,.31f);
                Note(s,.104f,880,.31f,.32f);
                switch(seal) {
                    case 1: // Press the patch down and zip it tight.
                        Note(s,0,352,.12f,.42f,3);
                        Slide(s,.012f,.082f,433,1175,.26f);
                        Note(s,.063f,1175,.15f,.22f,2);
                        break;
                    case 3: // Two beats under the pair of hearts.
                        Note(s,0,128,.24f,.43f,1);
                        Note(s,.084f,166,.22f,.36f,1);
                        Note(s,.084f,1175,.26f,.14f);
                        break;
                    case 4: // A sprung lid, then a little brass bell.
                        Slide(s,0,.082f,157,764,.35f);
                        Pop(s,0,205,.37f);
                        Note(s,.076f,1320,.31f,.37f,2);
                        break;
                    case 5: // A crunchy bite in two halves.
                        Pop(s,0,295,.51f);
                        Note(s,.016f,1582,.08f,.29f,3);
                        Pop(s,.052f,512,.38f);
                        Note(s,.064f,974,.11f,.25f,3);
                        break;
                }
            }
            return Clip("도장 "+Roster.Seals[seal],s);
        }
    }
}
