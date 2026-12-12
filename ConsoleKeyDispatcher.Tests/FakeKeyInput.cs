namespace ConsoleKeyDispatcher.Tests;

using System.Collections.Concurrent;

/// <summary>
/// 콘솔 대신 미리 넣어 둔 키를 순서대로 돌려주는 테스트용 키 입력입니다.
/// <see cref="Install(ConsoleKey[])"/>로 <see cref="KeyDispatcher"/>의 입력을 이 객체로 바꾸며,
/// <see cref="KeyDispatcher.Reset"/>하면 콘솔 입력으로 돌아갑니다.
/// </summary>
internal sealed class FakeKeyInput : IDisposable
{
    // 남은 키가 없는데 읽으려 하면 테스트가 영원히 멈추지 않도록 이 시간만큼 기다린 뒤 예외를 던집니다.
    private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(5);

    private readonly BlockingCollection<ConsoleKey> pendingKeys = new BlockingCollection<ConsoleKey>();
    private int readCount;

    private FakeKeyInput()
    {
    }

    /// <summary>
    /// 지금까지 디스패처가 읽어 간 키의 수입니다.
    /// </summary>
    public int ReadCount => Volatile.Read(ref readCount);

    /// <summary>
    /// 주어진 키들을 넣은 가짜 입력을 만들고 디스패처의 입력으로 설치합니다.
    /// </summary>
    /// <param name="keys">디스패처가 순서대로 읽을 키들입니다.</param>
    /// <returns>설치된 가짜 입력입니다.</returns>
    public static FakeKeyInput Install(params ConsoleKey[] keys)
    {
        var input = new FakeKeyInput();
        input.Enqueue(keys);

        KeyDispatcher.KeyReader = input.ReadKey;
        KeyDispatcher.KeyAvailableChecker = input.IsKeyAvailable;

        return input;
    }

    /// <summary>
    /// 디스패처가 읽을 키를 뒤에 추가합니다. 다른 스레드에서 키를 기다리는 중이어도 됩니다.
    /// </summary>
    /// <param name="keys">추가할 키들입니다.</param>
    public void Enqueue(params ConsoleKey[] keys)
    {
        foreach (var key in keys)
        {
            pendingKeys.Add(key);
        }
    }

    public void Dispose()
    {
        pendingKeys.Dispose();
    }

    private ConsoleKeyInfo ReadKey()
    {
        if (pendingKeys.TryTake(out var key, ReadTimeout) is false)
        {
            throw new InvalidOperationException("No more fake keys to read.");
        }

        Interlocked.Increment(ref readCount);
        return new ConsoleKeyInfo('\0', key, shift: false, alt: false, control: false);
    }

    private bool IsKeyAvailable()
    {
        return pendingKeys.Count > 0;
    }
}
