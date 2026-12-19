using System.Collections.Generic;

namespace Sillyeok
{
    // Edges of the visible ink, in source pixels from the top left.
    // All frames share one scale. A low crouch must not stretch to fill the cell.
    public readonly struct PoseFrame
    {
        public const int Cell=627,Padding=6;
        public readonly int Left,Top,Right,Bottom,Ground;
        public PoseFrame(int left,int top,int right,int bottom,int ground=0)
        {
            Left=left-Padding; Top=top-Padding;
            Right=right+Padding; Bottom=bottom+Padding;
            Ground=ground==0?bottom:ground;
        }

        // Only the mallet of the follow-through reaches below the soles.
        static readonly Dictionary<string,PoseFrame[]> Poses=
            new Dictionary<string,PoseFrame[]> {
                {"Mallet",new[]{
                    new PoseFrame(83,74,575,592),
                    new PoseFrame(652,92,1196,582),
                    new PoseFrame(46,678,581,1225),
                    new PoseFrame(664,670,1199,1210)
                }},
                {"Tambourine",new[]{
                    new PoseFrame(71,32,573,605),
                    new PoseFrame(696,58,1201,572),
                    new PoseFrame(38,676,585,1230),
                    new PoseFrame(656,669,1211,1227)
                }},
                {"Popcorn",new[]{
                    new PoseFrame(101,66,543,575),
                    new PoseFrame(704,79,1196,577),
                    new PoseFrame(45,674,561,1207),
                    new PoseFrame(679,681,1184,1172)
                }},
                {"Wing",new[]{
                    new PoseFrame(44,36,576,591),
                    new PoseFrame(649,93,1215,568),
                    new PoseFrame(20,662,606,1226),
                    new PoseFrame(653,670,1224,1190)
                }},
                {"Rivals",new[]{
                    new PoseFrame(59,10,566,595),
                    new PoseFrame(620,113,1154,539),
                    new PoseFrame(42,647,587,1225),
                    new PoseFrame(643,673,1214,1224)
                }},
                {"Plush",new[]{
                    new PoseFrame(37,79,586,562),
                    new PoseFrame(639,68,1226,593),
                    new PoseFrame(28,685,595,1209),
                    new PoseFrame(642,703,1220,1209)
                }},
                {"Windup",new[]{
                    new PoseFrame(49,27,595,610),
                    new PoseFrame(649,79,1242,609),
                    new PoseFrame(45,742,608,1229),
                    new PoseFrame(633,660,1218,1236)
                }},
                {"Finish",new[]{
                    new PoseFrame(11,131,621,598,581),
                    new PoseFrame(662,99,1230,589),
                    new PoseFrame(12,760,572,1189),
                    new PoseFrame(637,681,1227,1190)
                }},
                {"RivalHit",new[]{
                    new PoseFrame(43,12,563,611),
                    new PoseFrame(634,31,1178,578),
                    new PoseFrame(41,657,569,1182),
                    new PoseFrame(636,643,1233,1227)
                }}
            };

        public static bool HasPoses(string sheet) => Poses.ContainsKey(sheet);
        public static PoseFrame At(string sheet,int cell) => Poses[sheet][cell];
    }
}
