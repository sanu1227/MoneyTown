using UnityEngine;

namespace Sillyeok
{
    // Keep the illustrated book and in-game marks on the same 64 × 64 grid.
    // Triangulation happens in Sync-Night, never on a UI repaint.
    internal readonly partial struct DuoArt
    {
        public void RivalMark(int id)
        {
            if((uint)id>=RivalInkData.Count) return;
            var bytes=RivalInkData.Marks;
            int p=RivalInkData.Offsets[id], end=RivalInkData.Offsets[id+1];
            while(p<end) {
                int tag=bytes[p++], form=tag>>4, tint=RivalInkData.Palette[tag&15];
                if(form==0) {
                    var center=new Vector2(bytes[p++]-32,bytes[p++]-32);
                    int radius=bytes[p++];
                    Disk(center,radius,tint,radius>=8?1:2);
                } else if(form==1) {
                    float radius=bytes[p++]*.5f;
                    int count=bytes[p++];
                    var from=Vector2.zero;
                    for(int i=0;i<count;i++) {
                        var to=new Vector2(bytes[p++]-32,bytes[p++]-32);
                        if(i>0) {
                            var d=to-from;
                            float length=d.magnitude;
                            Box((from+to)*.5f,d/length,length*.5f,radius,tint);
                        }
                        Disk(to,radius,tint,radius>=4?2:3);
                        from=to;
                    }
                } else {
                    int count=bytes[p++], start=mesh.currentVertCount;
                    for(int i=0;i<count;i++) Point(new Vector2(bytes[p++]-32,bytes[p++]-32),tint);
                    for(int i=0;i<count-2;i++) mesh.AddTriangle(start+bytes[p++],start+bytes[p++],start+bytes[p++]);
                }
            }
        }
    }
}
