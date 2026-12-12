using System;
using System.IO;
using System.Text;
using FP2.Captions;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class QuestLiveCaptions
{
    private bool noiseReduction = true, reviewEveryTurn = true, notebookEnabled = true;
    private bool toolsOpen, historyOpen, clearArmed;
    private int toolsIndex, historyIndex, englishVoice, mandarinVoice;
    private string speaker = "A", notebookMessage = "", audioQuality = "";
    private ConversationNotebook notebook;
    private InputAction toolsAction;
    private int CurrentVoicePreset => TargetLanguageCode == "zh" ? mandarinVoice : englishVoice;

    private void InitializeTools()
    {
        try
        {
            notebook = new ConversationNotebook(Path.Combine(ConfigurationDirectory, "conversation-notebook.dat"));
            if (notebook.RecoveredFromBackup) notebookMessage = "Recovered backup";
        }
        catch (Exception) { notebookEnabled = false; notebookMessage = "Notebook unavailable; existing file retained"; }
        toolsAction = new InputAction("Caption tools", InputActionType.Button,
            "<XRController>{RightHand}/gripPressed", interactions: "Press(behavior=0)");
        toolsAction.AddBinding("<Keyboard>/f1");
        toolsAction.performed += _ => ToggleTools();
        toolsAction.Enable();
        // Status now includes localized Mandarin peer messages; reuse the dynamic CJK font.
        statusText.font = captionText.font;
        hintText.font = modeText.font = languageLabel.font = captionText.font;
        panel.sizeDelta = new Vector2(1000, 600);
        captionText.rectTransform.sizeDelta = new Vector2(900, 260);
        captionText.fontSize=34;captionText.lineSpacing=12;
        languageLabel.rectTransform.sizeDelta=new Vector2(900,40);
        languageLabel.fontSize=23;
        statusText.fontSize=23;modeText.fontSize=20;hintText.fontSize=21;
        statusText.rectTransform.anchoredPosition = new Vector2(0, -350);
        statusText.rectTransform.sizeDelta = new Vector2(900, 70);
        modeText.rectTransform.anchoredPosition = new Vector2(0, -428);
        modeText.rectTransform.sizeDelta = new Vector2(900, 48);
        hintText.rectTransform.anchoredPosition = new Vector2(0, -498);
        hintText.rectTransform.sizeDelta = new Vector2(900, 84);
    }

    private void ApplyVoicePreset()
    {
        if (gateway != null) gateway.VoicePreset = CurrentVoicePreset;
    }

    public void ToggleTools()
    {
        if(workflow!=null)
        {
            if(ReadinessOpen){CloseReadiness();return;}
            if(correctionChoicesOpen){CloseCorrectionChoices();return;}
            if(meetingUI.EditorVisible){meetingUI.CloseEditor();ShowWorkflowHome();return;}
            if(meetingUI.WorkflowVisible && !toolsOpen && !historyOpen && workflow.phase=="live")ReturnToCaptions();else ShowWorkflowHome();return;
        }
        if(session!=null && (session.HasRecoverableDraft || session.State==CaptionState.Transcribing || session.State==CaptionState.Translating || session.State==CaptionState.Listening))
        { statusText.text=L("Confirm or discard the current turn before opening tools."); return; }
        bool open = !toolsOpen && !historyOpen;
        CancelCurrentTurn(); toolsOpen = open; historyOpen = false; clearArmed = false;
        if (open) DrawTools();
        else { captionText.text = !string.IsNullOrEmpty(latestCaption)?latestCaption:session?.Caption ?? L("Ready"); captionText.pageToDisplay = 1; RefreshView(); }
    }

    // Existing mapped buttons become menu navigation only while the tools view is visible.
    private bool HandleToolsInput(string command)
    {
        if (!toolsOpen && !historyOpen) return false;
        if (command == "close") { ToggleTools(); return true; }
        if (historyOpen)
        {
            int count = VisibleHistory().Count;
            if (command == "apply") {if(historyMeetingId!=null && workflow!=null){historyOpen=false;ExportCurrentMeeting();return true;}ExportNotebook();}
            else if (count > 0)
            {
                captionText.ForceMeshUpdate();
                if (command == "next" && captionText.pageToDisplay < captionText.textInfo.pageCount)
                { captionText.pageToDisplay++; return true; }
                historyIndex = (historyIndex + (command == "next" ? 1 : -1) + count) % count;
            }
            DrawHistory(); return true;
        }
        if (command == "apply") ActivateTool();
        else { int count=workflow==null?9:7;toolsIndex = (toolsIndex + (command == "next" ? 1 : count-1)) % count; clearArmed = false; }
        if (toolsOpen) DrawTools();
        return true;
    }

    private void DrawTools()
    {
        if(workflow!=null){DrawMeetingPreferences();return;}
        string[] rows = {
            L("Noise reduction  ") + (noiseReduction ? L("ON") : L("OFF")),
            L("Review every turn  ") + (reviewEveryTurn ? L("ON") : L("OFF")),
            L("Voice accent  ") + L(VoicePresets.Name(TargetLanguageCode, CurrentVoicePreset)),
            L("Active speaker  ") + speaker + (pairRequired ? L(" (paired device)") : L(" (manual label)")),
            L("Save confirmed turns  ") + (notebookEnabled ? L("ON") : L("OFF")),
            L("Read notebook  (") + (notebook?.Entries.Count ?? 0) + L(" turns)"),
            L("Export notebook"),
            clearArmed ? L("Press B again to clear saved turns") : L("Clear notebook"),
            L("Close tools")
        };
        // Show three options at a time to preserve readable text size in the headset.
        var text = new StringBuilder(L("TOOLS\n"));
        int first = toolsIndex / 3 * 3;
        for (int i = first; i < Math.Min(first + 3, rows.Length); i++)
            text.Append(i == toolsIndex ? "> " : "  ").Append(rows[i]).Append('\n');
        captionText.text = text.ToString(); captionText.pageToDisplay = 1;
        statusText.text = L("Tools ") + (toolsIndex + 1) + L("/9. One speaker per recording.");
        hintText.text = L("X: previous option   |   A: next option   |   B: select\nY or RIGHT grip: close tools");
        RefreshModes();
    }

    private void ActivateTool()
    {
        if(workflow!=null){ActivateMeetingPreference();return;}
        switch (toolsIndex)
        {
            case 0: noiseReduction = !noiseReduction; break;
            case 1: reviewEveryTurn = !reviewEveryTurn; break;
            case 2:
                voice?.Cancel();
                if (TargetLanguageCode == "zh") mandarinVoice = (mandarinVoice + 1) % VoicePresets.Count("zh");
                else englishVoice = (englishVoice + 1) % VoicePresets.Count("en");
                ApplyVoicePreset(); break;
            case 3:
                if (!pairRequired) speaker = speaker == "A" ? "B" : "A";
                break;
            case 4:
                if (notebook != null) notebookEnabled = !notebookEnabled;
                break;
            case 5:
                toolsOpen = false; historyOpen = true;
                historyIndex = Math.Max(0, (notebook?.Entries.Count ?? 0) - 1);
                DrawHistory(); break;
            case 6: ExportNotebook(); break;
            case 7:
                if (!clearArmed) { clearArmed = true; return; }
                try { notebook?.Clear(); notebookMessage = "Notebook cleared"; }
                catch (Exception) { notebookMessage = "Clear incomplete; check notebook"; }
                clearArmed = false; break;
            case 8: ToggleTools(); break;
        }
    }

    private void SaveAcceptedTurn()
    {
        if (!notebookEnabled || notebook == null) return;
        try
        {
            notebook.Add(new ConversationEntry {
                Id = session.TurnId, MeetingId=recordMeetingId, OriginalSource=session.PublishedOriginalTranscript,
                Confirmation=session.WasReviewed?"Sender confirmed":"Automatic", UtcTime = DateTime.UtcNow.ToString("O"),
                Speaker = speaker, Direction = direction.ToString(),
                Source = session.Transcript, Translation = session.Caption,
                Reviewed = session.WasReviewed, ProcessingSeconds = session.ProcessingSeconds
            });
            notebookMessage = "";
        }
        catch (Exception) { notebookMessage = "Save failed; caption available"; }
    }

    private void DrawHistory()
    {
        if(workflow!=null){DrawMeetingHistory();return;}
        var visible=VisibleHistory();
        if (visible.Count == 0) captionText.text = L("Your notebook is empty.");
        else
        {
            historyIndex=Math.Max(0,Math.Min(historyIndex,visible.Count-1));
            var e = visible[historyIndex];
            captionText.text = L("Speaker ") + e.Speaker + "  " + (e.UtcTime??"").Substring(0,Math.Min(16,(e.UtcTime??"").Length)) + "\n" + e.Source + "\n\n" + e.Translation;
        }
        captionText.pageToDisplay = 1;
        statusText.text = L("Notebook ") + (visible.Count == 0 ? 0 : historyIndex + 1) +
            "/" + visible.Count + "   |   " + L(notebookMessage);
        if(workflow!=null){hintText.text=W("X: previous turn | A: next page / turn | B: export | RIGHT grip: meeting home","X：上一条 | A：翻页／下一条 | B：导出 | 右握把：会议首页");return;}
        hintText.text = L("X: previous turn   |   A: next page / turn   |   B: export\nY or RIGHT grip: return to captions");
    }

    private bool ExportNotebook()
    {
        if (notebook == null) { notebookMessage = "Notebook unavailable"; return false; }
        try
        {
            string directory = Path.Combine(ConfigurationDirectory, "NotebookExports");
            Directory.CreateDirectory(directory);
            string name = "Conversation-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".md";
            File.WriteAllText(Path.Combine(directory, name), notebook.ToMarkdown(), new UTF8Encoding(false));
            notebookMessage = "Export saved in app files";
            return true;
        }
        catch (Exception) { notebookMessage = "Export failed; saved turns retained"; return false; }
        finally { RefreshModes(); }
    }
}
