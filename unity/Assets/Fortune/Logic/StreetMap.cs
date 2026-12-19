using System;

namespace Sillyeok
{
    // Shared by the room's movement sampler and the renderer. These are feet
    // in the same 1600 x 900 coordinates as Ring. Never read by combat RNG.
    internal static class StreetMap
    {
        internal enum Surface { Walk, Spring, Drift, Ice, Belt, Wind }
        static readonly Surface[] Terrain={
            Surface.Walk,Surface.Spring,Surface.Spring,Surface.Walk,Surface.Spring,
            Surface.Drift,Surface.Walk,Surface.Drift,Surface.Ice,Surface.Drift,
            Surface.Walk,Surface.Walk,Surface.Belt,Surface.Belt,Surface.Ice,
            Surface.Ice,Surface.Walk,Surface.Walk,Surface.Belt,Surface.Spring,
            Surface.Walk,Surface.Wind,Surface.Wind,Surface.Spring,Surface.Wind,
            Surface.Walk,Surface.Drift,Surface.Belt,Surface.Wind,Surface.Wind
        };
        // Rear and near edges of each illustrated walking surface. Vary their
        // contour along the path instead of reserving an empty boss-sized hole.
        static readonly int[] Top={
            461,466,466,450,433, 450,445,450,445,435, 450,465,450,455,450,
            454,460,441,433,450, 455,442,442,440,460, 450,461,445,446,438 };
        static readonly int[] Bottom={
            696,710,701,718,700, 724,705,714,704,698, 700,711,704,705,703,
            712,702,707,706,705, 701,721,714,704,703, 713,708,704,713,724 };
        // Four reserved lanes per formation, specified as X and depth percent.
        static readonly int[,] Formation={
            {864,69, 1150,14, 1360,86, 0,0},
            {878,14, 1110,85, 1390,29, 0,0},
            {1130,22, 1365,85, 388,82, 164,16},
            {392,12, 185,85, 1208,80, 1420,16},
            {410,79, 165,12, 1190,18, 1435,88},
            {520,20, 703,83, 901,15, 1088,78}
        };

        internal static Surface Floor(int zone) => Terrain[zone];
        internal static int Back(int zone,int x)
        {
            int shift=(x-800)/22;
            switch(zone%5) {
                case 0: return Top[zone]+shift;
                case 1: return Top[zone]-Math.Abs(shift);
                case 2: return Top[zone]+Math.Abs(shift)-15;
                case 3: return Top[zone]-shift;
                default: return Top[zone]+Math.Max(-20,24-Math.Abs(x-1030)/7);
            }
        }
        internal static int Front(int zone,int x) => Bottom[zone]-Math.Max(0,Math.Abs(x-800)-539)/4;
        internal static int Ground(int zone,int x,int depth)
        {
            int top=Back(zone,x);
            return top+(Front(zone,x)-top)*depth/100;
        }
        internal static bool Contains(int zone,int x,int y) => x>=99 && x<=1501 &&
            y>=Back(zone,x) && y<=Front(zone,x);

        internal static void Start(NightState n,int spot,out int x,out int y)
        {
            bool front=spot==0 || spot==2;
            bool right=spot>=2;
            if(n.Round==0) x=(right?477:188)+(front?56:0);
            else if(n.Goal==StreetGoal.Burst) x=(right?1352:248)+(front?49:-49);
            else x=(right?942:632)+(front?35:0);
            y=Ground(n.Zone,x,front?85:13);
        }

        internal static void Position(NightState n,int id,out int x,out int y)
        {
            int lane=n.Pack.Lane[id];
            int row;
            switch(n.Goal) {
                case StreetGoal.Sweep: row=n.Zone%2; break;
                case StreetGoal.Waves: row=2; lane=id; break;
                case StreetGoal.Burst: row=5; break;
                default: row=3+(n.Zone+n.Round)%2; break;
            }
            x=Formation[row,2*lane];
            int depth=Formation[row,2*lane+1];
            if(n.Round==1 && n.Zone%2==1) x=1600-x;
            if(n.Zone%4>=2) depth=100-depth;
            y=Ground(n.Zone,x,depth);
        }

        internal static bool Clear(NightState n,int x,int y)
        {
            if(!Contains(n.Zone,x,y)) return false;
            int active=n.Pack.InPlay;
            for(int i=0;i<n.Units;i++) if((active&(1<<i))!=0) {
                Position(n,i,out int cx,out int cy);
                int dx=x-cx,dy=y-cy;
                if(dx*dx+2*dy*dy<132*132) return false;
            }
            return true;
        }

        internal static void Footing(Frame frame,Fighter f,int verb,ref int stride,ref int heading)
        {
            var n=frame.Night;
            if(verb<1 || verb>6 || verb==5) return;
            switch(Floor(n.Zone)) {
                case Surface.Spring: stride+=41; break;
                case Surface.Ice:
                    stride+=57;
                    if(frame.Now-f.MoveAt<13 && Math.Abs(f.X-f.StartX)>75)
                        heading=f.X<f.StartX?6:0;
                    break;
                case Surface.Belt:
                    stride+=19;
                    heading=((n.Round&1)==0?11:5)+heading%3;
                    heading%=12; break;
                case Surface.Drift:
                    heading=(heading+frame.PhaseTicks/36%3+11)%12; stride-=20; break;
                case Surface.Wind:
                    if((frame.PhaseTicks/50&1)==0) { stride+=38; heading=(heading%3+11)%12; }
                    break;
            }
        }
    }
}
