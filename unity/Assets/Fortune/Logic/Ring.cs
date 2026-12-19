using System;

namespace Sillyeok
{
    // Ground coordinates on the shared 1600 x 900 court. Only feet use this space.
    // Combat targets and damage never read it.
    internal static class Ring
    {
        internal const int Center=800, Back=270, Front=746, Side=126;
        // Twelve headings on the foreshortened ground plane.
        static readonly int[] DX={100,87,50,0,-50,-87,-100,-87,-50,0,50,87};
        static readonly int[] DY={0,35,61,70,61,35,0,-35,-61,-70,-61,-35};

        internal static bool Contains(int x,int y,int stage)
        {
            if(y<Back || y>Front) return false;
            int edge=Side+4*Math.Max(0,362-y)+Math.Min(154,Math.Max(0,y-530));
            if(x<edge || x>2*Center-edge) return false;
            if(x>1090 && y<338) return false; // Clear the upper-right broadcast.
            // Leave room for the rival's silhouette. The back and front lanes connect both sides.
            bool tiger=stage==2;
            return Math.Abs(x-Center)>=(tiger?224:181) || y<=(tiger?294:334) || y>=(tiger?667:633);
        }

        static bool Clear(Frame s,Fighter f,int x,int y,int spacing)
        {
            if(s.Night!=null && !s.Night.Boss) {
                if(!StreetMap.Clear(s.Night,x,y) ||
                    !StreetMap.Contains(s.Night.Zone,(f.X+x)/2,(f.Y+y)/2)) return false;
                spacing-=22;
            } else if(!Contains(x,y,s.Stage) || !Contains((f.X+x)/2,(f.Y+y)/2,s.Stage)) return false;
            foreach(var other in s.Players) {
                if(other==f) continue;
                int dx=x-other.X,dy=y-other.Y;
                if(dx*dx+dy*dy<spacing*spacing) return false;
            }
            return true;
        }

        internal static void Step(Frame s,Fighter f,DrawBag feet,int verb)
        {
            bool running=verb>=1 && verb<=4;
            int heading=feet.Pick(DX.Length);
            int stride=running ? 153+feet.Pick(50) : verb==6 ? 210 : 70+feet.Pick(36);
            // Often carry momentum on a held key. A new run still draws its first direction.
            if(running && f.Verb>=1 && f.Verb<=4 && s.Now-f.MoveAt<=9 && feet.Pick(4)!=0) {
                int best=0;
                for(int k=0;k<DX.Length;k++) {
                    int dot=(f.X-f.StartX)*DX[k]+2*(f.Y-f.StartY)*DY[k];
                    if(dot>best) { heading=k; best=dot; }
                }
            }
            if(s.Night!=null && !s.Night.Boss) StreetMap.Footing(s,f,verb,ref stride,ref heading);
            f.StartX=f.X;
            f.StartY=f.Y;
            int turn=feet.Pick(2)==0?1:-1;
            // Try nearby headings first at a rope or another player. Never warp across the arena.
            for(int attempt=0;attempt<DX.Length*4;attempt++) {
                int n=attempt%DX.Length;
                int offset=(n%2==0?-n/2:(n+1)/2)*turn;
                int k=(heading+offset+DX.Length)%DX.Length;
                int pass=attempt/DX.Length;
                // In a crowded corner allow only a small sidestep inside the usual landing margin.
                int length=stride>>Math.Min(pass,2);
                int x=f.X+DX[k]*length/100,y=f.Y+DY[k]*length/100;
                if(!Clear(s,f,x,y,pass==3?148:174)) continue;
                f.X=x;
                f.Y=y;
                break;
            }
        }
    }
}
