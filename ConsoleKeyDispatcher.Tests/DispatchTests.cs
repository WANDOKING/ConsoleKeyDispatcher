namespace ConsoleKeyDispatcher.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// 키 하나를 읽어 핸들러를 실행하는 디스패치 API들의 테스트입니다.
/// </summary>
[TestClass]
public class DispatchTests
{
    [TestInitialize]
    public void TestInitialize()
    {
        KeyDispatcher.Reset();
    }

    [TestCleanup]
    public void TestCleanup()
    {
        KeyDispatcher.Reset();
    }

    [TestMethod]
    public void TryDispatch_RegisteredSyncHandler_InvokesHandlerAndReturnsTrue()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        int callCount = 0;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => callCount++);

        bool result = KeyDispatcher.TryDispatch();

        Assert.IsTrue(result);
        Assert.AreEqual(1, callCount);
        Assert.AreEqual(1, input.ReadCount);
    }

    [TestMethod]
    public void TryDispatch_RegisteredAsyncHandler_WaitsForHandlerToComplete()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        bool completed = false;
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, async () =>
        {
            await Task.Delay(10);
            completed = true;
        });

        bool result = KeyDispatcher.TryDispatch();

        Assert.IsTrue(result);
        Assert.IsTrue(completed);
    }

    [TestMethod]
    public async Task TryDispatchAsync_RegisteredAsyncHandler_AwaitsHandler()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        bool completed = false;
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, async () =>
        {
            await Task.Delay(10);
            completed = true;
        });

        bool result = await KeyDispatcher.TryDispatchAsync();

        Assert.IsTrue(result);
        Assert.IsTrue(completed);
    }

    [TestMethod]
    public void TryDispatch_OnlyInvokesHandlerOfPressedKey()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.B);
        var invokedKeys = new List<ConsoleKey>();
        KeyDispatcher.BindHandler(ConsoleKey.A, () => invokedKeys.Add(ConsoleKey.A));
        KeyDispatcher.BindAsyncHandler(ConsoleKey.B, () =>
        {
            invokedKeys.Add(ConsoleKey.B);
            return Task.CompletedTask;
        });
        KeyDispatcher.BindHandler(ConsoleKey.C, () => invokedKeys.Add(ConsoleKey.C));

        KeyDispatcher.TryDispatch();

        CollectionAssert.AreEqual(new[] { ConsoleKey.B }, invokedKeys);
    }

    [TestMethod]
    public void TryDispatch_UnregisteredKey_ReturnsFalseAndRaisesKeyNotRegistered()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.X);
        object? raisedSender = new object();
        KeyNotRegisteredEventArgs? raisedArgs = null;
        KeyDispatcher.KeyNotRegistered += (sender, e) =>
        {
            raisedSender = sender;
            raisedArgs = e;
        };
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        bool result = KeyDispatcher.TryDispatch();

        Assert.IsFalse(result);
        Assert.IsNotNull(raisedArgs);
        Assert.AreEqual(ConsoleKey.X, raisedArgs.Key);
        Assert.IsNull(raisedSender);
    }

    [TestMethod]
    public void TryDispatch_RegisteredKey_DoesNotRaiseKeyNotRegistered()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        bool raised = false;
        KeyDispatcher.KeyNotRegistered += (sender, e) => raised = true;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        KeyDispatcher.TryDispatch();

        Assert.IsFalse(raised);
    }

    [TestMethod]
    public void TryDispatch_SyncHandlerThrows_RaisesHandlerExceptionAndReturnsTrue()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.D);
        var thrown = new InvalidOperationException("Something went wrong.");
        HandlerExceptionEventArgs? raisedArgs = null;
        KeyDispatcher.HandlerException += (sender, e) => raisedArgs = e;
        KeyDispatcher.BindHandler(ConsoleKey.D, () => throw thrown);

        bool result = KeyDispatcher.TryDispatch();

        Assert.IsTrue(result);
        Assert.IsNotNull(raisedArgs);
        Assert.AreEqual(ConsoleKey.D, raisedArgs.Key);
        Assert.AreSame(thrown, raisedArgs.Exception);
    }

    [TestMethod]
    public async Task TryDispatchAsync_AsyncHandlerThrowsAfterAwait_RaisesHandlerException()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.E);
        var thrown = new TimeoutException("Async operation timed out.");
        HandlerExceptionEventArgs? raisedArgs = null;
        KeyDispatcher.HandlerException += (sender, e) => raisedArgs = e;
        KeyDispatcher.BindAsyncHandler(ConsoleKey.E, async () =>
        {
            await Task.Delay(10);
            throw thrown;
        });

        bool result = await KeyDispatcher.TryDispatchAsync();

        Assert.IsTrue(result);
        Assert.IsNotNull(raisedArgs);
        Assert.AreEqual(ConsoleKey.E, raisedArgs.Key);
        Assert.AreSame(thrown, raisedArgs.Exception);
    }

    [TestMethod]
    public void TryDispatch_AsyncHandlerThrows_RaisesOriginalExceptionWithoutAggregateException()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.E);
        Exception? raisedException = null;
        KeyDispatcher.HandlerException += (sender, e) => raisedException = e.Exception;
        KeyDispatcher.BindAsyncHandler(ConsoleKey.E, async () =>
        {
            await Task.Delay(10);
            throw new TimeoutException();
        });

        KeyDispatcher.TryDispatch();

        Assert.IsInstanceOfType<TimeoutException>(raisedException);
    }

    [TestMethod]
    public void TryDispatch_HandlerThrowsWithoutSubscriber_DoesNotThrow()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.D);
        KeyDispatcher.BindHandler(ConsoleKey.D, () => throw new InvalidOperationException());

        bool result = KeyDispatcher.TryDispatch();

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void TryDispatch_HandlerExceptionSubscriberThrows_PropagatesToCaller()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.D);
        KeyDispatcher.HandlerException += (sender, e) => throw new ApplicationException("Subscriber failed.");
        KeyDispatcher.BindHandler(ConsoleKey.D, () => throw new InvalidOperationException());

        Assert.ThrowsExactly<ApplicationException>(() => KeyDispatcher.TryDispatch());
    }

    [TestMethod]
    public void TryDispatch_AfterRemoveHandler_TreatsKeyAsUnregistered()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        bool invoked = false;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => invoked = true);
        KeyDispatcher.RemoveHandler(ConsoleKey.A);

        bool result = KeyDispatcher.TryDispatch();

        Assert.IsFalse(result);
        Assert.IsFalse(invoked);
    }

    [TestMethod]
    public void Dispatch_RegisteredKey_InvokesHandler()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        bool invoked = false;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => invoked = true);

        KeyDispatcher.Dispatch();

        Assert.IsTrue(invoked);
    }

    [TestMethod]
    public void Dispatch_UnregisteredKey_ThrowsInvalidOperationExceptionAfterRaisingEvent()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.X);
        bool raised = false;
        KeyDispatcher.KeyNotRegistered += (sender, e) => raised = true;

        Assert.ThrowsExactly<InvalidOperationException>(() => KeyDispatcher.Dispatch());
        Assert.IsTrue(raised);
    }

    [TestMethod]
    public async Task DispatchAsync_RegisteredKey_InvokesAsyncHandler()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        bool completed = false;
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, async () =>
        {
            await Task.Delay(10);
            completed = true;
        });

        await KeyDispatcher.DispatchAsync();

        Assert.IsTrue(completed);
    }

    [TestMethod]
    public async Task DispatchAsync_UnregisteredKey_ThrowsInvalidOperationException()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.X);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(KeyDispatcher.DispatchAsync);
    }

    [TestMethod]
    public void DispatchIfKeyAvailable_NoKey_ReturnsWithoutReadingKey()
    {
        using var input = FakeKeyInput.Install();
        bool raised = false;
        KeyDispatcher.KeyNotRegistered += (sender, e) => raised = true;

        KeyDispatcher.DispatchIfKeyAvailable();

        Assert.AreEqual(0, input.ReadCount);
        Assert.IsFalse(raised);
    }

    [TestMethod]
    public void DispatchIfKeyAvailable_KeyAvailable_InvokesHandler()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        bool invoked = false;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => invoked = true);

        KeyDispatcher.DispatchIfKeyAvailable();

        Assert.IsTrue(invoked);
        Assert.AreEqual(1, input.ReadCount);
    }

    [TestMethod]
    public void DispatchIfKeyAvailable_UnregisteredKey_DoesNotThrow()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.X);
        bool raised = false;
        KeyDispatcher.KeyNotRegistered += (sender, e) => raised = true;

        KeyDispatcher.DispatchIfKeyAvailable();

        Assert.IsTrue(raised);
    }

    [TestMethod]
    public void DispatchIfKeyAvailableAsync_NoKey_ReturnsCompletedTaskWithoutReadingKey()
    {
        using var input = FakeKeyInput.Install();

        var task = KeyDispatcher.DispatchIfKeyAvailableAsync();

        Assert.IsTrue(task.IsCompletedSuccessfully);
        Assert.AreEqual(0, input.ReadCount);
    }

    [TestMethod]
    public async Task DispatchIfKeyAvailableAsync_KeyAvailable_AwaitsAsyncHandler()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        bool completed = false;
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, async () =>
        {
            await Task.Delay(10);
            completed = true;
        });

        await KeyDispatcher.DispatchIfKeyAvailableAsync();

        Assert.IsTrue(completed);
    }

    [TestMethod]
    public void HelpHandler_TableFormat_PrintsRegisteredHandlersOnDispatch()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.H);
        KeyDispatcher.BindHelpHandler();
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        string output = CaptureConsoleOutput(() => KeyDispatcher.TryDispatch());

        // 출력 환경에 따라 키에 ANSI 색이 칠해질 수 있으므로 이름 열만 확인합니다.
        StringAssert.Contains(output, "NAME");
        StringAssert.Contains(output, "Help Handler");
        StringAssert.Contains(output, "HandlerA");
    }

    [TestMethod]
    public void HelpHandler_JsonFormat_PrintsJsonOnDispatch()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.F1);
        KeyDispatcher.BindHelpHandler(ConsoleKey.F1, DescriptionFormat.Json);
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");

        string output = CaptureConsoleOutput(() => KeyDispatcher.TryDispatch());

        Assert.AreEqual(KeyDispatcher.GetJsonDescriptions(indented: true) + Environment.NewLine, output);
    }

    [TestMethod]
    public void Reset_RestoresConsoleKeyInput()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A);
        var fakeReader = KeyDispatcher.KeyReader;
        var fakeChecker = KeyDispatcher.KeyAvailableChecker;

        KeyDispatcher.Reset();

        Assert.AreNotEqual(fakeReader, KeyDispatcher.KeyReader);
        Assert.AreNotEqual(fakeChecker, KeyDispatcher.KeyAvailableChecker);
    }

    private static string CaptureConsoleOutput(Action action)
    {
        var originalOut = Console.Out;
        using var writer = new StringWriter();
        Console.SetOut(writer);

        try
        {
            action();
        }
        finally
        {
            Console.SetOut(originalOut);
        }

        return writer.ToString();
    }
}
