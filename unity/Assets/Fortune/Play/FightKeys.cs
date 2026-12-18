using System;
using UnityEngine;

namespace Sillyeok
{
    // Physical keys belong to this PC. The game and relay still receive only the same eight
    // movement/gesture numbers and four reactions. Multiple views can share the saved layout.
    internal sealed class FightKeys
    {
        public const int Attack=4,Dodge=5,Dash=6,Slam=7,Cheer=8,History=12,ExtraAttack=13,Count=14;
        public static readonly string[] Names={
            "앞으로","왼쪽","뒤로","오른쪽","공격","회피","파고들기","내려찍기",
            "ㅋㅋㅋ","미안!","최고!","억울해!","전투 기록","공격 보조 키"
        };
        static readonly KeyCode[] Default={
            KeyCode.W,KeyCode.A,KeyCode.S,KeyCode.D,KeyCode.Mouse0,KeyCode.Space,KeyCode.Q,KeyCode.E,
            KeyCode.Alpha1,KeyCode.Alpha2,KeyCode.Alpha3,KeyCode.Alpha4,KeyCode.Tab,KeyCode.J
        };
        readonly KeyCode[] keys=(KeyCode[])Default.Clone();
        public bool ToggleHistory;
        public KeyCode this[int slot] => keys[slot];

        public void CopyFrom(FightKeys source)
        {
            Array.Copy(source.keys,keys,Count);
            ToggleHistory=source.ToggleHistory;
        }

        public void Reset(bool arrows)
        {
            Array.Copy(Default,keys,Count);
            ToggleHistory=false;
            if(!arrows) return;
            keys[0]=KeyCode.UpArrow;
            keys[1]=KeyCode.LeftArrow;
            keys[2]=KeyCode.DownArrow;
            keys[3]=KeyCode.RightArrow;
            keys[ExtraAttack]=KeyCode.Z;
            keys[Dash]=KeyCode.X;
            keys[Slam]=KeyCode.C;
        }

        // Keep a way out of combat, capture, and the pause screen. The T, V, M shortcuts are
        // available while playing. Arrow keys, Tab and Space have different roles outside a fight.
        static bool Allowed(KeyCode key)
        {
            if(key==KeyCode.M || key==KeyCode.T || key==KeyCode.V) return false;
            int k=(int)key;
            return k>=(int)KeyCode.A && k<=(int)KeyCode.Z ||
                k>=(int)KeyCode.Alpha0 && k<=(int)KeyCode.Alpha9 ||
                k>=(int)KeyCode.Keypad0 && k<=(int)KeyCode.Keypad9 ||
                k>=(int)KeyCode.Mouse0 && k<=(int)KeyCode.Mouse4 ||
                key==KeyCode.UpArrow || key==KeyCode.DownArrow || key==KeyCode.LeftArrow || key==KeyCode.RightArrow ||
                key==KeyCode.Space || key==KeyCode.Tab || key==KeyCode.LeftShift || key==KeyCode.RightShift ||
                key==KeyCode.LeftControl || key==KeyCode.RightControl;
        }
        static readonly KeyCode[] Bindable=Array.FindAll((KeyCode[])Enum.GetValues(typeof(KeyCode)),Allowed);
        public static KeyCode PressedKey()
        {
            foreach(var key in Bindable) if(Input.GetKeyDown(key)) return key;
            return KeyCode.None;
        }
        public int Owner(KeyCode key) => Array.IndexOf(keys,key);

        public bool Assign(int slot,KeyCode key,bool swap=false)
        {
            if(slot<0 || slot>=Count || !Allowed(key)) return false;
            int other=Owner(key);
            if(other>=0 && other!=slot) {
                if(!swap) return false;
                keys[other]=keys[slot];
            }
            keys[slot]=key;
            return true;
        }

        public string Serialize()
        {
            var values=new int[Count+1];
            values[0]=ToggleHistory?1:0;
            for(int i=0;i<Count;i++) values[i+1]=(int)keys[i];
            return string.Join(",",values);
        }

        public bool Load(string data)
        {
            if(string.IsNullOrEmpty(data) || data.Length>100) return false;
            var values=data.Split(',');
            if(values.Length!=Count+1 || values[0]!="0" && values[0]!="1") return false;
            var parsed=new KeyCode[Count];
            for(int i=0;i<Count;i++) {
                if(!int.TryParse(values[i+1],out int raw) || !Allowed((KeyCode)raw)) return false;
                if(Array.IndexOf(parsed,(KeyCode)raw,0,i)>=0) return false;
                parsed[i]=(KeyCode)raw;
            }
            Array.Copy(parsed,keys,Count);
            ToggleHistory=values[0]=="1";
            return true;
        }

        public static string Display(KeyCode key,bool brief=false)
        {
            int k=(int)key;
            if(k>=(int)KeyCode.Alpha0 && k<=(int)KeyCode.Alpha9) return (k-(int)KeyCode.Alpha0).ToString();
            if(k>=(int)KeyCode.Keypad0 && k<=(int)KeyCode.Keypad9) return (brief?"N":"숫자 패드 ")+(k-(int)KeyCode.Keypad0);
            switch(key) {
                case KeyCode.UpArrow: return "↑";
                case KeyCode.DownArrow: return "↓";
                case KeyCode.LeftArrow: return "←";
                case KeyCode.RightArrow: return "→";
                case KeyCode.Mouse0: return brief?"클릭":"왼쪽 클릭";
                case KeyCode.Mouse1: return brief?"우클릭":"오른쪽 클릭";
                case KeyCode.Mouse2: return brief?"휠":"휠 클릭";
                case KeyCode.Mouse3: return brief?"M4":"마우스 4";
                case KeyCode.Mouse4: return brief?"M5":"마우스 5";
                case KeyCode.LeftShift: return brief?"LSh":"왼쪽 Shift";
                case KeyCode.RightShift: return brief?"RSh":"오른쪽 Shift";
                case KeyCode.LeftControl: return brief?"LCt":"왼쪽 Ctrl";
                case KeyCode.RightControl: return brief?"RCt":"오른쪽 Ctrl";
                default:return key.ToString();
            }
        }
        public string Key(int slot) => Display(keys[slot],true);
        public string Four(int start)
        {
            if(start==Cheer && keys[Cheer]==Default[Cheer] && keys[Cheer+1]==Default[Cheer+1] &&
                keys[Cheer+2]==Default[Cheer+2] && keys[Cheer+3]==Default[Cheer+3]) return "1~4";
            bool plain=true;
            for(int i=start;i<start+4;i++) if(Key(i).Length>1) plain=false;
            string space=plain?"":" ";
            return Key(start)+space+Key(start+1)+space+Key(start+2)+space+Key(start+3);
        }
    }
}
