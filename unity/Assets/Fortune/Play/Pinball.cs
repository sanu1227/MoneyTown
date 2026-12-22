using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // A pinball plunger in the space that will hold the result. All
        // coordinates are local to a single 296 x 54 mesh, y down.
        internal const float PlungerWidth=296,PlungerHeight=54;
        internal static float PinballPhase(float remaining,bool street)
        {
            // Follow the visible exchange, including its two ticks in flight.
            // No free-running clock or guesses about the result.
            const float fire=6;
            float span=(street?21:Technique.Windup(Technique.Basic,true))+HitBeat.Flight;
            return remaining<fire?1+Mathf.Clamp01(1-remaining/fire):
                Mathf.Clamp01((span-remaining)/(span-fire));
        }

        static Vector2 Rail(float x,float y) => new Vector2(x-PlungerWidth*.5f,y-PlungerHeight*.5f);

        void SpringWire(Vector2 a,Vector2 b,float thickness,int tint)
        {
            var edge=b-a;
            Box((a+b)*.5f,edge.normalized,edge.magnitude*.5f+1,thickness,tint);
        }

        internal void Pinball(float phase)
        {
            float coil=Mathf.Min(1,phase),release=Mathf.Max(0,phase-1);
            float loaded=coil*coil*(3-2*coil);
            // The striker recoils as soon as the ball leaves the spring.
            float fire=release*release*(2-release);
            float contact=Mathf.Clamp01(release*3);
            float piston=136-97*loaded+17*contact*(1-contact);
            float ball=Mathf.Max(piston+23,62+153*fire);
            var u=Vector2.right;
            Box(Rail(126,27),u,117,20,Indigo);
            Box(Rail(126,27),u,116,13,Ink);
            for(int side=-1;side<=1;side+=2) {
                Box(Rail(123,27+side*17),u,115,1.5f,0x6866b5);
                for(int j=0;j<4;j++)
                    Box(Rail(77+j*41,27+side*17),u,9,2,coil>=(j+1)*.25f?Sun:Slate);
            }
            Box(Rail(12,27),u,5,19,Slate);
            Box(Rail(15,27),u,2,14,Milk);
            // The same number of windings at every tension.
            for(int i=0;i<9;i++) {
                Vector2 Tip(int n) => Rail(Mathf.Lerp(17,piston-4,n/9f),
                    n==0 || n==9?27:18+(n%2)*18);
                SpringWire(Tip(i),Tip(i+1),2.2f,i%2==0?Aqua:0x488cdc);
            }
            Box(Rail(piston,27),u,5,17,Orange);
            Box(Rail(piston+2,26),u,3,16,Sun);
            if(release>.29f) {
                for(int i=-1;i<=1;i++) {
                    float left=Mathf.Max(piston+4,ball-(i==0?86:i<0?53:68));
                    float right=ball-11;
                    if(right>left) Box(Rail((left+right)*.5f,27+i*8),u,(right-left)*.5f,2,i==0?White:Aqua);
                }
            }
            var center=Rail(ball,27);
            Disk(center,24,Ink);
            Disk(center,21,Milk);
            Disk(center,18,Orange);
            Disk(center+new Vector2(-1,-2),16,Sun);
            Emblem(center,13,Ink);
            Glint(center+new Vector2(-11,-12),6);

            // A short ticket with a question mark. One fixed stop on the
            // rail, no fake near misses or hints about the target.
            Vector2 stub=Rail(263,27);
            Box(stub,u,27,23,Ink);
            Box(stub,u,24,21,Milk);
            Box(stub+Vector2.right*18,u,6,21,Sun);
            for(int i=-2;i<=2;i++) Box(stub+new Vector2(12,i*8),u,1.4f,2.2f,Ink);
            Disk(stub-new Vector2(24,0),5,Ink,2);
            Disk(stub+new Vector2(24,0),5,Ink,2);
        }
    }
}
