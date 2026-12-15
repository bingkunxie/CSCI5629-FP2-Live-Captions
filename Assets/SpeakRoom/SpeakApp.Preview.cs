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

        var rt=new RenderTexture(1800,1200,24){antiAliasing=4};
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
        // Prime asynchronous shader variants before recording the first slide.
        Shot("warmup",0,0,54);
        Shot("modes",0,0,54);
        OpenChat();Shot("captions",14,0,54);
        ShowModes();humans.DisplayCast(true);view=View.Rooms;Draw();
        Shot("rooms",0,0,54);
        view=View.Setup;Draw();
        Shot("setup",0,0,54);
        var folder="Logs/FinalDemo/";
        if(File.Exists(folder+"exchange.json"))
        {
            var test=Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(folder+"exchange.json"));
            view=View.Summary;feedback=(string)test["feedback"];Draw();
            Shot("feedback",0,0,50);
            File.Copy("Logs/speak-feedback.png",folder+"feedback.png",true);
            page=1;Draw();Shot("feedback-end",0,0,50);
            page=0;view=View.Live;turn=Turn.Speaking;remaining=157;
            AddLine(false,(string)test["q"],"早上好。我们聊聊你的家乡吧。你在哪里长大？");
            AddLine(true,(string)test["answer"],(string)test["next"]["answerTranslation"]);
            AddLine(false,(string)test["next"]["speech"],(string)test["next"]["translation"]);
            Draw();ScrollBoard(0,1);
            Shot("sample",7,13,68,"explain",.74f,.36f);
            Shot("followup",-3.6f,37,36,"nod",.34f,.2f);
            ManualOffset(0);Shot("answer",-3.6f,37,36);
            view=View.Setup;Draw();ResetTranscript();
        }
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
        ShowExaminer(0);
        Shot("cover",3.7f,-10,37,"welcome",.75f,.2f);
        Shot("room",2,-10,64,"listen",1.75f,0);
        cam.targetTexture=null;DestroyImmediate(rt);DestroyImmediate(bitmap);
    }
}
#endif
