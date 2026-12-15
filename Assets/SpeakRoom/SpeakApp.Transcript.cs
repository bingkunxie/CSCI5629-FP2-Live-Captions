using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public sealed partial class SpeakApp
{
    // Keep all spoken turns, independently of the shorter model context. The board only
    // creates text meshes for visible turns, even late in a ten-minute session.
    sealed class Entry
    {
        public bool learner;
        public string original, translation;
        public float start, primaryHeight, secondaryHeight, end;
    }
    sealed class LineView
    {
        public RectTransform row;
        public TMP_Text who, primary, secondary;
        public Image divider;
        public Entry entry;
        public float lastHeight;
    }
    readonly List<Entry> transcript=new();
    readonly List<LineView> visibleRows=new();
    RectTransform viewport, thumb;
    TMP_Text measure, followLabel, scrollHelp;
    const float ViewHeight=646, TextWidth=1044, OriginalSize=39, TranslationSize=30;
    const float BoardY=363;
    float boardOffset, boardLimit, scrollGoal, dragStart, dragAt, thumbHeight;
    bool following=true, dragging, dragRail, lastHand, boardZh, boardOptical;
    int boardMode=-1;
    bool bilingual=>captions!=1;

    void ResetTranscript()
    {
        transcript.Clear();
        boardOffset=boardLimit=scrollGoal=0;
        following=true;dragging=false;boardMode=-1;
        visibleRows.Clear();
    }
    void AddLine(bool learner,string original,string translation)
    {
        PrepareGlyphs(original,translation,"");
        AppendLine(learner,original,translation,false);
    }
    void PrepareGlyphs(string original,string translation,string answerText)
    {
        if(!Application.isPlaying || !font || hidden || (board==null && view!=View.Live) ||
           font.atlasPopulationMode==AtlasPopulationMode.Static)return;
        // TMP otherwise rasterizes each unseen glyph during layout. Restrict the
        // batch to visible strings and leave missing glyph fallback to TMP.
        var text=bilingual?string.Concat(original,translation,answerText):original;
        if(string.IsNullOrEmpty(text))return;
        foreach(char c in text)
            if(!char.IsSurrogate(c) && !font.HasCharacter(c))
            {
                font.TryAddCharacters(text);
                break;
            }
    }
    void AppendLine(bool learner,string original,string translation,bool relayoutPrevious)
    {
        if(string.IsNullOrWhiteSpace(original))return;
        var entry=new Entry{learner=learner,original=original.Trim(),translation=translation?.Trim()??""};
        transcript.Add(entry);
        if(board!=null) LayoutTranscript(transcript.Count-(relayoutPrevious?2:1));
    }
    bool TranslateLastAnswer(string translation)
    {
        if(transcript.Count==0||string.IsNullOrWhiteSpace(translation))return false;
        var row=transcript[^1];
        if(!row.learner || row.translation==translation.Trim())return false;
        row.translation=translation.Trim();
        return true;
    }
    void EnsureBoard()
    {
        if(board!=null && boardZh==zh && boardMode==captions)return;
        bool restore=board!=null;
        Clear(ref board);visibleRows.Clear();dragging=false;
        boardZh=zh;boardMode=captions;
        board=CanvasAt("Interview transcript",new Vector3(1.34f,1.365f,1.79f),new Vector3(0,37,0),1200,868,.00129f);
        Block(board,0,0,1200,868,Hex("353B37"));
        Block(board,0,0,1182,850,Hex("C5AC87"));
        Block(board,0,0,1168,836,paper);
        Block(board,0,361,1168,114,Hex("E5EFE9"));
        Label(board,L("Transcript","会话记录"),-238,362,594,74,40,ink,true);
        followLabel=Label(board,"",349,362,366,68,27,accent,true);
        followLabel.alignment=TextAlignmentOptions.Right;
        viewport=Rect(board,-8,-26,1080,ViewHeight,"Continuous transcript");
        viewport.gameObject.AddComponent<RectMask2D>();
        var rail=Block(board,551,-26,7,ViewHeight,Hex("D6DFD8"));
        thumb=Block(rail.transform,0,0,10,88,accent).rectTransform;
        measure=Label(board,"",0,0,TextWidth,1,OriginalSize,ink);
        measure.gameObject.SetActive(false);
        measure.enableAutoSizing=false;
        measure.overflowMode=TextOverflowModes.Overflow;
        scrollHelp=Label(board,"",0,-387,1090,48,24,accent,false,true);
        boardOptical=handsOnly;
        HelpText();
        // Allow a small margin between the last baseline and frame.
        LayoutTranscript(0);
        if(!restore && following)boardOffset=scrollGoal=boardLimit;
        RenderTranscript();
    }

    void HelpText()
    {
        scrollHelp.text=boardOptical?L("Pinch and drag to scroll","捏合并拖动以滚动"):L("Scroll with either thumbstick","上下推动任一摇杆滚动");
    }
    float Measure(string text,float size)
    {
        measure.fontSize=size;
        return Mathf.Ceil(measure.GetPreferredValues(text,TextWidth,Mathf.Infinity).y)+6;
    }
    void LayoutTranscript(int from)
    {
        float y=from==0?16:transcript[from-1].end;
        for(int i=from;i<transcript.Count;i++)
        {
            var row=transcript[i];
            row.start=y;
            row.primaryHeight=Measure(row.original,OriginalSize);
            row.secondaryHeight=bilingual && row.translation.Length>0?Measure(row.translation,TranslationSize):0;
            y+=50+row.primaryHeight+(row.secondaryHeight>0?3+row.secondaryHeight:0)+39;
            row.end=y;
        }
        boardLimit=Mathf.Max(0,y-ViewHeight+33);
        if(boardLimit==0)following=true;
        thumbHeight=Mathf.Max(58,ViewHeight*ViewHeight/(ViewHeight+boardLimit));
        thumb.sizeDelta=new Vector2(10,thumbHeight);
        thumb.parent.gameObject.SetActive(boardLimit>0);
        boardOffset=Mathf.Clamp(boardOffset,0,boardLimit);
        scrollGoal=following?boardLimit:Mathf.Clamp(scrollGoal,0,boardLimit);
        RenderTranscript();
    }
    LineView Row(int i)
    {
        if(i<visibleRows.Count)return visibleRows[i];
        var row=Rect(viewport,0,0,TextWidth,1,"Spoken turn");
        var line=new LineView{row=row,
            who=Label(row,"",0,0,TextWidth,43,26,accent,true),
            primary=Label(row,"",0,0,TextWidth,1,OriginalSize,ink),
            secondary=Label(row,"",0,0,TextWidth,1,TranslationSize,Hex("476660")),
            divider=Block(row,0,0,TextWidth,2,Hex("D7DED8"))};
        foreach(var label in new[]{line.primary,line.secondary})
        {
            label.enableAutoSizing=false;
            label.alignment=TextAlignmentOptions.TopLeft;
            label.overflowMode=TextOverflowModes.Overflow;
        }
        visibleRows.Add(line);return line;
    }
    void RenderTranscript()
    {
        if(board==null)return;
        int n=0;
        foreach(var e in transcript)
        {
            if(e.end<=boardOffset)continue;
            if(e.start>=boardOffset+ViewHeight)break;
            var cell=Row(n++);
            cell.row.gameObject.SetActive(true);
            cell.row.anchoredPosition=new Vector2(0,ViewHeight*.5f+boardOffset-e.start);
            if(cell.entry==e && cell.lastHeight==e.end && (!bilingual || cell.secondary.text==e.translation))continue;
            cell.entry=e;cell.lastHeight=e.end;
            cell.who.text=e.learner?L("YOU","你"):L("EXAMINER","考官");
            cell.who.color=e.learner?Hex("965329"):accent;
            cell.who.rectTransform.anchoredPosition=new Vector2(0,-23);
            void Place(TMP_Text label,string value,float start,float height)
            {
                label.gameObject.SetActive(height>0);
                label.text=height>0?value:"";
                label.rectTransform.sizeDelta=new Vector2(TextWidth,height);
                label.rectTransform.anchoredPosition=new Vector2(0,-start-height*.5f);
            }
            Place(cell.primary,e.original,50,e.primaryHeight);
            Place(cell.secondary,e.translation,53+e.primaryHeight,e.secondaryHeight);
            cell.divider.rectTransform.anchoredPosition=new Vector2(0,e.start-e.end+16);
        }
        for(int i=n;i<visibleRows.Count;i++)visibleRows[i].row.gameObject.SetActive(false);
        float pos=boardLimit>0?boardOffset/boardLimit:0;
        thumb.anchoredPosition=new Vector2(0,(.5f-pos)*(ViewHeight-thumbHeight));
        followLabel.text=following?L("Following live","自动跟随"):L("Back to latest","回到最新");
        followLabel.color=following?accent:Hex("955026");
    }

    float ScrollInput()
    {
        float a=scrollRight.ReadValue<Vector2>().y,b=scrollLeft.ReadValue<Vector2>().y;
#if UNITY_EDITOR
        if(Mouse.current!=null && Mouse.current.scroll.ReadValue().y!=0)
            return Mathf.Sign(Mouse.current.scroll.ReadValue().y);
#endif
        return Mathf.Abs(a)>Mathf.Abs(b)?a:b;
    }
    void ManualOffset(float value)
    {
        boardOffset=Mathf.Clamp(value,0,boardLimit);
        following=boardOffset>=boardLimit-2;
        scrollGoal=following?boardLimit:boardOffset;
        RenderTranscript();
    }
    void ScrollBoard(float input,float dt)
    {
        if(board==null)return;
        if(handsOnly!=boardOptical){boardOptical=handsOnly;HelpText();}
        if(dragging)return;
        if(Mathf.Abs(input)>.16f)
        {
            float strength=Mathf.InverseLerp(.16f,1,Mathf.Abs(input));
            ManualOffset(boardOffset-Mathf.Sign(input)*Mathf.Lerp(110,760,strength*strength)*dt);
        }
        else if(following && boardOffset!=scrollGoal)
        {
            float delta=scrollGoal-boardOffset;
            boardOffset=dt>.5f||delta<.4f?scrollGoal:Mathf.Lerp(boardOffset,scrollGoal,1-Mathf.Exp(-8*dt));
            RenderTranscript();
        }
    }
    void BoardDrag(Ray ray,bool down,ref bool over,ref float nearest)
    {
        if(!down || board==null){dragging=false;return;}
        if(!new Plane(board.forward,board.position).Raycast(ray,out float d)||d>4)return;
        var p=board.InverseTransformPoint(ray.GetPoint(d));
        if(!pressed && board.rect.Contains(p) && d<=nearest+.005f)
        {
            if(p.y>BoardY-59 && p.x>0){following=true;scrollGoal=boardLimit;RenderTranscript();return;}
            if(p.y>300 || boardLimit<=0)return;
            dragRail=p.x>506;
            dragStart=p.y;dragAt=boardOffset;dragging=true;
        }
        if(!dragging)return;
        nearest=d;over=true;
        float scale=dragRail?-boardLimit/Mathf.Max(1,ViewHeight-thumbHeight):1;
        ManualOffset(dragAt+(p.y-dragStart)*scale);
    }
}
