using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    internal readonly partial struct DuoArt
    {
        // Outfits belong to the 16 rescue crews. The little badge on the
        // other side of the ring is the separately drawn weapon department.
        static readonly int[] CapColors={
            Ruby,0x00bcac,Blue,Milk, Ruby,Grape,Gold,0xbf7436,
            0x00bcac,Raspberry,Grape,0xfa6eb2, Sky,0x7994b8,Blue,White
        };
        void CapBand(Vector2 p,int width,int tint)
        {
            Box(p,Vector2.right,width+3,7,Ink);
            Box(p,Vector2.right,width,4,tint);
        }
        void CapCrown(Vector2 p,float top,int tint)
        {
            var u=Vector2.right;
            var v=Vector2.up;
            Quad(p-29*u-22*v,p+29*u-22*v,p+top*u,p-top*u,Ink);
            Quad(p-25*u-18*v,p+25*u-18*v,p+(top-4)*u-3*v,p-(top-4)*u-3*v,tint);
        }
        void CapDome(Vector2 p,int tint)
        {
            for(int layer=0;layer<2;layer++) {
                int first=mesh.currentVertCount;
                for(int k=0;k<=12;k++) {
                    Point(p+(layer==0?30:26)*circle[(18+k)%24],layer==0?Ink:tint);
                    if(k>1) mesh.AddTriangle(first,first+k-1,first+k);
                }
            }
        }
        void DuckUniform(int i,Vector2 head)
        {
            var u=Vector2.right;
            var v=Vector2.up;
            var p=head-30*v;
            int color=CapColors[i];
            if(scale.x<.39f) {
                // The combat log has only 38 units, half the size of a patch.
                CapCrown(p,31,color);
                CapBand(p,34,Milk);
                return;
            }
            switch(i) {
                case 0: // A striped launch cone with a spark at the fuse.
                    Quad(p-34*u,p-2*u-35*v,p+2*u-35*v,p+34*u,Ink);
                    Quad(p-26*u,p-2*u-29*v,p+2*u-29*v,p+26*u,Ruby);
                    Quad(p-10*u-20*v,p+10*u-20*v,p+16*u-13*v,p-16*u-13*v,White);
                    CapBand(p,34,Blue);
                    Emblem(p-34*v,15,Ink);
                    Emblem(p-34*v,10,Sun);
                    break;
                case 1: // Repair crew. A wing nut with two lugs.
                    CapDome(p,color);
                    for(int side=-1;side<=1;side+=2) {
                        var n=p+22*side*u-18*v;
                        Disk(n,12,Ink); Disk(n,8,Milk);
                    }
                    CapBand(p,36,color);
                    Disk(p-10*v,13,Ink,4);
                    Disk(p-10*v,9,White,4);
                    Disk(p-10*v,4,Ink,4);
                    break;
                case 2: // Peaked patrol cap.
                    Quad(p-25*u,p-43*u-19*v,p-32*v,p+25*u,Ink);
                    Quad(p-25*u,p-32*v,p+43*u-19*v,p+25*u,Ink);
                    Quad(p-20*u-3*v,p-35*u-17*v,p-27*v,p+20*u-3*v,Blue);
                    Quad(p-20*u-3*v,p-27*v,p+35*u-17*v,p+20*u-3*v,Blue);
                    CapBand(p,33,Gold);
                    Emblem(p-16*v,10,Sun);
                    break;
                case 3: // First aid kiosk.
                    Quad(p-27*u,p-38*u-25*v,p+38*u-25*v,p+27*u,Ink);
                    Quad(p-24*u-4*v,p-32*u-21*v,p+32*u-21*v,p+24*u-4*v,White);
                    CapBand(p,32,White);
                    Box(p-11*v,u,11,4,0x00927a);
                    Box(p-11*v,u,4,11,0x00927a);
                    break;
                case 4: // Racing goggles.
                    CapBand(p,39,Ruby);
                    for(int side=-1;side<=1;side+=2) {
                        var n=p+17*side*u-7*v;
                        Disk(n,18,Ink); Disk(n,14,White); Disk(n,11,Blue);
                        Box(n,new Vector2(.707f,-.707f),8,3,Sky);
                    }
                    break;
                case 5: // Camera and red shutter.
                    Box(p-20*v,u,17,9,Ink);
                    Box(p+22*u-23*v,u,8,6,Ruby);
                    Box(p-8*v,u,35,16,Ink);
                    Box(p-8*v,u,31,12,color);
                    Box(p-23*u-12*v,u,5,3,Milk);
                    Disk(p-7*v,18,Ink); Disk(p-7*v,14,White);
                    Disk(p-7*v,11,Blue); Disk(p-4*u-11*v,4,Sky,2);
                    break;
                case 6: // Power crew.
                    CapDome(p,Gold);
                    Box(p-15*v,u,10,15,Ink);
                    Box(p-14*v,u,6,14,Sun);
                    CapBand(p,37,Sun);
                    Quad(p-8*u-5*v,p+3*u-19*v,p+1*u-10*v,p+10*u-10*v,Ink);
                    Quad(p-8*u-5*v,p+10*u-10*v,p-3*u+4*v,p-2*u-5*v,Ink);
                    break;
                case 7: // Cardboard parcel and paper tag.
                    Box(p-9*v,u,32,15,Ink);
                    Box(p-9*v,u,28,11,color);
                    CapBand(p-20*v,37,Gold);
                    Box(p-9*v,u,6,14,Milk);
                    Box(p+17*u-v,new Vector2(.9f,.44f),9,14,Ink);
                    Box(p+17*u-v,new Vector2(.9f,.44f),6,10,Sun);
                    break;
                case 8: // The exchange counter.
                    CapCrown(p,38,color);
                    CapBand(p,41,White);
                    for(int side=-1;side<=1;side+=2) {
                        var n=p+side*5*v-11*v;
                        Box(n,u,12,2,Ink);
                        Quad(n+10*side*u-5*v,n+20*side*u,n+10*side*u+5*v,n+9*side*u,Ink);
                    }
                    break;
                case 9: // Marching band shako and plume.
                    Disk(p+29*u-26*v,13,Ink);
                    Disk(p+29*u-26*v,9,Milk);
                    CapCrown(p,31,Raspberry);
                    CapBand(p-20*v,31,Sun);
                    CapBand(p,35,Gold);
                    Disk(p-10*v,8,Milk,2);
                    break;
                case 10: // Joystick headset.
                    CapBand(p+3*v,42,Grape);
                    Box(p-13*v,u,4,12,Ink);
                    Disk(p-24*v,13,Ink); Disk(p-24*v,9,Ruby); Disk(p-4*u-28*v,3,White,2);
                    for(int side=-1;side<=1;side+=2) {
                        var n=p+40*side*u+16*v;
                        Box(n,u,10,19,Ink); Box(n,u,6,15,0xe75ad6);
                    }
                    break;
                case 11: // Matching bows.
                    for(int side=-1;side<=1;side+=2) {
                        var n=p+23*side*u-7*v;
                        Disk(n,18,Ink,3); Disk(n,14,color,3);
                        Box(n,u,8,3,Milk);
                    }
                    Disk(p-7*v,15,Ink); Disk(p-7*v,11,Ruby);
                    Disk(p-4*u-11*v,3,White,2);
                    break;
                case 12: // Shaved ice and cherry.
                    for(int k=-1;k<=1;k++) Disk(p+17*k*u+(Mathf.Abs(k)*8-15)*v,17,Ink);
                    for(int k=-1;k<=1;k++) Disk(p+17*k*u+(Mathf.Abs(k)*8-15)*v,13,White);
                    Disk(p-4*u-28*v,10,Ink); Disk(p-4*u-28*v,7,Ruby);
                    CapBand(p,34,Sky);
                    break;
                case 13: // A salvaged saucepan.
                    Box(p-11*v,u,29,15,Ink); Box(p-11*v,u,25,11,color);
                    Box(p+38*u-14*v,u,17,7,Ink); Box(p+38*u-14*v,u,13,3,Orange);
                    Disk(p-12*u-12*v,5,White,2);
                    CapBand(p,32,Sky);
                    break;
                case 14: // Winged pilot cap.
                    CapCrown(p,29,Blue);
                    for(int side=-1;side<=1;side+=2) {
                        var n=p+34*side*u-12*v;
                        var axis=new Vector2(.91f,-.42f*side);
                        Box(n,axis,18,8,Ink);
                        Box(n,axis,15,4,Milk);
                    }
                    Emblem(p-11*v,12,Sun);
                    CapBand(p,32,White);
                    break;
                case 15: // Puffy chef's hat.
                    for(int k=-1;k<=1;k++) Disk(p+23*k*u+(Mathf.Abs(k)*8-21)*v,21,Ink);
                    for(int k=-1;k<=1;k++) Disk(p+23*k*u+(Mathf.Abs(k)*8-21)*v,17,Milk);
                    CapBand(p+v,33,White);
                    break;
            }
        }
    }
}
