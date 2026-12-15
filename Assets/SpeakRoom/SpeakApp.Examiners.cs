using System.Collections.Generic;
using UnityEngine;

public sealed partial class SpeakApp
{
    // Appearance and voice travel together. Difficulty and persona remain user choices.
    static readonly string[] ExaminerNames={"Sarah","Marcus","Lin","David"};
    static readonly string[] EnglishVoices={"en-GB-SoniaNeural","en-US-GuyNeural","en-AU-NatashaNeural","en-GB-RyanNeural"};
    static readonly string[] ChineseVoices={"zh-CN-XiaoxiaoNeural","zh-CN-YunxiNeural","zh-TW-HsiaoChenNeural","zh-CN-YunjianNeural"};
    readonly List<int> pool=new();
    int actor,lastActor=-1;
    Material deskSurface;

    void ChooseExaminer()
    {
        if(pool.Count==0)
            for(int i=0;i<ExaminerNames.Length;i++)pool.Add(i);
        // Each completed rotation includes every examiner exactly once. Editing setup
        // or retrying a network failure doesn't spend a second place in the rotation.
        int k=Random.Range(0,pool.Count);
        if(pool.Count>1 && pool[k]==lastActor)
            k=(k+Random.Range(1,pool.Count))%pool.Count;
        actor=pool[k];
        pool.RemoveAt(k);
    }

    void ShowExaminer(int index)
    {
        if(humans && humans.Actor==index)return;
        var old=humans;
        var next=new GameObject("Participants").AddComponent<SpeakHumans>();
        next.Actor=index;
        next.Persona=Personas[persona];
        next.DeskSurface=deskSurface;
        next.LeftHandModel=leftHandModel;
        next.RightHandModel=rightHandModel;
        try{next.Build(head,left,right,voice);}
        catch
        {
            RemoveCast(next);
            throw;
        }
        humans=next;
        if(realRoom && hasPlace)humans.PlaceExaminer(examinerFloor,examinerRotation,seatHeight);
        if(old)RemoveCast(old);
    }
    static void RemoveCast(SpeakHumans cast)
    {
        cast.gameObject.SetActive(false);
        if(Application.isPlaying)Destroy(cast.gameObject);
        else DestroyImmediate(cast.gameObject);
    }
}
