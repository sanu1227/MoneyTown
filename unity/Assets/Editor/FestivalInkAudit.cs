using System;
using System.IO;
using UnityEngine;

namespace Sillyeok.Editor
{
    // A fixed, one-to-one draw isolates image changes from random game state,
    // camera motion and layout. Only used by the optional FestivalArt check.
    internal sealed class FestivalInkAudit
    {
        long pixels,ink;
        double colorError,alphaError,worstColor,worstAlpha;
        string colorSheet,alphaSheet;
        int sheets;

        public void Compare(Texture2D art,Vector2Int view,string path)
        {
            var original=new Texture2D(2,2,TextureFormat.RGBA32,false);
            var actual=new Texture2D(view.x,view.y,TextureFormat.RGBA32,false);
            var save=RenderTexture.active;
            var target=RenderTexture.GetTemporary(art.width,art.height,0,RenderTextureFormat.ARGB32);
            try {
                if(!ImageConversion.LoadImage(original,File.ReadAllBytes(path)) ||
                    original.width!=view.x || original.height!=view.y) throw new InvalidDataException(path);
                Graphics.Blit(art,target);
                RenderTexture.active=target;
                actual.ReadPixels(new Rect(0,art.height-view.y,view.x,view.y),0,0,false);
                Measure(art.name,original.GetPixels32(),actual.GetPixels32());
            } finally {
                RenderTexture.active=save;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.DestroyImmediate(original);
                UnityEngine.Object.DestroyImmediate(actual);
            }
        }

        static int Square(int x) => x*x;
        void Measure(string name,Color32[] source,Color32[] rendered)
        {
            long color=0,alpha=0,visible=0;
            for(int i=0;i<source.Length;i++) {
                var a=source[i];
                var b=rendered[i];
                alpha+=Square(a.a-b.a);
                // Ignore hidden RGB outside the ink, but keep those alpha samples.
                if(a.a<16) continue;
                color+=Square(a.r-b.r)+Square(a.g-b.g)+Square(a.b-b.b);
                visible++;
            }
            if(visible==0) throw new InvalidDataException("Empty artwork "+name);
            double rgb=Math.Sqrt(color/(3.0*visible)),opacity=Math.Sqrt((double)alpha/source.Length);
            if(rgb>worstColor) { worstColor=rgb; colorSheet=name; }
            if(opacity>worstAlpha) { worstAlpha=opacity; alphaSheet=name; }
            colorError+=color;
            alphaError+=alpha;
            ink+=visible;
            pixels+=source.Length;
            sheets++;
        }
        public string Report()
        {
            if(sheets==0) throw new InvalidDataException("No compressed artwork");
            string result=FormattableString.Invariant($" readback={sheets} pixels={pixels} rgbRMSE={Math.Sqrt(colorError/(3*ink)):F3} alphaRMSE={Math.Sqrt(alphaError/pixels):F3} worstRGB={colorSheet}/{worstColor:F3} worstA={alphaSheet}/{worstAlpha:F3}");
            if(worstColor>12 || worstAlpha>7) throw new InvalidDataException("Visible artwork drift"+result);
            return result;
        }
    }
}
