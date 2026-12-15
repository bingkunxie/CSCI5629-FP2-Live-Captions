using System;
using UnityEngine;
using TMPro;

public sealed partial class SpeakApp
{
    int pick;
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
            case 1:exam=i;if(i==Exams.Length-1)view=View.Custom;break;
            case 2:level=i;break;
            case 3:persona=i;break;
            case 4:mock=i==1;captions=mock?2:0;break;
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
        if(view==View.Setup)
        {
            Button(L("Modes","切换模式"),159,321,222,66,ShowModes);
            for(int i=0;i<7;i++)
            {
                int f=i;
                float x=i%2==0?-252:252,y=198-114*(i/2);
                Label(surface,Title(f),x,y+32,476,44,26,accent,true);
                Button(Value(f),x,y-23,476,68,()=>{pick=f;view=View.Pick;Draw();});
            }
            Label(surface,L("Room","房间"),252,-112,476,44,26,accent,true);
            Button(realRoom?L("Real room","现实房间"):L("Virtual room","虚拟房间"),252,-167,476,68,()=>{choosingRoom=false;view=View.Rooms;Draw();});
            bool hasLines=saved!=null && saved.Count>0;
            if(hasLines)Button(L("Saved lines","收藏句子")+" ("+saved.Count+")",-252,-263,476,76,()=>BrowseLine(0),false,31);
            Button(L("Prepare interview","准备面试"),hasLines?252:0,-263,hasLines?476:982,76,Prepare,true,33);
            Label(surface,error.Length>0?error:handsOnly?L("Point with your right hand and pinch to select.","用右手指向选项，捏合拇指和食指选择。"):L("Point with the right controller and squeeze its trigger to select.","用右手柄指向选项，按右扳机选择。"),0,-340,1002,65,25,ink,false,true);
        }
        else if(view==View.Pick)
        {
            Header(Title(pick));
            var options=Choices(pick);
            for(int i=0;i<options.Length;i++)
            {
                int j=i;
                Button(options[i],i%2==0?-245:245,72-(i/2)*114,456,89,()=>Select(j),i==Index(pick),32);
            }
            Button(L("Back","返回"),0,-295,388,77,Home);
        }
        else if(view==View.Custom)CustomPanel();
        else if(view==View.Ready)
        {
            Header(L("Your examiner is "+ExaminerNames[actor],"本次考官为 "+ExaminerNames[actor]));
            Label(surface,Value(1)+"   /   "+Value(0)+"   /   "+Value(5),0,69,993,88,36,accent,true,true);
            Label(surface,handsOnly?L("Speak after the examiner finishes. Pause to send your answer. Point and pinch to select controls.","考官说完后即可作答。停顿后自动提交，指向并捏合即可操作。"):L("Speak after the examiner finishes. Take a short pause to send your answer. You can also hold the left trigger while speaking.","考官说完后即可作答。停顿片刻会自动提交，也可以按住左扳机说话。"),0,-68,911,149,32,ink,false,true);
            Label(surface,error,0,-188,968,61,27,accent,false,true);
            Button(L("Edit setup","修改设置"),-255,-286,400,88,Home);
            Button(mock?L("Start mock exam","开始模拟考试"):L("Start practice","开始练习"),208,-286,496,88,StartSession,true,35);
        }
        else if(view==View.Summary)
        {
            Header(L("Your feedback","练习反馈"));
            var review=Label(surface,feedback,0,-38,975,355,30,ink);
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
            Button(L("New session","新会话"),-240,-289,440,82,Home,true);
            Button(L("Refresh feedback","重新生成反馈"),240,-289,440,82,Finish);
        }
        else
        {
            Header(view==View.Reviewing?L("Reviewing your answers…","正在分析回答…"):L("Preparing your session…","正在准备…"));
            Label(surface,Value(0)+"   /   "+Value(1),0,10,944,112,40,accent,true,true);
            Button(L("Back to setup","返回设置"),0,-270,418,84,Home);
        }
    }
    void Header(string title)=>Label(surface,title,0,189,1000,95,43,ink,true,true);
    void SwitchUI()
    {
        zh=!zh;brain?.SetUI(zh);error=error.Length>0?L("Please retry.","请重试。"):"";Draw();
    }
    void CustomPanel()
    {
        Label(surface,custom.Length>0?custom:L("Enter a topic or dictate it in your practice language.","请输入题目，或用练习语言口述。"),0,174,958,131,32,ink,false,true);
        string[] rows={"QWERTYUIOP","ASDFGHJKL","ZXCVBNM"};
        for(int r=0;r<rows.Length;r++)for(int i=0;i<rows[r].Length;i++)
        {
            char ch=rows[r][i];
            Button(ch.ToString(),(i-(rows[r].Length-1)/2f)*96,55-r*77,84,66,()=>{if(custom.Length<160)custom+=ch;Draw();});
        }
        Button(L("Space","空格"),-353,-176,238,64,()=>{if(custom.Length<160)custom+=" ";Draw();});
        Button(L("Delete","退格"),-92,-176,245,64,()=>{if(custom.Length>0)custom=custom.Substring(0,custom.Length-1);Draw();});
        Button(customRecording?L("Stop dictation","结束口述"):L("Dictate","语音输入"),265,-176,402,64,()=>{if(customRecording)StopMic(true);else StartMic(true);},true);
        Label(surface,error,0,-236,975,45,24,accent,false,true);
        Button(L("Cancel","取消"),-247,-303,438,76,()=>{exam=0;Home();});
        Button(L("Use topic","使用题目"),247,-303,438,76,()=>{if(!string.IsNullOrWhiteSpace(custom))Home();},true);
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
