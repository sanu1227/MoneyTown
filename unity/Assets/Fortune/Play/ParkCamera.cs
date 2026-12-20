using System;
using UnityEngine;

namespace Sillyeok
{
    // Canvas geometry is rendered by the camera. Match its edge coverage
    // when saving a strip, badge, newspaper or frame from the live player.
    internal static class ParkCamera
    {
        internal static int Samples(int width,int height)
        {
            int vram=SystemInfo.graphicsMemorySize;
            int desired=(vram>0 && vram<2048) || (long)width*height>4000000 ? 2 : 4;
            var spec=new RenderTextureDescriptor(width,height,RenderTextureFormat.ARGB32,24) {
                msaaSamples=desired
            };
            int supported=SystemInfo.GetRenderTextureSupportedMSAASampleCount(spec);
            return supported>=desired?desired:supported>=2?2:1;
        }

        internal static void Configure(Camera camera)
        {
            int samples=Samples(Screen.width,Screen.height);
            int level=samples>1?samples:0;
            if(QualitySettings.antiAliasing!=level) QualitySettings.antiAliasing=level;
            camera.allowHDR=false;
            camera.allowMSAA=samples>1;
        }

        internal static Texture2D Capture(Camera camera,int width,int height,Action prepare=null,bool smooth=true)
        {
            var saved=camera.targetTexture;
            var active=RenderTexture.active;
            int count=smooth && camera.allowMSAA?Samples(width,height):1;
            var page=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.Default,count);
            RenderTexture flat=null;
            Texture2D result=null;
            try {
                camera.targetTexture=page;
                prepare?.Invoke();
                Canvas.ForceUpdateCanvases();
                camera.Render();
                if(page.antiAliasing>1) {
                    flat=RenderTexture.GetTemporary(width,height,0,RenderTextureFormat.ARGB32);
                    // Sampling the color attachment lets Unity resolve it on
                    // D3D11. A manual resolve can miss the camera's final pass.
                    Graphics.Blit(page,flat);
                }
                RenderTexture.active=flat?flat:page;
                result=new Texture2D(width,height,TextureFormat.RGB24,false);
                result.ReadPixels(new Rect(0,0,width,height),0,0,false);
                result.Apply(false,false);
                return result;
            }
            catch {
                if(result) UnityEngine.Object.Destroy(result);
                throw;
            }
            finally {
                camera.targetTexture=saved;
                RenderTexture.active=active;
                if(flat) RenderTexture.ReleaseTemporary(flat);
                RenderTexture.ReleaseTemporary(page);
            }
        }
    }
}
