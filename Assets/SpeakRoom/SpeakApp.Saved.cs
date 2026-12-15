using System;
using FP2.Captions;
using TMPro;
using UnityEngine;

public sealed partial class SpeakApp
{
    PracticeLines saved;
    int lineIndex, linePage;
    bool confirmRemove;
    string rehearsal = "";
    float saveNoticeUntil;
    string saveNotice = "";
    Target saveAction;
    TMP_Text savedMark;

    void LoadLines()
    {
        try { saved = new PracticeLines(QuestLiveCaptions.ConfigurationDirectory); }
        catch (Exception e)
        {
            // Never overwrite an unreadable file with an empty list.
            saved = null;
            Debug.LogWarning("[SpeakRoom] Cannot read saved lines: " + e.GetType().Name);
        }
    }

    PracticeLine DisplayedLine => chatMandarin
        ? new PracticeLine(lastTranslation, lastSource)
        : new PracticeLine(lastSource, lastTranslation);

    // Only update this control on a panel rebuild, a different caption or a save.
    void RefreshSaveAction()
    {
        var line = DisplayedLine;
        bool visible = cameraReady && !cameraFailed && line.Complete;
        if (visible && saveAction == null)
        {
            saveAction = Button(L("Save for AI","收藏练习"),422,162,246,62,SaveDisplayed,false,27);
            savedMark = Label(surface,L("Saved","已收藏"),422,162,246,62,28,mint,true,true);
        }
        if (saveAction == null) return;
        bool stored = visible && saved != null && saved.Contains(line);
        saveAction.image.gameObject.SetActive(visible && !stored);
        savedMark.gameObject.SetActive(stored);
        chatStatus.rectTransform.anchoredPosition = new Vector2(visible ? -128 : 0,158);
        chatStatus.rectTransform.sizeDelta = new Vector2(visible ? 818 : 1080,58);
    }

    void SaveDisplayed()
    {
        // The controller click belongs to the pair already on screen, even if a new result just arrived.
        var line = DisplayedLine;
        if (!line.Complete) return;
        if (saved == null) LoadLines();
        if (!line.Fits) saveNotice = L("Line too long to save.","这句太长，无法收藏。");
        else if (saved != null && saved.Count >= PracticeLines.Limit && !saved.Contains(line))
            saveNotice = L("Full. Remove a line in AI practice.","收藏已满，请在 AI 练习中移除一条。");
        else
        {
            try
            {
                if (saved == null) throw new InvalidOperationException();
                saved.Save(line);
                saveNotice = L("Saved on this headset for AI practice.","已收藏到本机，可在 AI 练习中使用。");
            }
            catch (Exception)
            {
                saveNotice = L("Not saved. Check headset storage.","未能收藏，请检查头显存储。");
            }
        }
        saveNoticeUntil = Now + 2.5f;
        RefreshSaveAction();
    }

    void BrowseLine(int index)
    {
        lineIndex = (index + saved.Count) % saved.Count;
        linePage = 0;
        confirmRemove = false;
        error = "";
        view = View.Saved;
        Draw();
    }

    void RemoveLine()
    {
        if (!confirmRemove) { confirmRemove = true; Draw(); return; }
        confirmRemove = false;
        try { saved.RemoveAt(lineIndex); }
        catch (Exception)
        {
            error = L("Could not remove this line. Try again.","移除失败，请重试。");
            Draw();
            return;
        }
        if (saved.Count == 0) Home();
        else BrowseLine(Math.Min(lineIndex,saved.Count-1));
    }

    void PrepareLine()
    {
        rehearsal = saved[lineIndex].InLanguage(mandarin);
        Prepare();
    }

    void SavedPanel()
    {
        var line = saved[lineIndex];
        Header(L("Saved lines","收藏句子") + "   " + (lineIndex+1) + " / " + saved.Count);
        if (saved.Count > 1)
        {
            Button(L("Previous","上一句"),-397,189,198,68,()=>BrowseLine(lineIndex-1),false,26);
            Button(L("Next","下一句"),397,189,198,68,()=>BrowseLine(lineIndex+1),false,26);
        }
        var text = Label(surface,line.InLanguage(mandarin)+"\n"+line.InLanguage(!mandarin),0,42,942,182,32,ink,false,true);
        text.enableAutoSizing = false;
        text.overflowMode = TextOverflowModes.Page;
        text.ForceMeshUpdate();
        int pages = Math.Max(1,text.textInfo.pageCount);
        linePage = Mathf.Clamp(linePage,0,pages-1);
        text.pageToDisplay = linePage+1;
        if (pages > 1)
            Button(L("More","下页")+"  "+(linePage+1)+" / "+pages,0,-88,316,56,()=>{linePage=(linePage+1)%pages;Draw();},false,25);
        string notice = mandarin
            ? L("AI will use only the Mandarin line to start a role-play.","仅将这句中文发给 AI，模拟当时的对话。")
            : L("AI will use only the English line to start a role-play.","仅将这句英文发给 AI，模拟当时的对话。");
        if (confirmRemove)
        {
            Label(surface,L("Remove this pair from this headset?","从此头显移除这条双语收藏？"),0,-180,962,82,30,ink,true,true);
            Button(L("Cancel","取消"),-234,-287,432,82,()=>BrowseLine(lineIndex),true);
            Button(L("Remove","移除"),234,-287,432,82,RemoveLine);
            return;
        }
        Label(surface,error.Length>0?error:notice,0,-180,962,94,28,accent,false,true);
        Button(L("Back","返回"),-396,-287,196,82,Home);
        Button(L("Remove","移除"),-162,-287,226,82,RemoveLine);
        Button(mandarin?L("Practice in Mandarin","练习普通话"):L("Practice in English","练习英语"),
            233,-287,520,82,PrepareLine,true,32);
    }
}
