namespace ConsoleKeyDispatcher.Tests;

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
        KeyDispatcher.Reset();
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
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        var lines = GetLines();

        CollectionAssert.AreEqual(new[] { "KEY  NAME", "A    HandlerA" }, lines);
    }

    [TestMethod]
    public void GetTableDescriptions_MultipleHandlers_AlignsNameColumnToLongestKey()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");
        KeyDispatcher.BindExitHandler(ConsoleKey.Escape);

        var lines = GetLines();

        Assert.AreEqual(3, lines.Length);
        Assert.AreEqual("KEY     NAME", lines[0]);
        CollectionAssert.Contains(lines, "A       HandlerA");
        CollectionAssert.Contains(lines, "Escape  Exit Handler");
    }

    [TestMethod]
    public void GetTableDescriptions_HandlerWithoutName_ShowsDash()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        var lines = GetLines();

        CollectionAssert.AreEqual(new[] { "KEY  NAME", "A    -" }, lines);
    }

    [TestMethod]
    public void GetTableDescriptions_AsyncHandler_IsIncluded()
    {
        KeyDispatcher.BindAsyncHandler(ConsoleKey.B, () => Task.CompletedTask, "AsyncB");

        var lines = GetLines();

        CollectionAssert.Contains(lines, "B    AsyncB");
    }

    [TestMethod]
    public void GetTableDescriptions_NonAsciiName_IsWrittenAsIs()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "인사하기");

        var lines = GetLines();

        CollectionAssert.Contains(lines, "A    인사하기");
    }

    [TestMethod]
    public void GetTableDescriptions_DoesNotEndWithNewLine()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        var table = KeyDispatcher.GetTableDescriptions();

        Assert.IsFalse(table.EndsWith(Environment.NewLine, StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetTableDescriptions_Default_ContainsNoEscapeSequence()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        var table = KeyDispatcher.GetTableDescriptions();

        Assert.IsFalse(table.Contains(Escape, StringComparison.Ordinal));
    }

    [TestMethod]
    public void GetTableDescriptions_ColorKeys_WrapsOnlyRowKeysInBrightBlue()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        var lines = GetLines(colorKeys: true);

        Assert.AreEqual("KEY  NAME", lines[0]);
        Assert.AreEqual(BrightBlue + "A" + Reset + "    HandlerA", lines[1]);
    }

    [TestMethod]
    public void GetTableDescriptions_ColorKeys_KeepsSameAlignmentAsPlainTable()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");
        KeyDispatcher.BindExitHandler(ConsoleKey.Escape);
        KeyDispatcher.BindHandler(ConsoleKey.F1, () => { });

        var colored = KeyDispatcher.GetTableDescriptions(colorKeys: true);

        Assert.AreEqual(
            KeyDispatcher.GetTableDescriptions(),
            colored.Replace(BrightBlue, string.Empty, StringComparison.Ordinal).Replace(Reset, string.Empty, StringComparison.Ordinal));
    }

    private static string[] GetLines(bool colorKeys = false)
    {
        return KeyDispatcher.GetTableDescriptions(colorKeys).Split(Environment.NewLine);
    }
}
