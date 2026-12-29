using UnityEngine;
using static Sillyeok.Board;
using C=Sillyeok.NightCatalog;
using R=Sillyeok.NightRoad;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        static int RoadHue(int street) => street==0?Sun:street==1?Aqua:0xffabad;
        static string RoadRate(int street,int dir) => R.Weight(street,dir)*100/R.Faces+"%";
        string RoadNameOf(int target,RoadPass p) => target<0?StreetTarget(p.Unit):NameOf(target);
        string RoadRecipient(RoadPass p,int which,int street)
        {
            int seat=which==0?p.First(street):p.Second(street);
            string who=LaneName(seat);
            return who+((p.Applied&(1<<which))!=0?"":"(적용 안 됨)");
        }
        string RoadCaption(RoadPass p,int dir,int street=-1)
        {
            if(street<0) street=Trip.Round;
            string target=RoadRecipient(p,0,street);
            if(dir==2) target+=" + "+RoadRecipient(p,1,street);
            return R.Reactions[R.Effect(Trip.Zone,street)]+"   ›   "+target;
        }

        bool RoadBanner(HitBeat beat,float wind)
        {
            if(!Street || ShowingHistory || beat.Recap) return false;
            var n=Trip;
            var p=n.Crossing;
            if(!p.Seen) return false;
            bool strike=p.Hit && p.Matches(beat.Hit);
            if(p.Hit && (!strike || beat.Age>=15 || Replay && beat.Age>=5)) return false;
            if(!strike && wind>R.Lead) return false;
            bool landed=strike && beat.Landed;
            int dir=landed && p.HasEffect?R.Direction(n.Round,p.Face):-1;
            int paint=dir<0?Sun:RoadHue(dir);
            string title=R.Vehicles[n.Zone]+"    ›    "+RoadNameOf(p.Aim,p);
            string sub=R.Reactions[R.Effect(n.Zone,n.Round)]+"    /    "+R.Chances[n.Round];
            if(landed) {
                if(p.Aim!=p.To) title+="   →   "+RoadNameOf(p.To,p);
                title+="   "+StrikeValue(beat.Hit);
                sub=dir<0?"마지막 타격   ·   추가 효과 없음":RoadCaption(p,dir);
            }
            ui.Badge(425,92,750,95,Ink,13);
            ui.Badge(441,101,161,75,paint,10);
            if(dir<0) ui.Words(landed?"도착":"긴급 출동",445,99,152,75,25,Ink);
            else {
                ui.Words(R.Directions[dir],450,99,141,41,22,Ink);
                ui.Words(RoadRate(n.Round,dir),448,133,145,38,24,Ink);
            }
            ui.Words(title,621,97,531,42,22,White,Left);
            ui.Words(sub,621,136,531,41,21,paint,Left);
            return true;
        }

        void CinemaRoads()
        {
            for(int i=0;i<6;i++) Button("turnFilmArea"+i,(i+1)+"   "+C.Section[i],
                55+249*i,149,238,61,district==i?Sun:Indigo,22);
            ui.Box(52,224,1496,71,Ink,8);
            ui.Words("긴급 출동",77,223,186,68,29,Sun,Left);
            ui.Words("첫길    맞은 쪽 100%",274,225,291,65,23,White,Left);
            ui.Words("둘째    맞은 쪽 75%  /  반대 25%",564,225,413,65,23,Aqua,Left);
            ui.Words("셋째    맞은 쪽 50%  /  반대 25%  /  양쪽 25%",975,225,541,65,23,RoadHue(2),Right);
            for(int i=0;i<5;i++) {
                float x=58+i*299;
                int z=5*district+i;
                int terrain=R.Effect(z,1);
                Paper(x,313,282,493,Milk,8);
                ui.Box(x+8,321,266,51,Ink,6);
                ui.Words(C.Zone[z],x+12,320,258,49,23,White);
                ui.Panorama(Roads[z],.43f,x+8,379,266,147);
                ui.Box(x+8,379,266,147,Ink,0,.26f);
                ui.Oval(x+141,497,174,28,Ink,0,.53f);
                ui.Midway(new RideMotion(new RoadMotion(z,x+141,503,.94f,feedback==0?0:Clock)));
                ui.Words(R.Vehicles[z],x+8,527,266,45,27,Ink);
                ui.Words(R.Rules[terrain],x+12,568,258,36,19,Indigo);
                for(int j=0;j<3;j++) {
                    int index=TurnSample.RoadStart+z*3+j;
                    string what=j==0?"안전판":R.Reactions[terrain];
                    Button("turnFilmPick"+index,(j+1)+"길   "+what+"   ›",x+16,609+j*61,250,55,RoadHue(j),22);
                }
            }
        }

        void RoadResult()
        {
            var n=Trip;
            var p=n.Crossing;
            int step=n.Round,dir=R.Direction(step,p.Face);
            int paint=RoadHue(dir),effect=R.Effect(n.Zone,step);
            bool changed=p.Aim!=p.To;
            ui.Box(262,117,1074,135,Ink,10);
            ui.Midway(new RideMotion(new RoadMotion(n.Zone,367,233,.80f)));
            ui.Words(R.Vehicles[n.Zone]+"   /   "+R.Directions[dir],469,122,604,69,36,paint,Left);
            ui.Words(C.Zone[n.Zone]+"   ·   "+(step+1)+"길    "+R.Chances[step],469,186,692,47,22,White,Left);
            ui.Words(RoadRate(step,dir),1075,127,212,96,42,paint,Right);
            ui.Box(292,279,1014,106,Indigo,8);
            ui.Words("출동 예고",313,284,411,40,20,Milk);
            ui.Words(RoadNameOf(p.Aim,p),313,321,411,54,30,White);
            ui.Words("→",728,278,140,96,48,changed?Coral:Sun);
            ui.Words(changed?"표적 변경!":"실제 타격",878,284,408,40,20,changed?Coral:Aqua);
            ui.Words(RoadNameOf(p.To,p)+"  "+Plus(p.Delta),878,321,408,54,30,White);
            ui.Box(292,402,1014,123,paint,8);
            ui.Words(RoadCaption(p,dir),316,406,965,66,32,Ink);
            ui.Words(R.Rules[effect],316,465,965,49,24,Indigo);
            ui.Words("한 턴 합계      팀 "+sample.Team+" → "+game.Team+"      적 "+sample.Enemy+" → "+game.Enemy,
                298,560,620,80,24,Indigo,Left);
            Button("turnCut","F5    주요 장면",950,566,335,73,Aqua,24);
        }
    }
}
