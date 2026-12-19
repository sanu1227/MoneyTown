using UnityEngine;
using static UnityEngine.Mathf;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        // The person on camera speaks first. These also work if the "person"
        // in question is the mascot that dispatched the vehicle at itself.
        static readonly string[] RoadLines={
            "일등이 뭐예요?", "지금 타고 계세요.",
            "동전 먹었어!", "거스름돈 주먹.",
            "토끼는 안 물어.", "응. 들이받지.",
            "말 좀 잡아 봐!", "회전 끝났잖아!",
            "한 판 더 할래?", "네가 구슬이야.",

            "살려 주세요!", "오리도 살려 줘.",
            "숨 좀 돌리자.", "통째로 왔네.",
            "보물 어딨어?", "네 주머니에.",
            "고드름 떼 놨어?", "지금 떨어져.",
            "여기 일방인데?", "쟤도 한쪽만 봐.",

            "야식 시킨 사람!", "배달이 좀 세다.",
            "우산만 가져가!", "손 놔야 가져가.",
            "반송할게요.", "주소가 여긴데?",
            "당일 가능해요?", "어제 도착했어.",
            "팥 따로 주세요!", "그릇부터 피해.",

            "쟤 왜 따라 해?", "거울 좀 봐.",
            "빈 마차잖아?", "다들 타고 계셔.",
            "작은 거 하나요.", "통째로 드릴게.",
            "지금 몇 시야?", "맞을 시간.",
            "실험 성공!", "브레이크는?",

            "여기 맨 앞줄!", "거긴 차도야.",
            "불꽃은 언제 터져?", "지금 네 뒤에서.",
            "현장 연결합니다.", "기자님 피해요!",
            "소리 좀 키워 줘.", "귀에 대 줄게.",
            "저거 안 터지지?", "우리 먼저 터져.",

            "기사님 멈춰요!", "무인인데?",
            "막배 잡았다!", "걔가 널 잡았지.",
            "자리 남았어요?", "화물칸으로 와.",
            "고도 좀 낮춰요.", "지하까지 가?",
            "종이가 뭘 하겠어.", "너 방금 접혔어."
        };

        static AudioClip RoadSound(int kind)
        {
            // Twin horn from the approach side, then a pitched-down coast.
            // Leave room at the tail for the real contact (block, heal, hit).
            var wave=new float[Hz];
            float root=kind==0?330:kind==1?493:kind==2?247:kind==3?554:kind==4?196:370;
            float phase=0;
            for(int i=0;i<wave.Length;i++) {
                float t=i/(float)Hz;
                float onset=kind==4?.26f:.17f;
                bool second=t>=onset;
                float k=second?t-onset:t;
                float length=second?.36f:.13f;
                float amp=Clamp01(k*48)*Clamp01((length-k)*15);
                float bend=kind==1?.18f*Sin(31*k):kind==2?.061f*Sin(49*t):0;
                float speed=(second?1.25f-.97f*k:1)+bend;
                phase+=2*PI*root*speed/Hz;
                float horn=Sin(phase)+.34f*Sin(2*phase)+.29f*Sin(1.5f*phase);
                float motor=Sin(2*PI*(78*t+36*t*t))*(.6f+.4f*Cos((kind+6)*t*12));
                wave[i]=amp*horn*.17f+.063f*motor*Pow(Sin(t*PI),2);
            }
            if(kind==2 || kind==5) Note(wave,.45f,root*1.5f,.35f,.13f);
            if(kind==0 || kind==4) for(int i=0;i<3;i++) Pop(wave,.49f+i*.11f,root*1.18f,.108f);
            if(kind==3) for(int i=0;i<4;i++) Note(wave,.19f+i*.114f,root*(i+2)*.72f,.28f,.081f,2);
            return Clip("긴급 출동 "+kind,wave);
        }
    }
}
