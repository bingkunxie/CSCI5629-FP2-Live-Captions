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
        void Shot(string key,float pitch,float yaw,float fov,string pose="neutral",float seconds=0,float mouth=0)
        {
            head.rotation=Quaternion.Euler(pitch,yaw,0);
            cam.fieldOfView=fov;
            humans.PreviewPose(pose,seconds,mouth);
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
        AddLine(false,"Where did you grow up?","你在哪里长大？");
        AddLine(true,"I grew up in a small town near the sea.","我在海边的一个小镇长大。");
        AddLine(false,reply.speech,reply.translation);
        remaining=172;turn=Turn.Listening;Draw();
        Shot("live",8,14,69,"listen",1.55f,0);
        turn=Turn.Speaking;Draw();
        Shot("interview",6,16,62,"explain",.73f,.47f);Shot("face",1,0,21);Shot("board",-4,39,39);Shot("body",55,0,73);
        Shot("welcome",6,0,32,"welcome",.82f,.55f);
        Shot("explain",6,0,32,"explain",.76f,.69f);
        Shot("portrait",3,0,26,"explain",.76f,.4f);
        Shot("think",6,0,32,"think",1.18f,0);
        Shot("listen",6,0,32,"listen",1.6f,0);
        Shot("smile",2,0,16,"smile",.95f,0);
        Shot("encourage",6,0,32,"encourage",.92f,.6f);
        AddLine(true,"I really enjoy walking along the water in the evenings. There is a path from my parents’ house to the old lighthouse, so we used to go there almost every weekend.","我很喜欢傍晚沿着海边散步。从我父母家有一条小路通往老灯塔，我们以前几乎每个周末都去那里。");
        AddLine(false,"How has the area around the lighthouse changed since then?","从那以后，灯塔周围有什么变化？");
        ScrollBoard(0,1);Shot("recent",-4,37,39);
        ScrollBoard(1,.46f);Shot("scroll",-4,37,39);
        HandMode(true);SwitchUI();ScrollBoard(-1,10);Shot("hands",9,14,69,"welcome",.82f,.3f);
        Clear(ref surface);Clear(ref board);
        for(int i=0;i<ExaminerNames.Length;i++)
        {
            ShowExaminer(i);
            Shot("cast-"+i,4,0,27,new[]{"welcome","explain","listen","encourage"}[i],i==2?1.5f:.8f,i==2?0:.35f);
            Shot("close-"+i,0,0,14,"smile",.8f,.05f);
            Shot("rest-"+i,4,0,28,"neutral",1,0);
        }
        cam.targetTexture=null;DestroyImmediate(rt);DestroyImmediate(bitmap);
    }
}
#endif
