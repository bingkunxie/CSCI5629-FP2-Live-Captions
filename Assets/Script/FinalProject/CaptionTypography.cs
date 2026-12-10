using UnityEngine;
using FP2.Captions;

// Presentation only: participant text remains unchanged in drafts, records and exports.
public sealed partial class QuestLiveCaptions
{
    private static string LiteralReadingText(string text)=>(text??"").Replace("<","<noparse><</noparse>");
    private string ReadingText(string source,string translation)
    {
        string Label(string value)=>"<size=70%><color=#A8CEC7>"+value+"</color></size>\n";
        return Label(W("ORIGINAL","原文"))+LiteralReadingText(source)+
            (translation==null?"":"\n\n"+Label(W("TRANSLATION","译文"))+LiteralReadingText(translation));
    }
    private void ApplyCaptionTypography()
    {
        float scale=new[]{1f,1.12f,1.25f}[experience.textSize];
        bool checking=session!=null && session.HasRecoverableDraft;
        captionText.fontSize=(checking?32:40)*scale;captionText.lineSpacing=5;
        captionText.rectTransform.anchoredPosition=new Vector2(0,-64);
        captionText.rectTransform.sizeDelta=new Vector2(900,330);
        languageLabel.fontSize=21;
        statusText.fontSize=21;statusText.rectTransform.anchoredPosition=new Vector2(0,-408);statusText.rectTransform.sizeDelta=new Vector2(900,64);
        modeText.fontSize=19;modeText.rectTransform.anchoredPosition=new Vector2(0,-477);modeText.rectTransform.sizeDelta=new Vector2(900,34);
        hintText.fontSize=20;hintText.rectTransform.anchoredPosition=new Vector2(0,-520);hintText.rectTransform.sizeDelta=new Vector2(900,64);
    }
}
