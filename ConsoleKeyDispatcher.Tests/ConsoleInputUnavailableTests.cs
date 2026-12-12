namespace ConsoleKeyDispatcher.Tests;

using Microsoft.VisualStudio.TestTools.UnitTesting;

/// <summary>
/// 콘솔 키 입력을 읽을 수 없는 환경에서 디스패치 API가 <see cref="KeyDispatcher.CanReadKeys"/> 문서대로
/// <see cref="InvalidOperationException"/>을 던지는지 검증합니다.
/// 테스트 러너가 표준 입력을 리디렉션한 경우에만 검증하고, 그렇지 않으면 Inconclusive로 넘어갑니다.
/// </summary>
[TestClass]
public class ConsoleInputUnavailableTests
{
    private bool handlerInvoked;
    private bool keyNotRegisteredRaised;

    [TestInitialize]
    public void TestInitialize()
    {
        if (Console.IsInputRedirected is false)
        {
            Assert.Inconclusive("Standard input is not redirected in this test environment.");
        }

        KeyDispatcher.Reset();

        handlerInvoked = false;
        keyNotRegisteredRaised = false;
        KeyDispatcher.BindHandler(ConsoleKey.A, () => handlerInvoked = true);
        KeyDispatcher.BindExitHandler();
        KeyDispatcher.KeyNotRegistered += (sender, e) => keyNotRegisteredRaised = true;
    }

    [TestMethod]
    public void TryDispatch_ThrowsInvalidOperationException()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => KeyDispatcher.TryDispatch());
        AssertNothingDispatched();
    }

    [TestMethod]
    public async Task TryDispatchAsync_ThrowsInvalidOperationException()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(KeyDispatcher.TryDispatchAsync);
        AssertNothingDispatched();
    }

    [TestMethod]
    public void Dispatch_ThrowsInvalidOperationException()
    {
        Assert.ThrowsExactly<InvalidOperationException>(KeyDispatcher.Dispatch);
        AssertNothingDispatched();
    }

    [TestMethod]
    public async Task DispatchAsync_ThrowsInvalidOperationException()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(KeyDispatcher.DispatchAsync);
        AssertNothingDispatched();
    }

    [TestMethod]
    public void DispatchIfKeyAvailable_ThrowsInvalidOperationException()
    {
        Assert.ThrowsExactly<InvalidOperationException>(KeyDispatcher.DispatchIfKeyAvailable);
        AssertNothingDispatched();
    }

    [TestMethod]
    public async Task DispatchIfKeyAvailableAsync_ThrowsInvalidOperationException()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(KeyDispatcher.DispatchIfKeyAvailableAsync);
        AssertNothingDispatched();
    }

    [TestMethod]
    [Timeout(5000)]
    public void KeepDispatching_ThrowsInvalidOperationExceptionInsteadOfLooping()
    {
        Assert.ThrowsExactly<InvalidOperationException>(KeyDispatcher.KeepDispatching);
        AssertNothingDispatched();
    }

    [TestMethod]
    [Timeout(5000)]
    public async Task KeepDispatchingAsync_ThrowsInvalidOperationExceptionInsteadOfLooping()
    {
        await Assert.ThrowsExactlyAsync<InvalidOperationException>(KeyDispatcher.KeepDispatchingAsync);
        AssertNothingDispatched();
    }

    [TestMethod]
    [Timeout(5000)]
    public void KeepDispatchingUntilFails_ThrowsInvalidOperationException()
    {
        Assert.ThrowsExactly<InvalidOperationException>(KeyDispatcher.KeepDispatchingUntilFails);
        AssertNothingDispatched();
    }

    private void AssertNothingDispatched()
    {
        Assert.IsFalse(handlerInvoked);
        Assert.IsFalse(keyNotRegisteredRaised);
    }
}
