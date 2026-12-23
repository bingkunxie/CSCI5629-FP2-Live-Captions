using System;
using FP2.Captions;
using TMPro;
using UnityEngine;

public sealed partial class SpeakApp
{
    bool choosingRoom, chatMandarin, listening, cameraReady, cameraFailed;
    float cameraDeadline,repeatPhraseUntil;
    ConversationCaptions conversation;
    string lastSource="",lastTranslation="";
    TMP_Text chatStatus,chatSource,chatTranslation;

    void ShowModes()
    {
        ++scanId;
        StopChat();
        lastSource=lastTranslation="";
        SetReal(false);
        if(humans)humans.DisplayCast(false);
        choosingRoom=false;
        optionsOpen=false;
        view=View.Modes;
        error="";
        Draw();
    }

    void ModesPanel()
    {
        Header(L("Who are you talking to?","你想和谁对话？"));
        Button(L("Talk to a person","和真人聊"),0,74,900,88,OpenChat,true,36);
        Label(surface,L("See live captions as the other person speaks.","看着对方交谈，实时阅读双语字幕。"),0,-12,970,62,30,ink,false,true);
        Button(L("Practice with AI","和 AI 练习"),0,-126,900,88,()=>{
            if(humans)humans.DisplayCast(true);
            choosingRoom=true;
            view=View.Rooms;Draw();
        },false,36);
        string hint=saved!=null && saved.Count>0?
            L("Practice a topic or a line you saved.","用话题或收藏的句子练习口语。"):
            L("Answer questions and get feedback on your speaking.","和 AI 练习口语，结束后查看反馈。");
        Label(surface,hint,0,-211,970,62,30,ink,false,true);
        Label(surface,handsOnly?L("Point and pinch to choose.","指向按钮，捏合手指选择。"):
            L("Point and squeeze the right trigger to choose.","指向按钮，按右扳机选择。"),0,-316,976,56,28,accent,true,true);
    }

    void OpenChat()
    {
        view=View.Chat;
        cameraReady=false;cameraFailed=false;
        cameraDeadline=Now+8;
        lastSource=lastTranslation=error="";
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if(!OVRManager.IsInsightPassthroughSupported())cameraFailed=true;
            else SetReal(true);
        }
        catch(Exception){cameraFailed=true;}
#else
        cameraReady=true;
#endif
        Draw();
    }

    TranslationDirection ChatDirection=>chatMandarin?TranslationDirection.MandarinToEnglish:TranslationDirection.EnglishToMandarin;

    void StartChat()
    {
        if(!cameraReady || cameraFailed || listening)return;
        error="";
        repeatPhraseUntil=0;
        try
        {
            if(conversation!=null && conversation.Failed)
            {
                conversation.Retry();
            }
            else
            {
                conversation?.Dispose();
                conversation=new ConversationCaptions(SpeakInterview.CaptionGateway(ChatDirection),ChatDirection);
            }
            listening=true;
        }
        catch(Exception)
        {
            error=L("Check the course gateway key and try again.","请检查课程服务密钥后重试。");
        }
        Draw();
    }

    void StopChat()
    {
        listening=false;
        saveNoticeUntil=repeatPhraseUntil=0;
        if(view==View.Chat)StopMic(false);
        conversation?.Dispose();
        conversation=null;
    }

    void PauseChat()
    {
        StopChat();
        error="";
        Draw();
    }

    void SwapChat()
    {
        bool resume=listening;
        StopChat();
        chatMandarin=!chatMandarin;
        lastSource=lastTranslation=error="";
        if(resume)StartChat();else Draw();
    }

    void ChatUpdate()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!cameraReady && !cameraFailed)
        {
            if(OVRManager.IsInsightPassthroughInitialized())cameraReady=true;
            else if(Now>cameraDeadline)cameraFailed=true;
            if(cameraReady || cameraFailed)Draw();
        }
#endif
        if(!listening || conversation==null)return;
        if(conversation.Failed)
        {
            listening=false;
            StopMic(false);
            error=conversation.CanRetry?L("Translation failed. Retry without repeating.","翻译失败，可直接重试，无需重说。"):
                L("No transcript. Check the connection, restart captions and repeat.","未获得原文，请检查网络，重新开启字幕后再说一遍。");
            Draw();
            return;
        }
        if(recording==null && !conversation.Full)
        {
            StartMic();
            if(!recording){StopChat();Draw();return;}
        }
        if(recording)Sample(true);
        UpdateChatText();
    }

    void ChatPanel()
    {
        surface=CanvasAt("Live translation",Vector3.zero,Vector3.zero,1140,404,.00093f);
        // Keep the other person's face clear. Only the small caption strip follows the headset.
        surface.SetParent(head,false);
        surface.localPosition=new Vector3(0,-.36f,1.16f);
        surface.localRotation=Quaternion.Euler(17,0,0);
        Block(surface,0,0,1140,404,new Color(.024f,.077f,.086f,.89f));
        saveAction=null;savedMark=null;
        chatStatus=Label(surface,"",0,158,1080,58,28,mint,false,true);
        chatTranslation=Label(surface,"",0,62,1070,128,45,paper,true,true);
        chatSource=Label(surface,"",0,-45,1068,82,31,fog,false,true);
        Button(L("Back","返回"),-422,-143,220,78,ShowModes);
        if(cameraReady && !cameraFailed)
        {
            Button(chatMandarin?L("Mandarin → English","普通话 → 英语"):L("English → Mandarin","英语 → 普通话"),
                -84,-143,416,78,SwapChat,false,28);
            if(listening)Button(L("Pause","暂停"),337,-143,382,78,PauseChat,true);
            else Button(conversation!=null && conversation.CanRetry?L("Retry translation","重试翻译"):lastSource.Length>0?L("Resume","继续"):L("Start captions","开始字幕"),
                337,-143,382,78,StartChat,true);
        }
        RefreshSaveAction();
        UpdateChatText();
    }

    void UpdateChatText()
    {
        if(!chatStatus)return;
        if(conversation!=null && conversation.Source.Length>0 &&
            (lastSource!=conversation.Source || lastTranslation!=conversation.Translation))
        {
            lastSource=conversation.Source;
            lastTranslation=conversation.Translation;
            RefreshSaveAction();
        }
        chatStatus.text=cameraFailed?L("Passthrough unavailable. Return and try again.","透视不可用，请返回后重试。"):
            !cameraReady?L("Starting passthrough…","正在开启透视…"):
            error.Length>0?error:
            Now<saveNoticeUntil?saveNotice:
            !listening?L("Microphone off","麦克风已关闭"):
            conversation.Full && !recording?L("Catching up. Microphone paused.","正在处理字幕，收音暂时暂停。"):
            Now<repeatPhraseUntil?L("I couldn’t hear that. Please repeat.","没有听清，请再说一遍。"):
            conversation.Busy?L("Listening and translating…","正在收音和翻译…"):
            L("Listening • Pause briefly between phrases","正在收音，请在句间稍作停顿");
        chatTranslation.text=lastSource.Length>0?lastTranslation:
            cameraReady && !cameraFailed?(listening?L("Listening for speech…","正在等待说话…"):
            (chatMandarin?L("The speaker uses Mandarin","对方说普通话"):L("The speaker uses English","对方说英语"))):"";
        chatSource.text=lastSource.Length>0?lastSource:
            !listening && cameraReady && !cameraFailed?L("Select the language to switch. Ask before sending speech for translation.","点击下方切换语言。发送语音翻译前，请先征得对方同意。"):"";
    }
}
