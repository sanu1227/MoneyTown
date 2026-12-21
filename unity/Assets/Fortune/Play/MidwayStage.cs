using UnityEngine;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    internal partial struct MidwayInk
    {
        // Independent motion in the distance, on the playable floor and in the
        // foreground. The track is attached to the venue, not to the HUD.
        public void Draw(bool front)
        {
            if(scene.Display) {
                if(scene.Road.Visible) RoadVehicle(scene.Road);
                else StuntProp(front);
                return;
            }
            if(front) {
                Foreground();
                if(scene.Stunt.Scale>0) StuntProp(true);
                return;
            }
            if(scene.Arena) Rink();
            TrackPosition(out float x,out float y);
            if(scene.Active) {
                Glow(x,y,191,136,Lamp,.59f*Fire);
                Glow(x,340,205,35,Lamp,.41f*Fire);
            }
            Attraction(x,y);
            At(0,0);
            if(!scene.Arena && Zone==26) PierPosts();
            if(scene.Strength!=0) Horizon();
            if(scene.Arena) {
                ShowDeck();
                At(0,0);
            }
            if(scene.Active) {
                Glow(x,y,114*Fire,96*Fire,Lamp,.26f*Fire);
                if(scene.Strength>0) SendParcel(x,y);
                ReceiverMarks();
            }
            if(!scene.Arena) StreetSet(scene.Course);
            FloorMarks();
            if(scene.Road.Visible) RoadPaint(scene.Road);
            if(scene.Stunt.Scale>0) StuntProp(false);
        }

        float RideFocus => scene.Active?SmoothStep(0,1,Fire*1.44f):0;

        internal void TrackPosition(out float x,out float y)
        {
            float focus=RideFocus;
            float u=Time+scene.Step*.81f;
            float drift=Sin(u*.72f);
            x=800+Left*(scene.Arena?354+94*drift:373+177*drift);
            y=221+13*Cos(u*1.4f);
            bool transit=Zone==9 || Zone>=25 || Zone==20 || Zone==10 || Zone==13;
            if(transit) {
                float span=Zone==27?2580:2048;
                x=800+Left*(Repeat(u*(Zone==27?289:169),span)-span/2);
                y=Zone==29 || Zone==28?211:239;
            }
            // Leave a strip of floor above both rear portraits. Passing
            // vehicles follow the curved far edge, which rises at centre.
            if(scene.Arena) {
                if(transit) {
                    float edge=SmoothStep(0,1,InverseLerp(180,610,Abs(x-800)));
                    y=Lerp(94,164,edge)+(y-239)*.45f;
                } else {
                    y=158+(y-221)*.68f;
                    // The shoal has a long trailing tail. Fireworks launch
                    // over the rim, with the side bursts clear of the boss.
                    if(Zone==6) x=800+Left*(394+54*drift);
                    if(Zone==21) { x=800+Left*(346+60*drift); y-=39; }
                }
            }
            // Rides pull alongside the playfield when the matching ticket is
            // revealed. Never cover the central result placard with the prop.
            float side=scene.Good?-1:1;
            if(Zone==27 && !scene.Arena) side=Left;
            x=Lerp(x,800+side*(scene.Arena?387:517),focus);
            y=Lerp(y,238,focus);
            if(Zone==4) y-=Abs(Sin(Time*2.54f))*44;
            if(Zone==16) y+=10*Sin(Time*2);
            if(Zone==1 || Zone==3) y+=8*Sin(Time*3);
            if(Zone==28 && scene.Arena) y=CabinRail(x)+87*CabinSize(x);
            FollowTrack(ref x,ref y);
        }

        internal void Attraction(float x,float y)
        {
            if(scene.Arena && Zone!=28) {
                float distance=SmoothStep(0,1,InverseLerp(170,396,Abs(x-800)));
                trackScale=Lerp(Zone==21?.54f:Lerp(.55f,.76f,distance),1,RideFocus);
                trackX=x;
                trackY=y;
                At(0,0);
            }
            switch(scene.Area) {
                case 0: Arcade(x,y); break;
                case 1: Coast(x,y); break;
                case 2: Counter(x,y); break;
                case 3: Midnight(x,y); break;
                case 4: Parade(x,y); break;
                default: Departure(x,y); break;
            }
            trackScale=0;
        }

        void Horizon()
        {
            // Two depths of independent drift. Keep most of the contrast at
            // the corners and the whole melee clean for the players.
            float depth=scene.Strength==1?.42f:1;
            switch(scene.Area) {
                case 0:
                    for(int i=0;i<14;i++) {
                        float x=(71+131*i+scene.Pan)%1654;
                        float y=132+(i*79)%181;
                        float life=Pow(Max(0,Sin(i*17+Time*2.1f)),5);
                        Spark(x,y,life*(11+6*(i%2)),i%3==1?Sky:White,life*depth);
                    }
                    break;
                case 1:
                    for(int i=0;i<28;i++) {
                        float t=Repeat(i*.716f+Time*(.13f+.023f*(i%5)),1);
                        float x=(58+i*217)%1642+18*Sin(t*6+i);
                        float y=326-t*232;
                        if(Zone==8) {
                            Spark(x,100+232*t,3+3*(i%3),White,Sin(t*PI)*depth);
                        } else if(Zone==6 || Zone==5) {
                            float r=(3+i%7)*(.72f+t*.38f);
                            Arc(x,y,r,r,0,Tau,1.6f,Sky,Sin(t*PI)*.8f*depth);
                            Dot(x-2,y-2,r*.28f,White,Sin(t*PI)*depth);
                        } else {
                            E(x,245+t*85,22*t,2,White,.62f*Sin(t*PI)*depth);
                        }
                    }
                    break;
                case 2:
                    for(int i=0;i<7;i++) {
                        float t=Repeat(Time*.4f+i*.61f,1);
                        float x=214+i*218+15*Sin(t*7+i*3);
                        Glow(x,321-107*t,20+31*t,26+52*t,Cream,.24f*Sin(t*PI)*depth);
                    }
                    break;
                case 3:
                    for(int i=0;i<18;i++) {
                        float t=Repeat(i*.87f+Time*.15f,1);
                        Glow(58+i*95+25*Cos(Time+i),362-t*261,6+i%3*6,10+i%4*5,
                            i%3==0?Sky:Pink,Sin(t*PI)*.75f*depth);
                    }
                    break;
                case 4: Confetti(127,330,22,.74f*depth); break;
                default:
                    for(int i=0;i<9;i++) {
                        float t=Repeat(Time*(.12f+i*.012f)+i*.417f,1);
                        float x=-90+1780*t,y=134+19*i;
                        E(x,y,60*Sin(PI*t),2,Cream,Sin(t*PI)*.52f*depth);
                    }
                    break;
            }
        }

        void Confetti(float start,float end,int pieces,float alpha)
        {
            for(int i=0;i<pieces;i++) {
                float t=Repeat(Time*(.21f+.037f*(i%3))+i*.781f,1);
                float x=(i*137+43)%1600+32*Sin(t*5+i),y=Lerp(start,end,t);
                int c=i%4==0?Cherry:i%4==1?Sky:i%4==2?Gold:Pink;
                float w=Cos(Time*4+i)*6;
                Q(x-w,y-6,x+w,y-4,x+w+3,y+6,x-w+3,y+4,c,alpha*Sin(t*PI));
            }
        }

        // The emitted objects travel along gravity arcs. The endpoints depend
        // only on the public wheel result. Impact rings under fighters are in
        // a separate pass and don't create extra contacts or hidden damage.
        void SendParcel(float x,float y)
        {
            for(int i=0;i<10;i++) {
                float u=Clamp01((scene.Progress-.041f*i)/.47f);
                if(u<=0 || u>=1) continue;
                if(scene.ReceiverCount==0) return;
                var dest=scene.Receivers[i%scene.ReceiverCount];
                float dx=Lerp(x,dest.x,u);
                float dy=Lerp(y,dest.y-10,u)-4*u*(1-u)*(80+14*(i%6));
                float size=7+6*Sin(u*PI);
                Glow(dx,dy,size*3,size*3,Lamp,.71f);
                switch(scene.Area) {
                    case 0: case 4:
                        Star(dx,dy,size+3,K,u*6); Star(dx,dy,size,scene.Good?Gold:Cherry,u*6);
                        Dot(dx-2,dy-2,3,White); break;
                    case 1:
                        Ball(dx,dy,size*.81f,scene.Good?Sky:Pink,scene.Good?Blue:Cherry,2); break;
                    case 2:
                        Tile(dx,dy,size*1.6f,size*1.48f,2,Peach,2);
                        Box(dx,dy,5,size*1.47f,Lamp); Box(dx,dy-3,1.6f*size,4,Lamp);
                        break;
                    case 3:
                        Spark(dx,dy,size*1.47f,Lamp);
                        Dot(dx,dy,3,White); break;
                    case 5:
                        Q(dx-size,dy-3,dx+size-3,dy-9,dx+size+1,dy+4,dx-size+3,dy+10,K);
                        Q(dx-size+2,dy-2,dx+size-5,dy-6,dx+size-2,dy+3,dx-size+4,dy+7,Lamp);
                        break;
                }
            }
        }

        void ReceiverMarks()
        {
            float a=Fire*(scene.Strength==0?1:SmoothStep(0,1,scene.Progress*3));
            for(int i=0;i<scene.ReceiverCount;i++) {
                var dest=scene.Receivers[i];
                float y=dest.y-2;
                float r=68+7*Sin(Time*6)+29*scene.Progress;
                Glow(dest.x,y-47,r,118,Lamp,.55f*a);
                Arc(dest.x,y,r+4,r*.25f+3,0,Tau,11,K,a*.64f);
                Arc(dest.x,y,r,r*.25f,0,Tau,5,Lamp,a);
                for(int j=0;j<4;j++) {
                    float t=Time*3+Tau*j/4;
                    Spark(dest.x+r*Cos(t),y+Sin(t)*r*.25f,10,Lamp,a);
                }
            }
        }

        // A low-contrast, moving floor under the boss. Each district has
        // a distinct track even when the tilt and shake settings are off.
        void Rink()
        {
            float x=800,y=470-54*scene.Roll,spin=Time*.46f;
            float light=scene.Spinning?.52f:scene.Active?.38f*Fire:.12f;
            int c=scene.Active?Lamp:scene.Area==1?Blue:scene.Area==3?Berry:scene.Area==5?Navy:Cherry;
            float alpha=.13f+light*.28f;
            switch(scene.Area) {
                case 0:
                    for(int i=0;i<20;i++) {
                        float t=i*Tau/20+spin*.5f;
                        Arc(x,y,459,152,t,t+.24f,22,i%2==1?c:White,alpha);
                        E(x+507*Cos(t),y+170*Sin(t),14,6,K,alpha);
                        E(x+507*Cos(t),y+170*Sin(t),11,4,i%2==1?White:Gold,alpha*2);
                    }
                    break;
                case 1:
                    for(int i=0;i<5;i++) {
                        float t=Repeat(i*.2f+spin*.38f,1);
                        float r=160+645*t;
                        Arc(x,y,r,r*.35f,0,Tau,5,White,Sin(t*PI)*alpha*1.81f);
                        for(int j=0;j<6;j++) {
                            float pos=j*Tau/6+t*2+i;
                            Arc(x,y,r-12,r*.35f-8,pos,pos+.55f,6,c,Sin(t*PI)*alpha);
                        }
                    }
                    break;
                case 2:
                    for(int i=0;i<2;i++) {
                        float line=y-107+202*i;
                        Box(800,line,1600,50,K,alpha*.45f);
                        L(0,line-25,1600,line-25,4,White,alpha*1.4f);
                        L(0,line+25,1600,line+25,4,White,alpha*1.4f);
                        for(int k=0;k<16;k++) {
                            float pos=Repeat(k*112+(i==0?1:-1)*Time*93,1792)-100;
                            float toward=pos+(i==0?1:-1)*24;
                            L(pos,line-17,toward,line,11,c,alpha);
                            L(pos,line+17,toward,line,11,c,alpha);
                        }
                    }
                    break;
                case 3:
                    for(int i=0;i<60;i++) {
                        float t=Tau*i/60+spin*.27f;
                        float r=i%5==0?373:432;
                        L(x+454*Cos(t),y+167*Sin(t),x+r*Cos(t),y+r*.36f*Sin(t),i%5==0?10:6,c,alpha*1.15f);
                    }
                    Arc(x,y,476,177,0,Tau,5,c,alpha);
                    Arc(x,y,482,181,0,Tau,3,White,alpha*2);
                    L(x,y,x+418*Cos(spin*2),y+149*Sin(spin*2),7,c,alpha);
                    L(x,y,x-261*Cos(spin*.5f),y-90*Sin(spin*.5f),18,K,alpha*.9f);
                    break;
                case 4:
                    for(int i=0;i<4;i++) {
                        float px=x+558*Sin(i*1.75f+spin*1.44f);
                        float py=y+125*Cos(i*4.9f+spin*2);
                        int stage=i==0?Sky:i==1?Pink:i==2?Gold:White;
                        Glow(px,py,304,95,stage,.45f+light);
                        Arc(px,py,186,57,0,Tau,4,White,alpha*2);
                        Q(221+i*408,42,262+i*408,42,px+155,py,px-155,py,stage,.064f+light*.1f);
                    }
                    break;
                default:
                    for(int i=0;i<2;i++) {
                        float dir=i==0?-1:1;
                        L(x+dir*211,198,x+dir*704,811,14,White,alpha*1.7f);
                        L(x+dir*221,198,x+dir*714,811,6,c,alpha);
                        for(int k=0;k<9;k++) {
                            float t=Repeat(Time*.32f+k/9f,1);
                            float px=x+dir*(229+470*t),py=236+545*t;
                            L(px,py,px+dir*38,py+41,14,c,alpha);
                            E(px+91*dir,py,13,6,Gold,Sin(t*PI)*.85f);
                            Glow(px+91*dir,py,40,19,White,Sin(t*PI)*.87f);
                        }
                    }
                    break;
            }
        }

        void FloorMarks()
        {
            At(0,0);
            if(scene.Active) {
                float y=Lerp(317,664,scene.Progress);
                E(800,y,760,65,Lamp,Fire*.16f);
                for(int i=0;i<3;i++) {
                    float x=800+(i-1)*515;
                    Arc(x,y,255,43,0,PI,4,Lamp,Fire*.64f);
                }
            }
            if(scene.Impact<=0) return;
            float a=scene.Impact;
            float reach=43+103*scene.ImpactAge;
            float mx=scene.Contact.x,my=Min(scene.Floor-17,scene.Contact.y);
            if(!scene.Arena) SurfaceImpact(mx,my,reach,a);
            Arc(mx,my,reach,reach*.27f,0,Tau,4,scene.Area==1?Sky:Gold,a*.66f);
            Glow(mx,my,reach,.3f*reach,White,a*.43f);
        }

        // Kinetic accents at the feet, before recoil moves the body. This is
        // the same ground used for movement. No extra combat roll or contact.
        void SurfaceImpact(float x,float y,float size,float alpha)
        {
            float t=scene.ImpactAge;
            float hop=4*t*(1-t);
            switch(StreetMap.Floor(Zone)) {
                case StreetMap.Surface.Drift:
                    for(int i=0;i<8;i++) {
                        float phase=i*Tau/8+.21f;
                        float px=x+Cos(phase)*size*1.15f;
                        float py=y+Sin(phase)*size*.24f;
                        E(px,py,10,3,Sky,alpha*.62f);
                        py-=(23+i%3*22)*hop;
                        E(px,py,5,6+6*hop,Blue,alpha);
                        E(px-1,py-2,3,5+4*hop,White,alpha);
                    }
                    Arc(x,y,size*1.41f,size*.32f,.1f,3,3,Sky,alpha*.85f);
                    break;
                case StreetMap.Surface.Spring:
                    for(int i=0;i<5;i++) {
                        float length=(i-2)*size*.57f, height=(i%2==0?44:63)*hop;
                        L(x+length,y+2,x+length,y-height,5,Gold,alpha*.54f);
                        E(x+length,y-height,12,5,Cream,alpha);
                    }
                    Arc(x,y-24*hop,size,size*.26f,0,Tau,3,Gold,alpha);
                    break;
                case StreetMap.Surface.Ice:
                    for(int i=0;i<9;i++) {
                        float angle=i*Tau/9+.19f;
                        float dx=Cos(angle)*size*1.25f,dy=Sin(angle)*size*.32f;
                        float mx=x+.68f*dx-7,my=y+.61f*dy+4;
                        L(x+dx*.28f,y+dy*.28f,mx,my,4,0x2c529b,alpha);
                        L(mx,my,x+dx,y+dy,3,White,alpha);
                        L(mx,my,x+dx-14,y+dy*.5f,2,Sky,alpha);
                        if(i%2==0) T(x+dx-7,y+dy,x+dx+6,y+dy+2,x+dx-12,y+dy-hop*31,Sky,alpha);
                    }
                    break;
                case StreetMap.Surface.Belt:
                    for(int i=0;i<4;i++) {
                        float px=x+Left*(size+i*22);
                        L(px,y-16,px+Left*17,y,6,Gold,alpha);
                        L(px,y+16,px+Left*17,y,6,Cream,alpha);
                        L(x-Left*(i+2)*29,y-13+9*i,x-Left*(size+32*i),y-13+9*i,3,Gold,alpha);
                    }
                    break;
                case StreetMap.Surface.Wind:
                    for(int i=0;i<7;i++) {
                        float px=x+Left*(size*1.3f-53+i*17),py=y-9-hop*(14+9*(i%4));
                        L(px,py,px+35*Left,py-10,3,White,alpha*.86f);
                        Q(px,py-1,px+12,py-10,px+18,py-5,px+4,py+4,i%2==0?Gold:Sky,alpha);
                    }
                    break;
                default:
                    for(int i=0;i<9;i++) {
                        float phase=i*Tau/9+.12f;
                        float px=x+Cos(phase)*size,py=y+Sin(phase)*size*.29f;
                        E(px,py-17*hop,6+7*hop,3+4*hop,i%2==1?Cream:Peach,alpha*.69f);
                    }
                    break;
            }
        }

        void Foreground()
        {
            float bottom=scene.Floor;
            float bob=scene.Strength==0?0:5*Sin(Time*2.3f);
            // The front edges of the stage leave the HP strips and the
            // middle of the playing surface unobstructed.
            for(int i=0;i<2;i++) {
                float side=i==0?1:-1;
                float j=scene.Pan*.57f;
                float x=(i==0?0:1600)+j;
                At(x,bottom,1,0,side);
                switch(scene.Area) {
                    case 0:
                        Q(-42,-67,144,-15,146,24,-48,24,K);
                        Q(-40,-59,138,-11,137,11,-40,-22,Cherry);
                        L(-20,-54,135,-11,4,Cream);
                        for(int b=0;b<4;b++) Bulb(13+31*b,-32+b*7,7,Lamp,
                            Fire>0 || (b+i+(int)(Time*6))%4<2);
                        break;
                    case 1: Foam(bob*side); break;
                    case 2:
                        Tile(39,2,211,52,7,0x55507a,5);
                        for(int b=0;b<4;b++) DrawWheel(11+36*b,0,15);
                        L(-30,-21,136,-21,5,Cream);
                        break;
                    case 3:
                        for(int jolt=0;jolt<5;jolt++)
                            Glow(-4+39*jolt,2+jolt*3+bob,128,62+8*Sin(jolt+Time),i==0?Blue:Berry,.44f);
                        for(int jolt=0;jolt<3;jolt++)
                            Spark(16+28*jolt,-28-jolt*9+bob*side,10+jolt*3,Lamp,.82f);
                        break;
                    case 4:
                        for(int b=0;b<3;b++) {
                            float height=-17+9*b+Sin(Time*1.6f+b*3)*8;
                            Ball(6+b*39,height,29-b*3,b==0?Cherry:b==1?Gold:Teal,b==0?Berry:b==1?Peach:Blue,3);
                        }
                        break;
                    default:
                        float end=-6-24*Fire;
                        L(-39,-51,151,end,32,K);
                        L(-39,-51,151,end,24,Cream);
                        for(int b=0;b<4;b++) {
                            float dy=Lerp(-51,end,(51+b*35)/190f);
                            L(10+35*b,dy-12,2+35*b,dy+9,14,Cherry);
                        }
                        Bulb(35,-56,12,Lamp,Fire>.15f || Sin(Time*4)>0);
                        break;
                }
            }
            At(0,0);
            if(scene.Area==4 && scene.Strength>0) Confetti(299,bottom+28,13,.61f);
        }

        void Foam(float bob)
        {
            for(int i=0;i<6;i++) {
                float x=16+i*34,y=-23+i*5+bob+Sin(Time*3+i*.83f)*8-12*Fire;
                E(x,y,34,18,K,.7f);
                E(x,y,32,16,White,.98f);
                E(x,y+9,31,16,Sky,.92f);
                E(x,y+11,29,11,Blue,.98f);
                if(i%2==1) Dot(x-8,y-19,3,White,.89f);
            }
        }
    }
}
