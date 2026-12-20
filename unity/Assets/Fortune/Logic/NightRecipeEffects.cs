using System;

namespace Sillyeok
{
    internal sealed partial class NightCombat
    {
        // Use the normal queue, including its four-contact limit. Delayed
        // actions retain the menu code even when a friend does the hitting.
        void Cook(int me,int target,int id)
        {
            int a,b,sign=root.Sign;
            var self=P(me);
            void Send(int to,int amount,int flags=0) => Hit(me,to,amount,id,flags);
            void Melt(int to) { Status(to).Ice=false; P(to).IceBy=None; }
            switch(id-NightRecipe.Start) {
                // 폭죽
                case 0: // 수취인 폭발
                    a=Choose(Matching(Lit));
                    if(a!=None) { ClearSpark(a); Boom(me,a,3,id); }
                    else { a=Coin()?me:Foe; Boom(me,a,3,id); Ignite(me,a==me?Foe:me,id); }
                    break;
                case 1: // 도화선 잇기
                    Ignite(me,target,id); Ignite(me,Other(target),id);
                    a=Choose(Matching(Lit));
                    if(a!=None) { ClearSpark(a); Boom(me,a,2,id); }
                    break;
                case 2: // 돌려 차기
                    a=Coin()?me:Foe; b=a==me?Foe:me;
                    Boom(me,a,2,id); Ignite(me,b,id); Ignite(me,b,id,1);
                    break;
                // 소환
                case 3: // 오리 청소반
                    a=Choose(Matching(Lit,Allies));
                    if(a==None) { Summon(me,Drone,id,None,true); a=Foe; } else ClearSpark(a);
                    Summon(me,Duck,id,a);
                    break;
                case 4: // 점장 대행
                    Summon(me,self.PetKind==0?Turret:self.PetKind,id,None,true);
                    Summon(me,Drone,id);
                    break;
                case 5: // 줄 서세요
                    a=self.PetKind==0?Duck:self.PetKind;
                    Summon(me,Duck,id,target); Summon(me,a,id,target,true);
                    break;
                // 경호
                case 6: // 보관증 분실
                    a=Choose(Matching(Bare,Allies));
                    if(a==None) Shield(me,2); else { P(a).Locker=id; P(a).Owes=me; Shield(a,1); }
                    break;
                case 7: // 두 줄 안전띠
                    a=Choose(Matching(Bare,Allies&~Bit(me)));
                    if(a!=None) Shield(a,3); else Shield(me,Strip(Friend(me),2,me));
                    break;
                case 8: // 비상 탈출구
                    Shield(Friend(me),3); self.Locker=id; self.Owes=me;
                    break;
                // 회복
                case 9: // 주소지 두 곳
                    a=Friend(me); Send(a,2); Send(Pick(4)==0?Foe:Friend(a),2);
                    break;
                case 10: // 반 알씩
                    Send(me,2); Send(Friend(me),2);
                    break;
                case 11: // 복약 설명서
                    Send(Pick(4)==0?Foe:Ally(),4);
                    break;
                // 반격
                case 12: // 보복 운전
                    if(self.Hitter==None) self.Aim=id;
                    else { Send(self.Hitter,-2,Retaliation); if(self.Hitter==Foe) Send(Foe,-2,Retaliation); }
                    break;
                case 13: // 범퍼 녹화본
                    if(self.Hitter==None) Shield(me,2);
                    else Send(self.Hitter,-Strip(me,2,me)-Math.Min(2,self.Loss),Retaliation);
                    break;
                case 14: // 후진 경고음
                    Shield(me,2); self.Aim=id;
                    break;
                // 복제
                case 15: // 점장 대역
                    a=Friend(me); b=(P(Foe).Basic.Known?P(Foe).Basic:root).Sign*2;
                    Hit(a,Foe,b,id,Duplicate); Hit(a,a,b,id,Duplicate);
                    break;
                case 16: // 증명사진 두 장
                    a=Any(); Send(a,(P(Foe).Basic.Known?P(Foe).Basic:root).Sign*2,Duplicate);
                    Send(a,sign*2,Duplicate);
                    break;
                case 17: // 사진사 교대
                    Send(target,sign*2,Duplicate); Hit(Friend(me),Other(target),sign*2,id,Duplicate);
                    break;
                // 감전
                case 18: // 번개 환승
                    a=Choose(Matching(Wired));
                    if(a==None) { a=Any(); Electricity(me,a); Electricity(me,Other(a)); }
                    else { Zap(a,me,id); Send(a,-2,Discharge); }
                    break;
                case 19: // 접지 불량
                    a=Choose(Matching(Wired,Allies));
                    if(a!=None) { Ground(a); Send(Foe,-3,Discharge); }
                    else { Electricity(me,me); Shield(me,2); }
                    break;
                case 20: // 피뢰침 택배
                    Electricity(me,Foe); Send(Foe,-2,Discharge);
                    a=Ally(); Ground(a); Shield(a,1);
                    break;
                // 예약
                case 21: // 선불 할부
                    a=Friend(me); P(a).Prepaid=2; P(a).Locker=id; P(a).Owes=me;
                    break;
                case 22: // 픽업 마감
                    a=FindParcel(me,false); self.Prepaid=a<0?3:2; if(a>=0) Wake(a);
                    break;
                case 23: // 내일 도착
                    Reserve(me,target,-3,id,me); Reserve(me,Friend(me),2,id,me);
                    break;
                // 환불
                case 24: // 이중 환불
                    var receipt=previous[0].Known?previous[0]:root;
                    if(receipt.Delta!=0) Send(receipt.To,-Sign(receipt.Delta)*Math.Min(3,Math.Abs(receipt.Delta)));
                    Send(Friend(me),1);
                    break;
                case 25: // 위로 쿠폰
                    a=None;
                    for(int i=0;i<Count;i++) if(i!=me && P(i).LastHit>0 &&
                        (a==None || P(i).LastHit>P(a).LastHit)) a=i;
                    if(a==None) Shield(Ally(),2); else { Shield(a,1); Send(a,Math.Min(2,P(a).Loss)); }
                    break;
                case 26: // 거스름돈 폭탄
                    Shield(target,1); Send(target,-3*sign);
                    break;
                // 공연
                case 27: // 관객 난입
                    self.FrontRow=true; self.Mic=id;
                    break;
                case 28: // 앞줄 독점
                    Charge(); if(lastPartner>=0) Shield(lastPartner,2); else self.FrontRow=true;
                    break;
                case 29: // 앵콜 떼창
                    Charge(); Send(me,1); self.Mic=id;
                    break;
                // 행운
                case 30: // 세 번 긁기
                    a=Pick(2)+Pick(2)+Pick(2);
                    if(a==0 || a==3) Send(Foe,-8); else Send(me,a==2?2:-2);
                    break;
                case 31: // 꽝 없는 추첨
                    a=Pick(3); if(a==0) Send(Ally(),3); else if(a==1) Send(Foe,-3);
                    else { Ignite(me,me,id); Electricity(me,me); }
                    break;
                case 32: // 동전 세우기
                    a=Pick(128);
                    if(a<2) Send(a==0?Foe:me,-16);
                    else if((a&1)==0) Shield(me,3); else Boom(me,me,2,id);
                    break;
                // 우정
                case 33: // 공동 명의
                    a=Friend(me); Shield(a,2); self.HandOff=a; self.HandOffAt=s.Roll; self.Insurance=id;
                    break;
                case 34: // 친구 몰아주기
                    a=Friend(me); self.HandOff=a; self.HandOffAt=s.Roll; Shield(a,1); Send(a,2);
                    break;
                case 35: // 보상 사탕
                    a=Friend(me); Shield(me,1); Shield(a,1); self.Insurance=id;
                    break;
                // 서리
                case 36: // 빙판 직배송
                    a=Ally(); Ice(me,a); Ice(me,Foe); Send(Coin()?a:Foe,-2);
                    break;
                case 37: // 냉동실 이사
                    a=Choose(Matching(Frozen,Allies));
                    if(a==None) Ice(me,me); else { Melt(a); Send(a,2); }
                    Ice(me,Foe);
                    break;
                case 38: // 얼음 깨기
                    a=Choose(Matching(Frozen));
                    if(a==None) Ice(me,target); else if(a==Foe) Send(a,-3);
                    else { Melt(a); Send(a,3); }
                    break;
                // 자석
                case 39: // 극성 오류
                    a=Coin()?me:Foe; Magnet(me,a); Shield(a,2); Send(a==me?Foe:me,-2);
                    break;
                case 40: // 고철 회수
                    a=self.Hitter;
                    if(a==None || a==me) { Magnet(me,me); Shield(me,2); }
                    else { Magnet(me,a); Shield(me,Strip(a,3,me)); }
                    break;
                case 41: // 견인료 청구
                    a=self.Hitter;
                    Magnet(me,a==None?Foe:a); Send(a==None?me:a,-2);
                    break;
                // 풍선
                case 42: // 자유 이용권
                    a=Ally(); for(int i=0;i<Count;i++) Balloon(me,i,i==a?3:1,id);
                    break;
                case 43: // 바람 몰아주기
                    a=0;
                    for(int i=0;i<Count;i++) if(Status(i).Balloons>0) { Status(i).Balloons--; a++; }
                    if(a==0) { Balloon(me,me,2,id); a=2; }
                    Balloon(me,Foe,a,id);
                    break;
                case 44: // 무임승차
                    a=Status(me).Balloons; Status(me).Balloons=0;
                    if(a>0) Balloon(me,Foe,a,id);
                    Balloon(me,me,3,id); if(a<2) Balloon(me,Friend(me),2-a,id);
                    break;
                // 주방
                case 45: // 단짠 반반
                    a=Any(); b=Other(a); Season(me,a,false); Season(me,b,true); Send(a,-1); Send(b,2);
                    break;
                case 46: // 설탕 코팅
                    a=Choose(Matching(Salty));
                    if(a==None) { Season(me,target,false); Season(me,target,true); }
                    else { Season(me,a,true); Send(a,2); Send(a,-1); }
                    break;
                case 47: // 주방장 특선
                    a=Coin()?me:Foe; b=a==me?Foe:me;
                    Season(me,a,false); Season(me,b,true); Send(a,-2); Send(b,1);
                    break;
                default: throw new InvalidOperationException("unknown recipe "+id);
            }
        }
    }
}
