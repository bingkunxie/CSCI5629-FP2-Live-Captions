using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

public class SpeakFeedbackTests
{
    const string Answer = "我喜欢跑步，因为可以放松。";
    const string Review = "{\"quote\":\"我喜欢跑步\",\"strength\":\"You clearly stated a preference.\"," +
        "\"tip\":\"Add one detail about the setting.\",\"drill\":\"Describe your last run.\"," +
        "\"rewrite\":\"我喜欢跑步，因为跑步让我放松。\"}";

    static object Interview(bool mandarin = true, bool chineseUI = false)
    {
        var type = Type.GetType("SpeakInterview, Assembly-CSharp", true);
        return Activator.CreateInstance(type, mandarin, mandarin ? "HSKK" : "IELTS",
            "Intermediate", "Supportive", false, chineseUI);
    }

    static object Call(object interview, string name, params object[] args) =>
        interview.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
            .Invoke(interview, args);

    [Test] public void CoachingAndPracticeUseIndependentLanguages()
    {
        var interview = Interview();
        Call(interview, "Remember", Answer);
        string result = (string)Call(interview, "ParseFeedback", Review);
        StringAssert.Contains("Describe your last run.", result);
        StringAssert.Contains("我喜欢跑步，因为跑步让我放松。", result);
        Call(interview, "SetUI", true);
        Assert.IsNull(Call(interview, "ParseFeedback", Review));
        Assert.AreNotEqual(Call(interview, "FeedbackPrompt", false), Call(interview, "FeedbackPrompt", true));
    }

    [TestCase("我喜欢跑步", "我喜欢游泳")]
    [TestCase("Describe your last run.", "用英语描述上次跑步的经历。")]
    [TestCase("Describe your last run.", "")]
    [TestCase("我喜欢跑步，因为跑步让我放松。", "Running helps me relax.")]
    public void RejectsInventedQuoteOrUnusableCoaching(string field, string replacement)
    {
        var interview = Interview();
        Call(interview, "Remember", Answer);
        Assert.IsNull(Call(interview, "ParseFeedback", Review.Replace(field, replacement)));
    }

    [Test] public void LocalDrillBuildsOnLatestAnswerWithoutClaimingAnAiReview()
    {
        var interview = Interview();
        Call(interview, "Remember", Answer);
        string result = (string)Call(interview, "LocalPractice");
        StringAssert.StartsWith("Local practice", result);
        StringAssert.Contains(Answer, result);
        StringAssert.Contains("比如", result);
        Call(interview, "Remember", "比如昨天晚上。");
        StringAssert.Contains("why this example matters", (string)Call(interview, "LocalPractice"));

        interview = Interview(false, true);
        Call(interview, "Remember", "I like running because it helps me relax.");
        result = (string)Call(interview, "LocalPractice");
        StringAssert.StartsWith("本地练习", result);
        StringAssert.Contains("For example", result);
    }

    [Test] public void EmptyAndCancelledReviewsDoNotStartRequests()
    {
        var interview = Interview();
        var empty = (Task<string>)Call(interview, "Feedback", CancellationToken.None);
        Assert.IsTrue(empty.IsCompleted);
        StringAssert.Contains("No answers", empty.Result);
        Call(interview, "Remember", Answer);
        var cancelled = (Task<string>)Call(interview, "Feedback", new CancellationToken(true));
        Assert.IsTrue(cancelled.IsCanceled);
    }
}
