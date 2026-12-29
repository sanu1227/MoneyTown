using System.Collections.Generic;

namespace Sillyeok
{
    // Edges of the visible ink, in source pixels from the top left.
    // All frames share one scale. A low crouch must not stretch to fill the cell.
    public readonly struct PoseFrame
    {
        public const int Cell=627,Padding=6;
        public const int Cheer=6,Dismay=7,Flub=8,Brace=9;
        public const int Drive=10,Smash=11,Crumple=12;
        // Top row of both group photographs, measured from the upper left.
        public const int Shoulders=426,HairSplit=614,ShoulderSplit=666;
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
                {"Gunwoo",new[]{
                    new PoseFrame(81,61,569,604),
                    new PoseFrame(635,71,1205,600),
                    new PoseFrame(73,652,580,1227),
                    new PoseFrame(677,650,1214,1231)
                }},
                {"Haena",new[]{
                    new PoseFrame(84,22,559,621),
                    new PoseFrame(655,22,1175,606),
                    new PoseFrame(47,655,575,1244),
                    new PoseFrame(644,647,1191,1243)
                }},
                {"Bori",new[]{
                    new PoseFrame(100,54,542,591),
                    new PoseFrame(699,58,1199,595),
                    new PoseFrame(43,665,560,1220),
                    new PoseFrame(685,673,1186,1184)
                }},
                {"Sihu",new[]{
                    new PoseFrame(83,22,539,615),
                    new PoseFrame(653,50,1199,608),
                    new PoseFrame(43,659,600,1241),
                    new PoseFrame(650,662,1205,1222)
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
                    new PoseFrame(64,31,589,609),
                    new PoseFrame(659,53,1239,609),
                    new PoseFrame(50,682,603,1229),
                    new PoseFrame(649,646,1172,1235)
                }},
                {"Finish",new[]{
                    new PoseFrame(14,116,623,605,588),
                    new PoseFrame(662,69,1237,601),
                    new PoseFrame(14,710,583,1202),
                    new PoseFrame(646,731,1218,1205)
                }},
                {"Cheer",new[]{
                    new PoseFrame(102,23,546,609,608),
                    new PoseFrame(675,16,1171,533),
                    new PoseFrame(119,628,491,1237,1236),
                    new PoseFrame(733,614,1078,1237,1236)
                }},
                {"Dismay",new[]{
                    new PoseFrame(116,16,556,615),
                    new PoseFrame(712,7,1061,617),
                    new PoseFrame(170,633,521,1243),
                    new PoseFrame(706,632,1129,1244)
                }},
                {"Flub",new[]{
                    new PoseFrame(15,27,586,624),
                    new PoseFrame(680,25,1175,628),
                    new PoseFrame(144,640,550,1240,1239),
                    new PoseFrame(730,647,1141,1240)
                }},
                {"Brace",new[]{
                    new PoseFrame(70,113,603,636,635),
                    new PoseFrame(678,67,1187,637,626),
                    new PoseFrame(56,703,569,1214),
                    new PoseFrame(623,713,1181,1218,1210)
                }},
                {"Drive",new[]{
                    new PoseFrame(39,9,609,618),
                    new PoseFrame(642,79,1233,614),
                    new PoseFrame(55,637,574,1246),
                    new PoseFrame(617,652,1220,1139)
                }},
                {"Smash",new[]{
                    new PoseFrame(75,183,530,498),
                    new PoseFrame(710,161,1178,508),
                    new PoseFrame(91,773,516,1120),
                    new PoseFrame(709,769,1166,1084)
                }},
                {"Crumple",new[]{
                    new PoseFrame(83,93,581,615),
                    new PoseFrame(663,35,1140,616),
                    new PoseFrame(130,663,581,1238),
                    new PoseFrame(655,632,1171,1238)
                }},
                {"RivalSquash",new[]{
                    new PoseFrame(36,270,589,631),
                    new PoseFrame(620,292,1209,640),
                    new PoseFrame(30,749,597,1205),
                    new PoseFrame(637,740,1239,1209)
                }},
                {"RivalHit",new[]{
                    new PoseFrame(43,12,563,611),
                    new PoseFrame(634,31,1178,578),
                    new PoseFrame(41,657,569,1182),
                    new PoseFrame(636,643,1233,1227)
                }}
            };

        public static string CrewSheet(int hero,int pose) => pose==4?"Windup":pose==5?"Finish":
            pose==Cheer?"Cheer":pose==Dismay?"Dismay":pose==Flub?"Flub":pose==Brace?"Brace":
            pose==Drive?"Drive":pose==Smash?"Smash":pose==Crumple?"Crumple":Roster.Art[hero];
        // Calibrate to the drawn head and stance, never the transparent
        // margins. The extended implements need a wider box than the body.
        internal static float PrintScale(int hero,int pose) => pose==Smash?
            (hero==0?1.54f:hero==1?1.47f:hero==2?1.44f:1.49f):
            pose==Crumple?(hero==0?1:hero==1?.93f:hero==2?.89f:.92f):1;
        public static int CrewCell(int hero,int pose) => pose>=4?hero:pose;
        // Sihu's resting stance is the one drawing that faces left.
        public static bool CrewFlip(int hero,int pose,bool left) => hero==3 && pose==0?!left:left;

        public static bool HasPoses(string sheet) => Poses.ContainsKey(sheet);
        public static PoseFrame At(string sheet,int cell) => Poses[sheet][cell];
    }
}
