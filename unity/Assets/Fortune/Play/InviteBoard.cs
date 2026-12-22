using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    public sealed partial class FestivalGame
    {
        void InternetPanel()
        {
            InvitePanel(71,Sun);
            InvitePanel(813,Aqua);
            ui.Words("친구 초대",114,292,291,62,35,Sun,Left);
            // Keep Open first after the nickname, including for gamepad focus.
            Button("open",nightMode?"원정 방 만들기":"빠른 한판 방 만들기",111,597,618,81,Sun,30);
            HostTicket(111,false);
            HostTicket(426,true);
            ShiftButton(431,296,297,58);
            ui.Words("기본 속도  ·  입력 대기 제외    /    방장이 나가면 방이 닫혀.",113,505,613,52,22,Milk,Left);

            ui.Words("코드로 참가",856,292,362,62,35,Aqua,Left);
            InviteField();
        }

        void InvitePanel(float x,int color)
        {
            ui.Box(x+3,282,697,438,Ink,10);
            ui.Box(x,273,697,438,Ink,10,.97f);
            ui.Box(x,269,697,10,color,1);
            for(int i=0;i<26;i++) ui.Box(x+29+i*25,570,13,3,Slate,0,.52f);
            ui.Oval(x+4,571,28,28,Indigo);
            ui.Oval(x+693,571,28,28,Indigo);
        }

        void HostTicket(float x,bool tour)
        {
            const float y=375;
            bool chosen=nightMode==tour;
            bool hot=Area(chosen?"hostCurrent":"nightSwitch",x,y,302,123,!chosen);
            int fill=chosen?Sun:hot?Aqua:Indigo,ink=chosen || hot?Ink:White;
            ui.Box(x,y,302,123,fill,8);
            if(chosen) ui.Box(x+8,y+9,6,105,Ink,1);
            string title=!tour?"빠른 한판":waiverTour?"약관 체험":specialShow?"특집 방송":"막차 원정";
            ui.Words(title,x+24,y+5,159,44,27,ink,Left);
            ui.Words(tour?"여섯 구역":"세 경기",x+25,y+44,148,34,21,chosen || hot?Indigo:Slate,Left);
            ui.Words(TravelRange(tour),x+25,y+77,146,36,23,chosen || hot?Ink:Aqua,Left);
            float jump=chosen && feedback==2?3*Mathf.Sin(Clock*3):0;
            if(tour) ui.Art("Coach",-1,x+166,y+15-jump,125,94,false,chosen || hot?1:.75f,-3);
            else ui.Crew(0,2,x+233,y+115,114,true,jump,0,White,chosen || hot?1:.75f);
        }

        static int InvalidDigit(string value)
        {
            for(int i=0;i<value.Length;i++) if(Wire.Alphabet.IndexOf(value[i])<0) return i;
            return -1;
        }

        int inviteCursor;
        bool inviteSelected;
        const float GroupLeft=853, GroupStep=212, LetterStep=41;

        void SelectInvite(int index)
        {
            edit="code";
            replace=false;
            inviteCursor=Mathf.Clamp(index,0,code.Length);
            inviteSelected=inviteCursor<code.Length;
        }

        void InviteClick(float x)
        {
            // Half of each separator belongs to the nearest group.
            int group=Mathf.Clamp(Mathf.FloorToInt((x-GroupLeft+9)/GroupStep),0,2);
            int cell=Mathf.Clamp(Mathf.FloorToInt((x-GroupLeft-14-GroupStep*group)/LetterStep),0,3);
            SelectInvite(4*group+cell);
        }

        void InviteFocus()
        {
            int bad=InvalidDigit(code);
            SelectInvite(bad>=0?bad:code.Length);
            focus=options.FindIndex(c=>c.Id=="code");
            if(focus<0) focus=0;
            focusMouse=false;
        }

        void EraseInvite(bool back)
        {
            if(replace) { code=""; SelectInvite(0); return; }
            int position=inviteCursor-(back && !inviteSelected?1:0);
            if(position<0 || position>=code.Length) return;
            code=code.Remove(position,1);
            inviteCursor=position;
            inviteSelected=false;
        }

        void WriteInvite(string input)
        {
            foreach(char c in input) {
                if(c>127 || !char.IsLetterOrDigit(c)) continue;
                if(replace) { code=""; SelectInvite(0); }
                if(inviteSelected) code=code.Remove(inviteCursor,1);
                if(code.Length>=Wire.InviteLength) break;
                code=code.Insert(inviteCursor,char.ToUpperInvariant(c).ToString());
                inviteCursor++;
                inviteSelected=inviteSelected && inviteCursor<code.Length;
            }
        }

        void InviteKeys()
        {
            if(Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)) {
                if(Input.GetKeyDown(KeyCode.A) && code.Length>0) replace=true;
                return;
            }
            if(Input.GetKeyDown(KeyCode.LeftArrow)) SelectInvite(inviteCursor-1);
            else if(Input.GetKeyDown(KeyCode.RightArrow)) SelectInvite(inviteCursor+1);
            else if(Input.GetKeyDown(KeyCode.Home)) SelectInvite(0);
            else if(Input.GetKeyDown(KeyCode.End)) SelectInvite(code.Length);
            else if(Input.GetKeyDown(KeyCode.Backspace)) EraseInvite(true);
            else if(Input.GetKeyDown(KeyCode.Delete)) EraseInvite(false);
            else WriteInvite(Input.inputString);
        }

        void InviteField()
        {
            bool hot=Area("code",852,375,620,123);
            string text=DisplayInvite(code).Replace("-","");
            int invalid=InvalidDigit(text);
            bool valid=Wire.IsInvite(code);
            bool writing=edit=="code";
            int cursor=writing?inviteCursor:text.Length;
            int next=Mathf.Min(2,cursor/4);
            for(int group=0;group<3;group++) {
                float x=GroupLeft+GroupStep*group;
                bool active=writing?(replace || group==next):hot && group==next;
                bool bad=invalid>=0 && invalid/4==group;
                ui.Box(x,375,194,122,bad?Coral:active?Sun:valid?Aqua:Indigo,6);
                ui.Box(x+4,379,186,114,active?Ink:Indigo,5);
                for(int j=0;j<4;j++) {
                    int i=group*4+j;
                    float left=x+14+LetterStep*j;
                    bool entered=i<text.Length,selected=writing && entered && (replace || inviteSelected && cursor==i);
                    bool caret=writing && !replace && !inviteSelected && i==cursor && (feedback==0 || Clock%1<.62f);
                    if(entered) {
                        bool wrong=Wire.Alphabet.IndexOf(text[i])<0;
                        if(selected) ui.Box(left+1,399,39,70,wrong?Coral:Sun,3);
                        else if(caret) ui.Box(left-2,408,4,54,Sun);
                        ui.Words(text[i].ToString(),left,398,41,72,42,selected?Ink:wrong?Coral:White);
                    } else if(caret) ui.Box(left+18,416,4,41,Sun);
                    else ui.Box(left+9,451,23,4,Slate);
                }
                if(group<2) ui.Box(x+197,433,13,5,Slate);
            }
            string hint=invalid>=0?"0, 1, I, O는 방 코드에 쓰지 않아.":
                writing && replace?"전체 선택   ·   새 코드 입력":
                valid && writing && inviteSelected?"← → 이동   ·   글자 바꾸기   ·   Enter 참가":
                valid?"Enter로 참가   ·   글자를 눌러 수정":
                writing && inviteSelected?"선택한 글자 바꾸기   ·   ← → 이동":
                "영문과 숫자 12자리   ·   Ctrl+V로 붙여넣기";
            ui.Words(hint,857,505,501,52,22,invalid>=0?Coral:valid?Aqua:Milk,Left);
            ui.Words(text.Length+" / "+Wire.InviteLength,1362,505,101,52,22,valid?Aqua:Slate,Right);

            Button("paste","붙여넣기",1263,294,205,61,Milk,22);
            // Incomplete entries move focus to the missing or mistyped cell.
            // Keep the same button and tab stop, but name its actual action.
            string action=valid?"친구 방 참가하기":
                invalid>=0?(invalid+1)+"번째 글자 고치기":
                text.Length==0?"방 코드 입력하기":(Wire.InviteLength-text.Length)+"자리 더 입력하기";
            Button("join",action,853,597,618,81,valid?Aqua:invalid>=0?Coral:Indigo,30);
        }
    }
}
