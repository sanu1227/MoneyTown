using System;

namespace Sillyeok
{
    // Copy just the public comic-book cast and the health change. Deliberately
    // no room, nickname, account, date, seed or invitation data in a print.
    internal readonly struct NewsCut
    {
        public readonly int Stage,Rule,Count,Source,Partner,Target,Cause,Number,Delta,Before,After;
        public readonly bool Double;
        public readonly SealCue Stamp;
        public bool Draw => Cause==Technique.Overtime;
        public bool Self => Source==Target && !Draw;
        public bool TeamHit => Target>=0 && Delta<0;
        public bool Healed => Delta>0;
        public bool AllyFire => TeamHit && Source>=0;
        public bool Last => After==0;
        public string Rival => Roster.Beasts[Stage];
        public string Recipient => Target<0?Rival:Roster.Names[Target];
        public string Sender => Draw?"끝장 추첨":Source<0?Rival:Partner<0?Roster.Names[Source]:
            Roster.Names[Source]+" + "+Roster.Names[Partner];
        public string Change => Delta==0?"가득":Delta>0?"+"+Delta:Delta.ToString();
        public string CauseName => (Stamp==SealCue.Guest?"첫 손님  ":Stamp==SealCue.Twin?"쌍도장  ":"")+
            (Double?"곱빼기  ":"")+(Partner<0?Technique.Name(Cause):Duo.Call(Duo.Find(Source,Partner)));

        public NewsCut(Frame scene,int index)
        {
            if(scene==null || scene.Phase!=Phase.Replay || (uint)index>=scene.Hits.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            float at=HitBeat.Inspect(index,scene.Hits.Count);
            var beat=new HitBeat(scene,scene.Since+HitBeat.LiveFinish+at*(Frame.ReplayTicks-HitBeat.LiveFinish));
            if(!beat.Landed || beat.Index!=index) throw new InvalidOperationException("Missing replay contact");
            var h=beat.Hit;
            Stage=scene.Stage;
            Rule=scene.Rule;
            Count=scene.Count;
            Number=index+1;
            Cause=h.Cause;
            Stamp=h.Cue;
            Double=h.Double;
            Delta=h.Delta;
            Source=h.From<0?-1:scene.Players[h.From].Hero;
            Partner=h.Partner<0?-1:scene.Players[h.Partner].Hero;
            Target=h.To<0?-1:scene.Players[h.To].Hero;
            After=h.To<0?beat.Enemy:beat.Team;
            Before=After-h.Delta;
        }

        public string Headline
        {
            get {
                if(Draw) return TeamHit?"끝장 추첨에 발목 잡힌 우리 팀":"마지막 추첨에 쓰러진 "+Rival;
                if(Delta==0) return "배부른 "+Recipient+" 앞에 또 한 그릇";
                if(Cause==Technique.Payback) {
                    if(Healed) return Self?Recipient+", 약 한 사발 더 들이켰다":"돌려받은 약 한 사발";
                    return AllyFire?"친구 때린 만큼 고스란히 돌려받아":"친구끼리 다퉜는데 왜 장군이?";
                }
                if(AllyFire && Last) return "오발 한 방에 우리 팀 탈락";
                if(AllyFire && Partner>=0) return "손발이 척척, 과녁은 우리 편";
                if(AllyFire && Self) return Cause==Technique.Pouch?"복주머니가 내 손에서 터졌다":"힘껏 쳤더니 내가 맞았다";
                if(AllyFire) return "이쪽은 우리 편인데요!";
                if(Source>=0 && Target<0 && Healed) return Rival+" 주치의는 우리 팀";
                if(Self && Last) return Rival+", 제 손으로 경기 끝냈다";
                if(Self && Healed) return Recipient+", 내 몫은 내가 챙긴다";
                if(Self) return Rival+", 치고 보니 내 머리";
                if(Healed && Source<0) return Rival+"에게 받은 뜻밖의 치료";
                if(Healed) return "신발 끈도 체력도 나눠 쓰는 사이";
                if(TeamHit) return Last?"한 방에 날아간 운동화의 꿈":"맞긴 혼자 맞고 아프긴 다 같이";
                if(Last) return Rival+", 그대로 나가떨어졌다";
                if(Partner>=0) return "두 사람, 이번엔 제대로 맞혔다";
                if(Cause==Technique.Pouch) return "복주머니가 터졌다!";
                return Rival+" 상대로 묵직한 한 방";
            }
        }

        public string Comment
        {
            get {
                if(Draw) return "시간 다 됐으니\n제비 뽑겠습니다!";
                if(Delta==0) return "더는 안 들어가요!";
                if(Cause==Technique.Payback) return Healed?"약값은 이걸로\n퉁치시죠.":AllyFire?
                    "주인한테 잘\n돌아갔네요.":"북은 또 무슨\n죄랍니까?";
                if(AllyFire && Partner>=0) return "호흡만큼은\n만점 드립니다.";
                if(AllyFire && Self) return "범인도 피해자도\n여기 계시네요.";
                if(AllyFire) return "사과는 경기 끝나고\n받겠습니다.";
                if(Target<0 && Healed && Source>=0) return "진료비는 누가\n내는 겁니까?";
                if(Self && !Healed) return "이건 누구 점수로\n적어야 하죠?";
                if(Healed) return "한 그릇 더요!";
                if(TeamHit) return "저도 모르게\n고개를 숙였네요.";
                if(Last) return "자, 다음 손님!";
                return "저거 계산하고\n친 거 맞죠?";
            }
        }
    }
}
