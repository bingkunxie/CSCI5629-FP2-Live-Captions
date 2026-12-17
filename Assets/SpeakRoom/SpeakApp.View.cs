using System;
using UnityEngine;
using TMPro;

public sealed partial class SpeakApp
{
    int pick,alternateCaptions=2;
    string topicBeforeEdit;
    bool optionsOpen;
    TMP_Text topicField,topicHint;
    static readonly int[] basicFields={0,1,4,5};
    static readonly int[] extraFields={2,3,6};
    int shownSeconds=-1;
    string[] Choices(int field)
    {
        switch(field)
        {
            case 0:return new[]{L("English","英语"),L("Mandarin","普通话")};
            case 1:
                var names=(string[])Exams.Clone();
                if(zh){names[^3]="日常对话";names[^2]="求职面试";names[^1]="其他";}
                return names;
            case 2:return zh?new[]{"入门","基础","中级","中高级","高级"}:Levels;
            case 3:return zh?new[]{"鼓励型","专业型","严格型"}:Personas;
            case 4:return new[]{L("Practice","练习"),L("Mock exam","模拟考试")};
            case 5:return new[]{L("3 min","3 分钟"),L("5 min","5 分钟"),L("10 min","10 分钟")};
            default:return new[]{L("Bilingual","双语"),L("Original only","仅原文"),L("Hidden","隐藏")};
        }
    }
    int Index(int f)=>f switch{0=>mandarin?1:0,1=>exam,2=>level,3=>persona,4=>mock?1:0,5=>duration,_=>captions};
    string Title(int f)=>new[]{L("Practice language","练习语言"),L("Speaking task","口语任务"),L("Your level","当前水平"),L("Examiner","考官风格"),L("Session","模式"),L("Duration","时长"),L("Whiteboard","字幕板")}[f];
    string Value(int f)=>f==1 && rehearsal.Length>0?L("Saved line","收藏句子"):
        f==1 && exam==Exams.Length-1 && custom.Length>0?custom:Choices(f)[Index(f)];
    void Select(int i)
    {
        view=View.Setup;
        switch(pick)
        {
            case 0:if(mandarin!=(i==1)){mandarin=i==1;exam=0;custom="";}break;
            case 1:
                if(i==Exams.Length-1){topicBeforeEdit=custom;view=View.Custom;}
                else exam=i;
                break;
            case 2:level=i;break;
            case 3:persona=i;break;
            case 4:
                if(mock!=(i==1))
                {
                    mock=i==1;
                    (captions,alternateCaptions)=(alternateCaptions,captions);
                }
                break;
            case 5:duration=i;break;
            case 6:captions=i;break;
        }
        error="";Draw();
    }
    (bool zh,bool hidden,bool manual,bool hands,bool paused,bool failed,bool repeat,int mode) liveLayout;
    void Draw()
    {
        // Most transitions during a reply only change the label. Rebuilding the
        // controller targets and text canvas for every audio step creates spikes.
        if(view==View.Live && !realRoom)
        {
            var layout=(zh,hidden,manual,handsOnly,paused,turn==Turn.Failed,CanRepeat,captions);
            if(status && surface && clock && layout==liveLayout && (hidden || (board && boardMode==captions)))
            {
                UpdateStatus();
                return;
            }
            liveLayout=layout;
        }
        targets.Clear();Clear(ref surface);status=clock=null;
        if(view!=View.Live || hidden)
        {
            Clear(ref board);visibleRows.Clear();dragging=false;
        }
        if(view==View.Chat){ChatPanel();return;}
        if(realRoom && view!=View.Place)AlignMenu();
        if(view==View.Place){PlacePanel();return;}
        if(view==View.Live){LivePanel();return;}
        surface=CanvasAt("SpeakRoom",new Vector3(0,1.225f,1.04f),Vector3.zero,1080,760,.00102f);
        Block(surface,0,0,1080,760,paper);
        Block(surface,0,321,1080,118,ink);
        Label(surface,"SpeakRoom VR", -244,323,510,87,49,paper,true);
        Button(zh?"English":"中文",401,321,190,66,SwitchUI,true);
        if(view==View.Modes){ModesPanel();return;}
        if(view==View.Rooms){RoomOptions();return;}
        if(view==View.Scan){ScanPanel();return;}
        if(view==View.Saved){SavedPanel();return;}
        if(view==View.Setup)SetupPanel();
        else if(view==View.Pick)
        {
            Header(Title(pick));
            var options=Choices(pick);
            for(int i=0;i<options.Length;i++)
            {
                int j=i;
                Button(options[i],i%2==0?-245:245,72-(i/2)*114,456,89,()=>Select(j),i==Index(pick),32);
            }
            Button(L("Back","返回"),0,-295,388,77,()=>{view=View.Setup;Draw();});
        }
        else if(view==View.Custom)CustomPanel();
        else if(view==View.Ready)
        {
            Header(L("Your examiner is "+ExaminerNames[actor],"本次考官为 "+ExaminerNames[actor]));
            Label(surface,Value(1)+"   /   "+Value(0)+"   /   "+Value(5),0,69,993,88,36,accent,true,true);
            Label(surface,L("Listen first. Then answer out loud.","先听问题，再开口回答。"),0,-29,958,71,36,ink,true,true);
            Label(surface,handsOnly?L("Pause briefly to send your answer.","说完稍作停顿，就会自动提交。"):
                L("Pause to send, or hold the left trigger while you speak.","停顿后自动提交，也可以按住左扳机说话。"),0,-108,986,83,29,ink,false,true);
            Label(surface,error,0,-188,968,61,27,accent,false,true);
            Button(L("Edit setup","修改设置"),-255,-286,400,88,Home);
            Button(mock?L("Start mock exam","开始模拟考试"):L("Start practice","开始练习"),208,-286,496,88,StartSession,true,35);
        }
        else if(view==View.Summary)
        {
            Header(reviewFailed && feedback.Length>0?L("Last feedback • Refresh failed","刷新失败，保留上次反馈"):L("Your feedback","练习反馈"));
            string message=feedback.Length>0?feedback:reviewFailed?
                L("Feedback unavailable. Check the connection and retry.","反馈暂不可用，请检查网络并重试。"):
                L("Answer one question to receive coaching.","回答至少一个问题后即可获得反馈。");
            var review=Label(surface,message,0,-38,975,355,30,ink);
            review.enableAutoSizing=false;review.overflowMode=TextOverflowModes.Page;
            review.alignment=TextAlignmentOptions.TopLeft;
            review.ForceMeshUpdate();
            if(review.textInfo.pageCount>1)
            {
                review.fontSize=28;review.ForceMeshUpdate();
                if(review.textInfo.pageCount>1)
                {
                    review.rectTransform.sizeDelta=new Vector2(975,288);
                    review.rectTransform.anchoredPosition=new Vector2(0,-6);
                    review.ForceMeshUpdate();
                }
            }
            int count=Math.Max(1,review.textInfo.pageCount);
            page=Mathf.Clamp(page,0,count-1);review.pageToDisplay=page+1;
            if(count>1)Button(L("Next page","下一页")+"   "+(page+1)+" / "+count,0,-201,384,63,()=>{page=(page+1)%count;Draw();});
            Button(L("Edit setup","修改设置"),-240,-289,440,82,Home);
            if(answers>0 && !reviewFailed)
                Button(L("Refresh","刷新反馈"),159,321,222,66,Finish);
            if(answers>0 && reviewFailed)
                Button(L("Retry feedback","重试反馈"),240,-289,440,82,Finish,true);
            else
                Button(mock?L("Try again","再考一次"):L("Practice again","再练一次"),240,-289,440,82,PracticeAgain,true);
        }
        else
        {
            bool dictation=topicBeforeEdit!=null;
            Header(dictation?L("Transcribing your topic…","正在识别题目…"):
                view==View.Reviewing?L("Reviewing your answers…","正在分析回答…"):L("Preparing your session…","正在准备…"));
            Label(surface,dictation?Value(0):Value(0)+"   /   "+Value(1),0,10,944,112,40,accent,true,true);
            Button(L("Back to setup","返回设置"),0,-270,418,84,Home);
        }
    }
    void SetupPanel()
    {
        if(optionsOpen)
        {
            Header(L("More settings","更多设置"));
            for(int i=0;i<extraFields.Length;i++)
            {
                int field=extraFields[i];
                float y=68-106*i;
                Label(surface,Title(field),-287,y,370,74,33,ink,true);
                Button(Value(field),199,y,548,80,()=>PickField(field),false,32);
            }
            Button(L("Done","完成"),0,-282,946,82,()=>{optionsOpen=false;Draw();},true,33);
            return;
        }
        Button(L("Modes","切换模式"),159,321,222,66,ShowModes);
        for(int i=0;i<basicFields.Length;i++)
        {
            int field=basicFields[i];
            float x=i%2==0?-249:249,y=206-128*(i/2);
            Label(surface,Title(field),x,y,467,42,27,accent,true);
            Button(Value(field),x,y-58,467,72,()=>PickField(field),false,32);
        }
        Button(realRoom?L("Real room","现实房间"):L("Virtual room","虚拟房间"),-249,-94,467,72,()=>{
            choosingRoom=false;view=View.Rooms;Draw();
        });
        Button(L("More settings","更多设置"),249,-94,467,72,()=>{optionsOpen=true;Draw();});
        string summary=Value(2)+"   ·   "+Value(3)+"   ·   "+Value(6);
        Label(surface,error.Length>0?error:summary,0,-185,978,74,27,error.Length>0?ink:accent,false,true);
        bool hasLines=saved!=null && saved.Count>0;
        if(hasLines)Button(L("Saved lines","收藏句子")+" ("+saved.Count+")",-249,-287,467,88,()=>BrowseLine(0),false,31);
        Button(L("Get ready","准备开始"),hasLines?249:0,-287,hasLines?467:965,88,Prepare,true,34);
    }
    void PickField(int field)
    {
        pick=field;
        view=View.Pick;
        Draw();
    }

    void Header(string title)=>Label(surface,title,0,189,1000,95,43,ink,true,true);
    void SwitchUI()
    {
        zh=!zh;brain?.SetUI(zh);
        if(error.Length>0)error=L(issue.en,issue.cn);
        Draw();
    }
    string TopicText=>string.IsNullOrEmpty(custom)?L("Type a topic or dictate it.","输入题目，或使用语音输入。"):custom;
    void TypeTopic(char key)
    {
        if(key=='\b')
        {
            if(custom.Length==0)return;
            int length=custom.Length;
            custom=custom.Substring(0,length-(length>1 && char.IsSurrogatePair(custom,length-2)?2:1));
        }
        else if(custom.Length<160)custom+=key;
        topicField.text=TopicText;
        if(error.Length>0){error="";topicHint.text="";}
    }
    void CustomPanel()
    {
        topicField=Label(surface,TopicText,0,174,958,131,32,ink,false,true);
        string[] rows={"QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
        for(int r=0;r<rows.Length;r++)for(int i=0;i<rows[r].Length;i++)
        {
            char ch=rows[r][i];
            Button(ch.ToString(),(i-(rows[r].Length-1)/2f)*96,55-r*77,84,66,()=>TypeTopic(ch));
        }
        Button(L("Space","空格"),-353,-176,238,64,()=>TypeTopic(' '));
        Button(L("Delete","退格"),-92,-176,245,64,()=>TypeTopic('\b'));
        Button(customRecording?L("Stop dictation","结束口述"):L("Dictate","语音输入"),265,-176,402,64,()=>{if(customRecording)StopMic(true);else StartMic(true);},true);
        topicHint=Label(surface,error,0,-236,975,45,24,accent,false,true);
        Button(L("Cancel","取消"),-247,-303,438,76,Home);
        Button(L("Use topic","使用题目"),247,-303,438,76,AcceptTopic,true);
    }
    void AcceptTopic()
    {
        if(string.IsNullOrWhiteSpace(custom))
        {
            Issue("Enter a topic first.","请先输入题目。");
            topicHint.text=error;
            return;
        }
        custom=custom.Trim();
        topicBeforeEdit=null;
        exam=Exams.Length-1;
        Home();
    }
    bool CanRepeat=>!paused && (turn==Turn.Wait||turn==Turn.Listening);
    void LivePanel()
    {
        surface=CanvasAt("Desk controls",new Vector3(0,.882f,.735f),new Vector3(24,0,0),1140,236,.000726f);
        Block(surface,0,0,1140,236,ink);
        bool repeatAvailable=CanRepeat;
        status=Label(surface,"",repeatAvailable?-162:-75,59,repeatAvailable?760:940,80,34,paper,true);
        shownSeconds=-1;
        clock=Label(surface,"",473,59,157,72,34,mint,true,true);
        Button(hidden?L("Show board","显示字幕"):L("Hide board","隐藏字幕"),-420,-46,250,92,()=>{hidden=!hidden;Draw();},true,30);
        if(turn==Turn.Failed && !paused)Button(L("Retry","重试"),-178,-46,200,92,Repeat);
        else Button(paused?L("Resume","继续"):L("Pause","暂停"),-178,-46,200,92,Pause);
        if(handsOnly)Label(surface,L("Auto listening","自动收音"),74,-46,272,92,27,mint,false,true);
        else Button(manual?L("Use auto","自动收音"):L("Use left trigger","按键说话"),74,-46,272,92,ChangeMic,false,27);
        Button(zh?"EN":"中文",283,-46,106,92,SwitchUI);
        Button(L("Finish","结束"),444,-46,184,92,Finish);
        UpdateStatus();
        if(repeatAvailable)
            Button(L("Repeat","再听一次"),308,58,166,73,Repeat,false,27);
        if(hidden)return;
        EnsureBoard();
    }
    void ChangeMic()
    {
        manual=!manual;
        if(turn==Turn.Listening){StopMic(false);turn=Turn.Wait;listenAt=Now+.2f;}
        Draw();
    }
    void UpdateStatus()
    {
        string s=paused?L("Paused","已暂停"):turn switch
        {
            Turn.Speaking=>L("Examiner speaking","考官发言中"),
            Turn.Thinking=>L("Preparing a question…","正在准备问题…"),
            Turn.Transcribing=>L("Processing your answer…","正在识别回答…"),
            Turn.Failed=>error,
            Turn.Listening=>manual?L("Release left trigger to send","松开左扳机提交"):gate.Heard?L("Listening…  Pause to send","正在听… 停顿后自动提交"):L("Your turn. Speak when ready.","轮到你了，请开始说话。"),
            _=>error.Length>0?error:manual?L("Hold left trigger to speak","按住左扳机说话"):L("Your turn","轮到你了")
        };
        if(status.text!=s)status.text=s;
        int seconds=Mathf.CeilToInt(remaining);
        if(shownSeconds==seconds)return;
        shownSeconds=seconds;
        clock.text=(seconds/60)+":"+(seconds%60).ToString("00");
    }
}
