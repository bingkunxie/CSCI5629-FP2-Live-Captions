using System;
using System.IO;
using FP2.Captions;
using NUnit.Framework;

public class PracticeLinesTests
{
    string folder;
    PracticeLines lines;
    readonly PracticeLine first = new PracticeLine("Can we meet on Tuesday?", "周二可以见面吗？");
    [SetUp] public void Open()
    {
        folder = Path.Combine(Environment.CurrentDirectory, "practice-test-" + Guid.NewGuid().ToString("N"));
        lines = new PracticeLines(folder);
    }

    [TearDown] public void Close()
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    [Test] public void ExplicitSavesSurviveReloadNewestFirstWithoutDuplicates()
    {
        Assert.IsFalse(Directory.Exists(folder));
        lines.Save(first);
        lines.Save(new PracticeLine(" Can we meet on Tuesday? ", "周二可以见面吗？"));
        lines.Save(new PracticeLine("Our next step is testing.", "下一步是测试。"));
        lines = new PracticeLines(folder);
        Assert.AreEqual(2, lines.Count);
        Assert.AreEqual("下一步是测试。", lines[0].InLanguage(true));
        Assert.AreEqual(first.English, lines[1].InLanguage(false));
        lines.RemoveAt(1);
        Assert.IsFalse(new PracticeLines(folder).Contains(first));
        Assert.AreEqual(1, Directory.GetFiles(folder).Length);
        lines.RemoveAt(0);
        Assert.AreEqual(0,new PracticeLines(folder).Count);
    }

    [Test] public void NeverSaveDraftsOrSilentlyClip()
    {
        Assert.Throws<ArgumentException>(()=>lines.Save(new PracticeLine("Speech"," ")));
        Assert.Throws<ArgumentException>(()=>lines.Save(new PracticeLine(null,"文字")));
        Assert.Throws<ArgumentException>(()=>lines.Save(new PracticeLine(new string('a',1025),"文字")));
        Assert.IsFalse(Directory.Exists(folder));
    }

    [Test] public void InvalidFileIsPreserved()
    {
        lines.Save(first);
        string path = Directory.GetFiles(folder)[0];
        File.WriteAllBytes(path, new byte[] { 12, 1, 2 });
        Assert.Throws<EndOfStreamException>(()=>new PracticeLines(folder));
        Assert.AreEqual(3, new FileInfo(path).Length);
    }

    [Test] public void FailedWritesCannotReportChanges()
    {
        lines.Save(first);
        string temp = Directory.GetFiles(folder)[0]+".tmp";
        Directory.CreateDirectory(temp);
        Assert.Catch<Exception>(()=>lines.RemoveAt(0));
        Assert.Catch<Exception>(()=>lines.Save(new PracticeLine("Another line.", "另一句。")));
        Assert.AreEqual(1,lines.Count);
        Assert.IsTrue(lines.Contains(first));
        Assert.IsTrue(new PracticeLines(folder).Contains(first));
    }

    [Test] public void FullCollectionNeverEvictsAnOlderLine()
    {
        lines.Save(first);
        for (int i=1;i<PracticeLines.Limit;i++) lines.Save(new PracticeLine("Line "+i,"句子 "+i));
        Assert.Throws<InvalidOperationException>(()=>lines.Save(new PracticeLine("Too many","超出上限")));
        Assert.IsTrue(new PracticeLines(folder).Contains(first));
        lines.Save(first);
        Assert.AreEqual(PracticeLines.Limit,lines.Count);
    }
}
