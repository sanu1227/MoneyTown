using UnityEngine;
using static Sillyeok.Board;

namespace Sillyeok
{
    // Cup, straw, label and foam share one mesh. The silhouette is the
    // first skill's department. Only the center label depends on the main trait.
    internal readonly partial struct DuoArt
    {
        static readonly int[] Soda={
            0xfd2348,0xff8009,0x87dfff,0xfada1a,0xff6861,0xd9df42,0x935bfd,0x61e9f3,
            0x34deba,0x1471f9,0xfd425a,0xff3953,0x8eca28,0xb62c77,0x68de56,0xffb449
        };

        void Bubble(Vector2 p,float r,int color)
        {
            Disk(p,r,Ink,2);
            Disk(p,.72f*r,color,2);
            Disk(p+r*new Vector2(-.21f,-.22f),.25f*r,White,3);
        }

        void Stripe(Vector2 p,Vector2 q,float width,int tint)
        {
            Vector2 d=q-p;
            Box((p+q)*.5f,d.normalized,d.magnitude*.5f,width,tint);
        }

        void FruitLeaf(Vector2 p,int side=1)
        {
            var u=side*Vector2.right;
            var v=Vector2.up;
            Quad(p-3*u+2*v,p+2*u-9*v,p+18*u-11*v,p+12*u-v,Ink);
            Quad(p+u,p+4*u-6*v,p+14*u-8*v,p+10*u-3*v,0x58e27f);
        }

        void FruitBadge(int fruit,Vector2 p)
        {
            var u=Vector2.right;
            var v=Vector2.up;
            int color=Soda[fruit];
            Disk(p,34,Ink);
            Disk(p,29,Milk);
            switch(fruit) {
                case 0:
                    Stripe(p-10*u+6*v,p-2*u-14*v,2.6f,Ink);
                    Stripe(p+9*u+10*v,p-2*u-14*v,2.6f,Ink);
                    FruitLeaf(p-2*u-12*v);
                    Bubble(p-10*u+5*v,12,color);
                    Bubble(p+10*u+10*v,12,color);
                    break;
                case 1: case 4:
                    Disk(p,23,Ink);
                    Disk(p,19,color);
                    for(int i=0;i<24;i+=4) Stripe(p,p+circle[i]*17,1.9f,Milk);
                    Disk(p,4,Milk,2);
                    if(fruit==1) FruitLeaf(p+2*u-13*v);
                    else { Disk(p+15*u+10*v,9,Ink,2); Disk(p+15*u+10*v,6,Sun,2); }
                    break;
                case 2:
                    Quad(p-18*u-9*v,p-6*u-22*v,p+8*u-22*v,p+18*u-9*v,Ink);
                    Box(p+5*v,u,18,15,Ink);
                    Box(p+4*v,u,14,11,color);
                    Box(p-14*v,u,7,3,White);
                    Emblem(p+4*v,11,Blue);
                    break;
                case 3:
                    var d=new Vector2(.8f,-.6f);
                    Box(p,d,25,5,Ink);
                    Disk(p-6*d,16,Ink); Disk(p+6*d,16,Ink);
                    Disk(p-6*d,12,color); Disk(p+6*d,12,color);
                    Box(p-7*d-6*v,d,6,2,White);
                    FruitLeaf(p+5*u-10*v);
                    break;
                case 5:
                    Disk(p-8*v,12,Ink);
                    Disk(p+6*v,18,Ink);
                    Disk(p-8*v,8,color);
                    Disk(p+6*v,14,color);
                    Disk(p-6*u+4*v,4,White,2);
                    FruitLeaf(p-13*v);
                    break;
                case 6:
                    FruitLeaf(p-11*v,-1);
                    Bubble(p+13*v,11,color);
                    Bubble(p-11*u-5*v,12,Grape);
                    Bubble(p+9*u-6*v,13,color);
                    break;
                case 7:
                    for(int i=0;i<24;i+=4) {
                        var d1=circle[i];
                        Stripe(p,p+d1*23,4,Blue);
                        Disk(p+d1*19,4,color,3);
                    }
                    Disk(p,6,White,2);
                    break;
                case 8:
                    Bubble(p-6*u+8*v,13,color);
                    Bubble(p+9*u-9*v,11,0x00ade6);
                    Bubble(p-11*u-13*v,6,Sky);
                    break;
                case 9:
                    Box(p+u,new Vector2(.94f,.342f),4,17,Ink);
                    Disk(p-8*u+10*v,10,Ink,2);
                    Disk(p-8*u+10*v,6,color,2);
                    Quad(p+4*u-20*v,p+17*u-11*v,p+15*u-2*v,p-2*u-10*v,Ink);
                    Glint(p-11*u-11*v,7);
                    break;
                case 10:
                    Disk(p-3*v,24,Ink);
                    Disk(p-3*v,20,0x37c354);
                    Disk(p-3*v,15,color);
                    Box(p-16*v,u,23,12,Milk);
                    Box(p-4*v,u,24,3,Ink);
                    Disk(p+7*v,2.8f,Ink,2); Disk(p+9*u+2*v,2.6f,Ink,2); Disk(p-9*u+2*v,2.6f,Ink,2);
                    break;
                case 11:
                    Quad(p-20*u-9*v,p+20*u-9*v,p+7*u+20*v,p-7*u+20*v,Ink);
                    Disk(p-8*v,19,Ink);
                    Quad(p-15*u-7*v,p+15*u-7*v,p+5*u+16*v,p-5*u+16*v,color);
                    Disk(p-7*v,14,color);
                    FruitLeaf(p-11*v,-1); FruitLeaf(p-11*v);
                    Disk(p+9*v,2.6f,Sun,2); Disk(p-7*u,2.6f,Sun,2); Disk(p+7*u,2.6f,Sun,2);
                    break;
                case 12:
                    Bubble(p+4*v,20,color);
                    FruitLeaf(p-12*v,-1);
                    Box(p+7*u+3*v,new Vector2(.2f,-.98f),8,2.4f,0x4e8210);
                    break;
                case 13:
                    Bubble(p+7*u+v,15,Grape);
                    Bubble(p-6*u+5*v,17,color);
                    FruitLeaf(p-10*v);
                    break;
                case 14:
                    Disk(p,22,Ink);
                    Disk(p,17,color);
                    Disk(p,11,Milk);
                    Bubble(p+7*u+8*v,10,0xff75bb);
                    Bubble(p+15*u-11*v,8,0xff97b7);
                    break;
                default:
                    Disk(p,22,Ink);
                    Disk(p,18,color);
                    Box(p-10*v,u,22,6,Milk);
                    Box(p-9*v,u,23,3,Ink);
                    Box(p+3*v,new Vector2(.7f,-.7f),7,2.7f,White);
                    Box(p-7*u+7*v,new Vector2(.7f,.7f),5,2.7f,White);
                    Box(p+9*u+7*v,new Vector2(.8f,-.6f),5,2.7f,White);
                    break;
            }
        }

        public void SodaCup(int state)
        {
            int id=state/128,flavor=NightFizz.Flavor(id),cup=NightFizz.Cup(id);
            float pop=state%128*.01f;
            Vector2 u=Vector2.right,v=Vector2.up,p=(4-4*pop)*v;
            int body=cup==0?Ruby:cup==1?0x00d0cd:cup==2?Grape:Gold;
            int trim=cup==0?Sun:cup==1?Milk:cup==2?0xff85cd:0x1a79dd;
            if(cup==0) {
                for(int i=-1;i<=1;i+=2) {
                    var f=i*u;
                    Quad(p+24*f,p+60*f+29*v,p+64*f+59*v,p+21*f+46*v,Ink);
                    Quad(p+26*f+8*v,p+54*f+31*v,p+56*f+51*v,p+21*f+39*v,trim);
                    Box(p+27*f+57*v,u,13,9,Ink);
                    Box(p+27*f+55*v,u,8,4,Orange);
                }
            } else if(cup==1) {
                Box(p+42*u+2*v,u,25,36,Ink);
                Box(p+42*u+2*v,u,19,30,trim);
                Box(p+42*u+2*v,u,11,24,Ink);
                Box(p-47*v,u,32,21,Ink);
                Box(p-47*v,u,26,15,body);
                for(int i=-1;i<=1;i++) Box(p+i*13*u-53*v,u,3,6,Ink);
            } else if(cup==2) {
                for(int i=-1;i<=1;i+=2) {
                    var d=i*new Vector2(.51f,-.86f);
                    var q=i*new Vector2(.86f,.51f);
                    Box(p+46*d,d,27,10,Ink);
                    Box(p+46*d,d,22,4,trim);
                    Box(p+61*d,d,13,19,Ink);
                    Box(p+61*d,d,8,13,Milk);
                    Box(p+61*d,d,6,2,Ink);
                    Box(p+61*d+7*q,d,6,2,Ink);
                    Box(p+61*d-7*q,d,6,2,Ink);
                }
            } else {
                for(int i=-1;i<=1;i+=2) {
                    var f=i*u;
                    Quad(p+26*f-7*v,p+78*f-26*v,p+63*f+9*v,p+27*f+32*v,Ink);
                    Quad(p+27*f-v,p+69*f-17*v,p+58*f+7*v,p+26*f+26*v,Milk);
                    Stripe(p+36*f+12*v,p+60*f,3,Blue);
                }
            }
            float top=cup==2?37:45,bottom=cup==2?48:cup==1?43:35;
            Quad(p-top*u-37*v,p+top*u-37*v,p+bottom*u+59*v,p-bottom*u+59*v,Ink);
            Quad(p-(top-6)*u-32*v,p+(top-6)*u-32*v,p+(bottom-6)*u+53*v,p-(bottom-6)*u+53*v,body);
            Box(p+46*v,u,bottom-7,4,trim);
            if(cup!=1) {
                var a=p-22*v+8*u;
                var b=p-57*v+18*u;
                var c=b+23*u-7*v;
                Stripe(a,b,9,Ink); Stripe(b-3*u,c,9,Ink);
                Stripe(a,b,4,Milk); Stripe(b,c,4,Milk);
                Stripe(b+7*u-2*v,b+13*u-4*v,4,Ruby);
            }
            var lid=p-(34+9*pop)*v;
            Box(lid,u,top+6,12,Ink);
            Box(lid-v,u,top+1,6,trim);
            Box(lid-2*v-19*u,u,13,2,White);
            FruitBadge(flavor,p+10*v);
            if(pop>.1f) {
                Bubble(new Vector2(-27,-41-25*pop),5+5*pop,Soda[flavor]);
                Bubble(new Vector2(-7,-41-14*pop),3+4*pop,Soda[flavor]);
                Glint(new Vector2(44+15*pop,-26-15*pop),6+7*pop);
                Glint(new Vector2(-44-15*pop,18-27*pop),6+7*pop);
            }
        }
    }
}
