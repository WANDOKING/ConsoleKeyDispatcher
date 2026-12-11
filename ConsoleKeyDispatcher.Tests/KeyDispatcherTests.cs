namespace ConsoleKeyDispatcher.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;

[TestClass]
public class KeyDispatcherTests
{
    [TestInitialize]
    public void TestInitialize()
    {
        KeyDispatcher.Reset();
    }

    [TestMethod]
    public void HandlerNames_Initially_IsEmpty()
    {
        Assert.IsFalse(KeyDispatcher.HandlerNames.Any());
    }

    [TestMethod]
    public void BindHandler_RegistersSyncHandler()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "TestHandler");

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.A, handlers[0].key);
        Assert.AreEqual("TestHandler", handlers[0].name);
    }

    [TestMethod]
    public void BindHandler_WithoutName_RegistersWithNullName()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.A, handlers[0].key);
        Assert.IsNull(handlers[0].name);
    }

    [TestMethod]
    public void BindHandler_MultipleKeys_RegistersAll()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");
        KeyDispatcher.BindHandler(ConsoleKey.B, () => { }, "HandlerB");
        KeyDispatcher.BindHandler(ConsoleKey.C, () => { }, "HandlerC");

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(3, handlers.Count);
    }

    [TestMethod]
    public void BindHandler_DuplicateKey_ThrowsArgumentException()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        Assert.ThrowsException<ArgumentException>(
            () => KeyDispatcher.BindHandler(ConsoleKey.A, () => { }));
    }

    [TestMethod]
    public void BindHandler_NullHandler_ThrowsArgumentNullExceptionAndDoesNotRegister()
    {
        var ex = Assert.ThrowsException<ArgumentNullException>(
            () => KeyDispatcher.BindHandler(ConsoleKey.A, null!));

        Assert.AreEqual("handler", ex.ParamName);
        Assert.AreEqual(0, KeyDispatcher.HandlerNames.Count());
    }

    [TestMethod]
    public void BindHandler_DuplicateKey_ExceptionMessageContainsKeyName()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        var ex = Assert.ThrowsException<ArgumentException>(
            () => KeyDispatcher.BindHandler(ConsoleKey.A, () => { }));

        StringAssert.Contains(ex.Message, "A");
    }

    [TestMethod]
    public void BindAsyncHandler_RegistersAsyncHandler()
    {
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask, "AsyncHandler");

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.A, handlers[0].key);
        Assert.AreEqual("AsyncHandler", handlers[0].name);
    }

    [TestMethod]
    public void BindAsyncHandler_WithoutName_RegistersWithNullName()
    {
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask);

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.IsNull(handlers[0].name);
    }

    [TestMethod]
    public void BindAsyncHandler_DuplicateKey_ThrowsArgumentException()
    {
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask);

        Assert.ThrowsException<ArgumentException>(
            () => KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask));
    }

    [TestMethod]
    public void BindAsyncHandler_NullHandler_ThrowsArgumentNullExceptionAndDoesNotRegister()
    {
        var ex = Assert.ThrowsException<ArgumentNullException>(
            () => KeyDispatcher.BindAsyncHandler(ConsoleKey.A, null!));

        Assert.AreEqual("handler", ex.ParamName);
        Assert.AreEqual(0, KeyDispatcher.HandlerNames.Count());
    }

    [TestMethod]
    public void BindAsyncHandler_AfterSyncHandler_SameKey_ThrowsArgumentException()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        Assert.ThrowsException<ArgumentException>(
            () => KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask));
    }

    [TestMethod]
    public void BindHandler_AfterAsyncHandler_SameKey_ThrowsArgumentException()
    {
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask);

        Assert.ThrowsException<ArgumentException>(
            () => KeyDispatcher.BindHandler(ConsoleKey.A, () => { }));
    }

    [TestMethod]
    public void BindExitHandler_RegistersWithDefaultEscapeKey()
    {
        KeyDispatcher.BindExitHandler();

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.Escape, handlers[0].key);
        Assert.AreEqual("Exit Handler", handlers[0].name);
    }

    [TestMethod]
    public void BindExitHandler_WithCustomKey_RegistersWithSpecifiedKey()
    {
        KeyDispatcher.BindExitHandler(ConsoleKey.Q);

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.Q, handlers[0].key);
    }

    [TestMethod]
    public void BindExitHandler_DuplicateKey_ThrowsArgumentException()
    {
        KeyDispatcher.BindExitHandler(ConsoleKey.Escape);

        Assert.ThrowsException<ArgumentException>(
            () => KeyDispatcher.BindExitHandler(ConsoleKey.Escape));
    }

    [TestMethod]
    public void RemoveHandler_ExistingSyncHandler_ReturnsTrue()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        bool result = KeyDispatcher.RemoveHandler(ConsoleKey.A);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void RemoveHandler_ExistingSyncHandler_RemovesFromHandlerNames()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        KeyDispatcher.RemoveHandler(ConsoleKey.A);

        Assert.IsFalse(KeyDispatcher.HandlerNames.Any());
    }

    [TestMethod]
    public void RemoveHandler_ExistingAsyncHandler_ReturnsTrue()
    {
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask);

        bool result = KeyDispatcher.RemoveHandler(ConsoleKey.A);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void RemoveHandler_ExistingAsyncHandler_RemovesFromHandlerNames()
    {
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask);

        KeyDispatcher.RemoveHandler(ConsoleKey.A);

        Assert.IsFalse(KeyDispatcher.HandlerNames.Any());
    }

    [TestMethod]
    public void RemoveHandler_NonExistentKey_ReturnsFalse()
    {
        bool result = KeyDispatcher.RemoveHandler(ConsoleKey.A);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public void RemoveHandler_AfterRemoval_CanReRegisterSameKey()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "First");

        KeyDispatcher.RemoveHandler(ConsoleKey.A);
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "Second");

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual("Second", handlers[0].name);
    }

    [TestMethod]
    public void RemoveHandler_OnlyRemovesSpecifiedKey()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");
        KeyDispatcher.BindHandler(ConsoleKey.B, () => { }, "HandlerB");

        KeyDispatcher.RemoveHandler(ConsoleKey.A);

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual(ConsoleKey.B, handlers[0].key);
    }

    [TestMethod]
    public void RemoveHandler_ExitHandler_ReturnsTrue()
    {
        KeyDispatcher.BindExitHandler(ConsoleKey.Escape);

        bool result = KeyDispatcher.RemoveHandler(ConsoleKey.Escape);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public void HandlerNames_ReturnsAllRegisteredHandlers()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "SyncHandler");
        KeyDispatcher.BindAsyncHandler(ConsoleKey.B, () => Task.CompletedTask, "AsyncHandler");
        KeyDispatcher.BindExitHandler(ConsoleKey.Escape);

        var handlers = KeyDispatcher.HandlerNames.ToList();

        Assert.AreEqual(3, handlers.Count);

        var keys = handlers.Select(h => h.key).ToHashSet();
        Assert.IsTrue(keys.Contains(ConsoleKey.A));
        Assert.IsTrue(keys.Contains(ConsoleKey.B));
        Assert.IsTrue(keys.Contains(ConsoleKey.Escape));
    }

    [TestMethod]
    public void HandlerNames_AfterRemoval_DoesNotIncludeRemovedKey()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "HandlerA");
        KeyDispatcher.BindHandler(ConsoleKey.B, () => { }, "HandlerB");

        KeyDispatcher.RemoveHandler(ConsoleKey.A);

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.IsFalse(handlers.Any(h => h.key == ConsoleKey.A));
    }

    [TestMethod]
    public void MixedHandlers_SyncAndAsync_RegisterCorrectly()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "Sync");
        KeyDispatcher.BindAsyncHandler(ConsoleKey.B, () => Task.CompletedTask, "Async");

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(2, handlers.Count);
    }

    [TestMethod]
    public void RemoveHandler_SyncThenReAddAsAsync_Works()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "Sync");

        KeyDispatcher.RemoveHandler(ConsoleKey.A);
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask, "Async");

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual("Async", handlers[0].name);
    }

    [TestMethod]
    public void RemoveHandler_AsyncThenReAddAsSync_Works()
    {
        KeyDispatcher.BindAsyncHandler(ConsoleKey.A, () => Task.CompletedTask, "Async");

        KeyDispatcher.RemoveHandler(ConsoleKey.A);
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "Sync");

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual("Sync", handlers[0].name);
    }

    [TestMethod]
    public void BindHandler_AllFunctionKeys_CanRegister()
    {
        KeyDispatcher.BindHandler(ConsoleKey.F1, () => { }, "F1");
        KeyDispatcher.BindHandler(ConsoleKey.F2, () => { }, "F2");
        KeyDispatcher.BindHandler(ConsoleKey.F3, () => { }, "F3");

        Assert.AreEqual(3, KeyDispatcher.HandlerNames.Count());
    }

    [TestMethod]
    public void RemoveHandler_CalledTwice_SecondCallReturnsFalse()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });

        KeyDispatcher.RemoveHandler(ConsoleKey.A);
        bool secondResult = KeyDispatcher.RemoveHandler(ConsoleKey.A);

        Assert.IsFalse(secondResult);
    }

    [TestMethod]
    public void HandlerException_CanSubscribeEvent()
    {
        bool eventSubscribed = false;

        KeyDispatcher.HandlerException += (sender, args) => { eventSubscribed = true; };

        Assert.IsFalse(eventSubscribed);
    }

    [TestMethod]
    public void HandlerException_CanSubscribeAndUnsubscribe()
    {
        EventHandler<HandlerExceptionEventArgs> handler = (sender, args) => { };

        KeyDispatcher.HandlerException += handler;
        KeyDispatcher.HandlerException -= handler;
    }

    [TestMethod]
    public void HandlerException_MultipleSubscribers_CanSubscribe()
    {
        int subscriberCount = 0;

        KeyDispatcher.HandlerException += (sender, args) => { subscriberCount++; };
        KeyDispatcher.HandlerException += (sender, args) => { subscriberCount++; };
        KeyDispatcher.HandlerException += (sender, args) => { subscriberCount++; };
    }

    [TestMethod]
    public void Reset_ClearsAllHandlers()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { });
        KeyDispatcher.BindAsyncHandler(ConsoleKey.B, () => Task.CompletedTask);

        KeyDispatcher.Reset();

        Assert.IsFalse(KeyDispatcher.HandlerNames.Any());
    }

    [TestMethod]
    public void Reset_AllowsReRegistration()
    {
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "Before");

        KeyDispatcher.Reset();
        KeyDispatcher.BindHandler(ConsoleKey.A, () => { }, "After");

        var handlers = KeyDispatcher.HandlerNames.ToList();
        Assert.AreEqual(1, handlers.Count);
        Assert.AreEqual("After", handlers[0].name);
    }

    [TestMethod]
    public void CanReadKeys_InputRedirected_ReturnsFalse()
    {
        // 테스트 러너는 보통 표준 입력을 리디렉션한 채로 실행되므로 리디렉션된 경우만 검증합니다.
        if (Console.IsInputRedirected is false)
        {
            Assert.Inconclusive("Standard input is not redirected in this test environment.");
        }

        Assert.IsFalse(KeyDispatcher.CanReadKeys);
    }

    [TestMethod]
    [Timeout(5000)]
    public void JoinBackgroundDispatching_NotStarted_ReturnsImmediately()
    {
        KeyDispatcher.JoinBackgroundDispatching();
    }
}
