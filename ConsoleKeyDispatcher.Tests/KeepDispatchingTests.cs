namespace ConsoleKeyDispatcher.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// 디스패칭을 반복하는 API와 백그라운드 디스패칭의 테스트입니다.
/// </summary>
[TestClass]
public class KeepDispatchingTests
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
    public void KeepDispatching_ReturnsWhenExitKeyPressed()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A, ConsoleKey.A, ConsoleKey.Escape);
        int callCount = 0;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => callCount++);
        KeyDispatcher.BindExitHandler();

        KeyDispatcher.KeepDispatching();

        Assert.AreEqual(2, callCount);
        Assert.AreEqual(3, input.ReadCount);
    }

    [TestMethod]
    public void KeepDispatching_CustomExitKey_IgnoresEscape()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.Escape, ConsoleKey.A, ConsoleKey.Q);
        int callCount = 0;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => callCount++);
        KeyDispatcher.BindExitHandler(ConsoleKey.Q);

        KeyDispatcher.KeepDispatching();

        Assert.AreEqual(1, callCount);
        Assert.AreEqual(3, input.ReadCount);
    }

    [TestMethod]
    public void KeepDispatching_UnregisteredKeyAndHandlerException_KeepsDispatching()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.X, ConsoleKey.D, ConsoleKey.A, ConsoleKey.Escape);
        var notRegisteredKeys = new List<ConsoleKey>();
        var failedKeys = new List<ConsoleKey>();
        int callCount = 0;
        KeyDispatcher.KeyNotRegistered += (sender, e) => notRegisteredKeys.Add(e.Key);
        KeyDispatcher.HandlerException += (sender, e) => failedKeys.Add(e.Key);
        KeyDispatcher.BindHandler(ConsoleKey.D, () => throw new InvalidOperationException());
        KeyDispatcher.BindHandler(ConsoleKey.A, () => callCount++);
        KeyDispatcher.BindExitHandler();

        KeyDispatcher.KeepDispatching();

        CollectionAssert.AreEqual(new[] { ConsoleKey.X }, notRegisteredKeys);
        CollectionAssert.AreEqual(new[] { ConsoleKey.D }, failedKeys);
        Assert.AreEqual(1, callCount);
    }

    [TestMethod]
    public void KeepDispatching_AfterExit_CanRunAgain()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A, ConsoleKey.Escape);
        int callCount = 0;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => callCount++);
        KeyDispatcher.BindExitHandler();
        KeyDispatcher.KeepDispatching();

        input.Enqueue(ConsoleKey.A, ConsoleKey.A, ConsoleKey.Escape);
        KeyDispatcher.KeepDispatching();

        Assert.AreEqual(3, callCount);
    }

    [TestMethod]
    public void KeepDispatching_ExitKeyPressedBeforeStart_DoesNotStopLoop()
    {
        // 루프 밖에서 눌린 종료 키는 다음 루프에 영향을 주지 않습니다(루프마다 종료 신호를 새로 만듭니다).
        using var input = FakeKeyInput.Install(ConsoleKey.Escape, ConsoleKey.A, ConsoleKey.Escape);
        int callCount = 0;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => callCount++);
        KeyDispatcher.BindExitHandler();
        KeyDispatcher.TryDispatch();

        KeyDispatcher.KeepDispatching();

        Assert.AreEqual(1, callCount);
        Assert.AreEqual(3, input.ReadCount);
    }

    [TestMethod]
    public async Task KeepDispatchingAsync_CompletesWhenExitKeyPressed()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A, ConsoleKey.B, ConsoleKey.Escape);
        var completedKeys = new List<ConsoleKey>();
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, async () =>
        {
            await Task.Delay(10);
            completedKeys.Add(ConsoleKey.A);
        });
        KeyDispatcher.BindHandler(ConsoleKey.B, () => completedKeys.Add(ConsoleKey.B));
        KeyDispatcher.BindExitHandler();

        await KeyDispatcher.KeepDispatchingAsync();

        CollectionAssert.AreEqual(new[] { ConsoleKey.A, ConsoleKey.B }, completedKeys);
        Assert.AreEqual(3, input.ReadCount);
    }

    [TestMethod]
    public void KeepDispatchingUntilFails_StopsAtFirstUnregisteredKey()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A, ConsoleKey.A, ConsoleKey.X, ConsoleKey.A);
        int callCount = 0;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => callCount++);

        KeyDispatcher.KeepDispatchingUntilFails();

        Assert.AreEqual(2, callCount);
        Assert.AreEqual(3, input.ReadCount);
    }

    [TestMethod]
    public void StartBackgroundDispatching_RunsHandlersOnNamedBackgroundThread()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A, ConsoleKey.Escape);
        Thread? handlerThread = null;
        bool isBackground = false;
        string? threadName = null;
        KeyDispatcher.BindHandler(ConsoleKey.A, () =>
        {
            handlerThread = Thread.CurrentThread;
            isBackground = Thread.CurrentThread.IsBackground;
            threadName = Thread.CurrentThread.Name;
        });
        KeyDispatcher.BindExitHandler();

        KeyDispatcher.StartBackgroundDispatching();
        KeyDispatcher.JoinBackgroundDispatching();

        Assert.IsNotNull(handlerThread);
        Assert.AreNotSame(Thread.CurrentThread, handlerThread);
        Assert.IsTrue(isBackground);
        Assert.AreEqual("ConsoleKeyDispatcher", threadName);
        Assert.AreEqual(2, input.ReadCount);
    }

    [TestMethod]
    public void StartBackgroundDispatching_WhileRunning_ThrowsInvalidOperationException()
    {
        // 키를 넣지 않아 백그라운드 스레드가 키 입력을 기다리는 상태로 둡니다.
        using var input = FakeKeyInput.Install();
        KeyDispatcher.BindExitHandler();
        KeyDispatcher.StartBackgroundDispatching();

        try
        {
            Assert.ThrowsExactly<InvalidOperationException>(KeyDispatcher.StartBackgroundDispatching);
        }
        finally
        {
            input.Enqueue(ConsoleKey.Escape);
            KeyDispatcher.JoinBackgroundDispatching();
        }
    }

    [TestMethod]
    public void StartBackgroundDispatching_AfterPreviousFinished_CanStartAgain()
    {
        using var input = FakeKeyInput.Install(ConsoleKey.A, ConsoleKey.Escape);
        int callCount = 0;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => Interlocked.Increment(ref callCount));
        KeyDispatcher.BindExitHandler();
        KeyDispatcher.StartBackgroundDispatching();
        KeyDispatcher.JoinBackgroundDispatching();

        input.Enqueue(ConsoleKey.A, ConsoleKey.Escape);
        KeyDispatcher.StartBackgroundDispatching();
        KeyDispatcher.JoinBackgroundDispatching();

        Assert.AreEqual(2, callCount);
    }
}
