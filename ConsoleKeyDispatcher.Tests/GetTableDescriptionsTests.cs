namespace ConsoleKeyUtils.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class GetTableDescriptionsTests
{
    private static readonly string Escape = ((char)0x1B).ToString();
    private static readonly string BrightBlue = Escape + "[94m";
    private static readonly string Reset = Escape + "[0m";

    [TestInitialize]
    public void TestInitialize()
    {
        ConsoleKeyDispatcher.Reset();
    }

    [TestMethod]
    public void GetTableDescriptions_NoHandlers_ReturnsHeaderOnly()
    {
        var lines = GetLines();

        CollectionAssert.AreEqual(new[] { "KEY  NAME" }, lines);
    }

    [TestMethod]
    public void GetTableDescriptions_SingleHandler_ReturnsHeaderAndRow()
    {
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        var lines = GetLines();

        CollectionAssert.AreEqual(new[] { "KEY  NAME", "A    HandlerA" }, lines);
    }

    [TestMethod]
    public void GetTableDescriptions_MultipleHandlers_AlignsNameColumnToLongestKey()
    {
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");
        ConsoleKeyDispatcher.BindExitHandler(ConsoleKey.Escape);

        var lines = GetLines();

        Assert.AreEqual(3, lines.Length);
        Assert.AreEqual("KEY     NAME", lines[0]);
        CollectionAssert.Contains(lines, "A       HandlerA");
        CollectionAssert.Contains(lines, "Escape  Exit Handler");
    }

    [TestMethod]
    public void GetTableDescriptions_HandlerWithoutName_ShowsDash()
    {
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        var lines = GetLines();

        CollectionAssert.AreEqual(new[] { "KEY  NAME", "A    -" }, lines);
    }

    [TestMethod]
    public void GetTableDescriptions_AsyncHandler_IsIncluded()
    {
        ConsoleKeyDispatcher.BindAsyncHandler(ConsoleKey.B, () => Task.CompletedTask, "AsyncB");

        var lines = GetLines();

        CollectionAssert.Contains(lines, "B    AsyncB");
    }

    [TestMethod]
    public void GetTableDescriptions_NonAsciiName_IsWrittenAsIs()
    {
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "인사하기");

        var lines = GetLines();

        CollectionAssert.Contains(lines, "A    인사하기");
    }

    [TestMethod]
    public void GetTableDescriptions_DoesNotEndWithNewLine()
    {
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        var table = ConsoleKeyDispatcher.GetTableDescriptions();

        Assert.IsFalse(table.EndsWith(Environment.NewLine, StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetTableDescriptions_Default_ContainsNoEscapeSequence()
    {
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        var table = ConsoleKeyDispatcher.GetTableDescriptions();

        Assert.IsFalse(table.Contains(Escape, StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetTableDescriptions_ColorKeys_WrapsOnlyRowKeysInBrightBlue()
    {
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        var lines = GetLines(colorKeys: true);

        Assert.AreEqual("KEY  NAME", lines[0]);
        Assert.AreEqual(BrightBlue + "A" + Reset + "    HandlerA", lines[1]);
    }

    [TestMethod]
    public void GetTableDescriptions_ColorKeys_KeepsSameAlignmentAsPlainTable()
    {
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");
        ConsoleKeyDispatcher.BindExitHandler(ConsoleKey.Escape);
        ConsoleKeyDispatcher.BindHandler(ConsoleKey.F1, () => { });

        var colored = ConsoleKeyDispatcher.GetTableDescriptions(colorKeys: true);

        Assert.AreEqual(
            ConsoleKeyDispatcher.GetTableDescriptions(),
            colored.Replace(BrightBlue, string.Empty, StringComparison.Ordinal).Replace(Reset, string.Empty, StringComparison.Ordinal));
    }

    private static string[] GetLines(bool colorKeys = false)
    {
        return ConsoleKeyDispatcher.GetTableDescriptions(colorKeys).Split(Environment.NewLine);
    }
}
