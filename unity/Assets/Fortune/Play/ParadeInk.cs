using UnityEngine;
using static Sillyeok.Board;
using P=Sillyeok.NightParade;

namespace Sillyeok
{
    // Small pieces use the same black contour at menu and street scale.
    // The last seven bits drive a short handoff, bloom, bounce or drum hit.
    internal readonly partial struct DuoArt
    {
        void MarchLine(Vector2 a,Vector2 b,float radius,int color)
        {
            var d=b-a;
            Box((a+b)*.5f,d.normalized,d.magnitude*.5f,radius,color);
            Disk(a,radius,color,2);
            Disk(b,radius,color,2);
        }

        void MarchLamp(Vector2 p,float radius,int color)
        {
            Disk(p,radius,Ink);
            Disk(p,radius*.77f,color);
            Disk(p-new Vector2(.25f,.22f)*radius,radius*.25f,White,2);
        }

        public void Parade(int state)
        {
            int id=state/128;
            float lift=(state%128)*.01f;
            Vector2 x=Vector2.right,y=Vector2.up,o=Vector2.zero;
            switch(id) {
                case P.Baton: {
                    Vector2 across=new Vector2(.69f,-.724f),side=new Vector2(.724f,.69f);
                    var a=across*-53;
                    var b=across*50;
                    MarchLine(a,b,24,Ink);
                    MarchLine(a,b,17,Blue);
                    MarchLine(a,b-side*3,14,Aqua);
                    MarchLine(a+across*19-side*9,b-side*9,4,White);
                    for(int i=-1;i<=1;i++) {
                        Box(across*(i*40),across,10,22,Ink);
                        Box(across*(i*40),across,5,17,i==0?Ruby:Sun);
                    }
                    Emblem(new Vector2(-43,-34),24+8*lift,Ink);
                    Emblem(new Vector2(-43,-34),17+5*lift,Sun);
                    MarchLine(new Vector2(18,49),new Vector2(43,21),5,Ink);
                    MarchLine(new Vector2(42,51),new Vector2(55,36),5,Ink);
                    Glint(b,12);
                    break;
                }
                case P.Flower: {
                    Vector2 a=new Vector2(-5,-7);
                    MarchLine(o,new Vector2(35,54),14,Ink);
                    MarchLine(o,new Vector2(35,54),7,0x20dd97);
                    for(int i=-1;i<=1;i+=2) {
                        Vector2 top=new Vector2(57*i,23),p=new Vector2(27*i,49);
                        Disk(p,24,Ink);
                        MarchLine(p,top,17,Ink);
                        Disk(p,17,0x20dd97);
                        MarchLine(p,top,10,0x6ef775);
                    }
                    for(int pass=0;pass<2;pass++) for(int i=0;i<6;i++) {
                        var b=a+circle[4*i+1]*(35+5*lift);
                        Disk(b,pass==0?29:23,pass==0?Ink:i%2==1?0xff5398:0xff91c9);
                        if(pass==1) Disk(b-y*10-x*6,6,Milk,2);
                    }
                    Disk(a,31,Ink); Disk(a,25,Sun);
                    for(int s=-1;s<=1;s+=2) Disk(a+x*s*10,4.4f,Ink,2);
                    MarchLine(a-x*4+y*11,a+x*3+y*11,3,Ink);
                    break;
                }
                case P.Cars: {
                    var a=new Vector2(0,-2-9*lift);
                    var rod=a+new Vector2(37,-48);
                    MarchLine(a+x*42,rod,5,Ink);
                    MarchLamp(rod,16,Sun);
                    Disk(a-x*9,47,Ink);
                    Disk(a-x*9,39,Blue);
                    Disk(a-x*9,30,Sky);
                    Glint(a-x*20-y*15,14);
                    for(int i=-1;i<=1;i+=2) MarchLamp(new Vector2(i*40,47),23,Indigo);
                    MarchLine(a-x*40+y*14,a+x*39+y*14,34,Ink);
                    MarchLine(a-x*40+y*14,a+x*39+y*14,27,Raspberry);
                    MarchLine(a-x*40+y*8,a+x*39+y*8,20,Ruby);
                    MarchLine(a-x*53+y*37,a+x*53+y*37,15,Ink);
                    MarchLine(a-x*53+y*37,a+x*53+y*37,7,Slate);
                    for(int i=-1;i<=1;i+=2) MarchLamp(a+x*(i*40)+y*9,13,Sun);
                    Emblem(a+y*11,23,Ink);
                    Emblem(a+y*11,17,Sun);
                    break;
                }
                case P.Wave: {
                    var a=new Vector2(-2,1-6*lift);
                    Disk(a,68,Ink);
                    Disk(a,61,Blue);
                    Disk(a-x*4-y*5,54,Aqua);
                    Disk(a+x*15+y*3,37,Ink);
                    Disk(a+x*15+y*3,29,Milk);
                    Disk(a+x*12+y*9,19,Sky);
                    for(int pass=0;pass<2;pass++) for(int i=0;i<4;i++) {
                        int r=26-i*3;
                        var p=a+circle[2+2*i]*(43+3*lift);
                        Disk(p,pass==0?r:r-6,pass==0?Ink:White);
                    }
                    MarchLine(new Vector2(-58,46),new Vector2(55,46),17,Ink);
                    MarchLine(new Vector2(-58,46),new Vector2(55,46),10,Sky);
                    MarchLamp(new Vector2(-49,-52),15,White);
                    Glint(new Vector2(-40,6),15);
                    break;
                }
                case P.Drums: {
                    var a=new Vector2(0,25+6*lift);
                    Box(a,x,61,40,Ink);
                    Box(a,x,54,33,Ruby);
                    for(int i=0;i<5;i++) {
                        var l=a+x*(21*i-52)+y*(i%2==0?-19:19);
                        var r=a+x*(21*i-31)-y*(i%2==0?-19:19);
                        MarchLine(l,r,5,Ink);
                        MarchLine(l,r,3,Sun);
                    }
                    MarchLine(a-x*55-y*31,a+x*55-y*31,16,Ink);
                    MarchLine(a-x*55-y*31,a+x*55-y*31,9,Milk);
                    MarchLine(a-x*53+y*30,a+x*53+y*30,9,Ink);
                    MarchLine(a-x*53+y*30,a+x*53+y*30,4,Aqua);
                    for(int i=-1;i<=1;i+=2) {
                        Vector2 l=new Vector2(58*i,-58),r=new Vector2(18*i,-33+15*lift);
                        MarchLine(l,r,9,Ink);
                        MarchLine(l,r,4,Sun);
                        MarchLamp(r,16,i>0?Ruby:Aqua);
                    }
                    break;
                }
                case P.Wrong: {
                    var a=new Vector2(-7,7);
                    Disk(a,63,Ink); Disk(a,56,Milk); Disk(a,45,Ruby); Disk(a,32,Milk); Disk(a,21,Ruby);
                    var tip=new Vector2(47,-46+7*lift);
                    MarchLine(a,tip,10,Ink);
                    MarchLine(a,tip,4,Indigo);
                    Emblem(tip,30,Ink);
                    Emblem(tip,22,Aqua);
                    for(int i=-1;i<=1;i+=2) {
                        MarchLine(a+new Vector2(i*22,22),a-new Vector2(i*22,22),9,Ink);
                        MarchLine(a+new Vector2(i*22,22),a-new Vector2(i*22,22),4,Sun);
                    }
                    break;
                }
                default: {
                    MarchLine(new Vector2(-45,-57),new Vector2(-45,57),10,Ink);
                    MarchLine(new Vector2(-45,-57),new Vector2(-45,57),5,Sun);
                    Quad(new Vector2(-40,-58),new Vector2(70,-34),new Vector2(46,10),new Vector2(-40,34),Ink);
                    Quad(new Vector2(-40,-51),new Vector2(60,-29),new Vector2(40,5),new Vector2(-40,26),Ruby);
                    Emblem(new Vector2(-6,-15),29,Sun);
                    break;
                }
            }
        }
    }
}
