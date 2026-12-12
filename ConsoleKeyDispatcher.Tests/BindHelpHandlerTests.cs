namespace ConsoleKeyDispatcher.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class BindHelpHandlerTests
{
    [TestInitialize]
    public void TestInitialize()
    {
        KeyDispatcher.Reset();
    }

    [TestMethod]
    public void BindHelpHandler_DefaultKey_RegistersOnH()
    {
        KeyDispatcher.BindHelpHandler();

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.H, handlers[0].key);
        Assert.AreEqual("Help Handler", handlers[0].name);
    }

    [TestMethod]
    public void BindHelpHandler_CustomKey_RegistersOnGivenKey()
    {
        KeyDispatcher.BindHelpHandler(ConsoleKey.F1);

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.F1, handlers[0].key);
    }

    [TestMethod]
    public void BindHelpHandler_DuplicateKey_ThrowsArgumentException()
    {
        KeyDispatcher.BindHandler(ConsoleKey.H, () => { });

        Assert.ThrowsExactly<ArgumentException>(() => KeyDispatcher.BindHelpHandler());
    }

    [TestMethod]
    public void BindHelpHandler_IsIncludedInJsonDescriptions()
    {
        KeyDispatcher.BindHelpHandler();

        StringAssert.Contains(KeyDispatcher.GetJsonDescriptions(indented: false), "\"Key\":\"H\",\"Name\":\"Help Handler\"");
    }

    [TestMethod]
    public void BindHelpHandler_AfterRemove_CanBeRegisteredAgain()
    {
        KeyDispatcher.BindHelpHandler();
        KeyDispatcher.RemoveHandler(ConsoleKey.H);

        KeyDispatcher.BindHelpHandler(ConsoleKey.F1);

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.F1, handlers[0].key);
    }

    [TestMethod]
    public void BindHelpHandler_JsonFormat_RegistersHelpHandler()
    {
        KeyDispatcher.BindHelpHandler(ConsoleKey.F1, DescriptionFormat.Json);

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.F1, handlers[0].key);
        Assert.AreEqual("Help Handler", handlers[0].name);
    }

    [TestMethod]
    public void BindHelpHandler_UndefinedFormat_ThrowsArgumentOutOfRangeExceptionAndDoesNotRegister()
    {
        var ex = Assert.ThrowsExactly<ArgumentOutOfRangeException>(
            () => KeyDispatcher.BindHelpHandler(ConsoleKey.H, (DescriptionFormat)99));

        Assert.AreEqual("format", ex.ParamName);
        Assert.IsFalse(KeyDispatcher.HandlerNames.Any());
    }
}
