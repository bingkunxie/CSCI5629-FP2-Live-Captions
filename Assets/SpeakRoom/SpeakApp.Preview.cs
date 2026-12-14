#if UNITY_EDITOR
using UnityEngine;
using TMPro;
using System.IO;

public sealed partial class SpeakApp
{
    public void PreviewStudio()
    {
        Start();
        var cam=head.GetComponent<Camera>();

        var rt=new RenderTexture(1440,960,24);
        cam.targetTexture=rt;
        var bitmap=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
        void Shot(string key,float pitch,float yaw,float fov)
        {
            head.rotation=Quaternion.Euler(pitch,yaw,0);
            cam.fieldOfView=fov;
            humans.RefreshPose();
            Canvas.ForceUpdateCanvases();
            foreach(var label in FindObjectsByType<TMP_Text>())label.ForceMeshUpdate(true,true);
            Canvas.ForceUpdateCanvases();
            cam.Render();cam.Render();
            RenderTexture.active=rt;
            bitmap.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);bitmap.Apply();
            File.WriteAllBytes("Logs/speak-"+key+".png",bitmap.EncodeToPNG());
            RenderTexture.active=null;
        }
        Shot("setup",0,0,54);
        view=View.Live;
        reply=new SpeakReply{speech="What do you enjoy about living in your hometown?",translation="你喜欢家乡的哪些方面？"};
        answer="I grew up in a small town near the sea.";translated="我在海边的一个小镇长大。";
        remaining=172;turn=Turn.Listening;Draw();
        Shot("live",8,12,68);Shot("face",1,0,21);Shot("board",0,39,39);Shot("body",55,0,73);
        cam.targetTexture=null;DestroyImmediate(rt);DestroyImmediate(bitmap);
    }
}
#endif
