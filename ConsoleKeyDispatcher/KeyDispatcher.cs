namespace ConsoleKeyDispatcher;

using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// 등록되지 않은 키가 입력되었을 때 발생하는 이벤트의 인자입니다.
/// </summary>
public class KeyNotRegisteredEventArgs : EventArgs
{
    /// <summary>
    /// 생성자입니다.
    /// </summary>
    /// <param name="key">입력된 키 입니다.</param>
    public KeyNotRegisteredEventArgs(ConsoleKey key)
    {
        Key = key;
    }

    /// <summary>
    /// 입력된 키 입니다.
    /// </summary>
    public ConsoleKey Key { get; }
}

/// <summary>
/// 핸들러 실행 중 예외가 발생했을 때 전달되는 이벤트 인자입니다.
/// </summary>
public class HandlerExceptionEventArgs : EventArgs
{
    /// <summary>
    /// 생성자입니다.
    /// </summary>
    /// <param name="key">예외가 발생한 핸들러에 대응하는 키입니다.</param>
    /// <param name="exception">발생한 예외입니다.</param>
    public HandlerExceptionEventArgs(ConsoleKey key, Exception exception)
    {
        Key = key;
        Exception = exception;
    }

    /// <summary>
    /// 예외가 발생한 핸들러에 대응하는 키입니다.
    /// </summary>
    public ConsoleKey Key { get; }

    /// <summary>
    /// 발생한 예외입니다.
    /// </summary>
    public Exception Exception { get; }
}

/// <summary>
/// 설명의 포맷입니다.
/// </summary>
public enum DescriptionFormat
{
    /// <summary>
    /// 테이블 형태의 설명 포맷입니다.
    /// </summary>
    Table,

    /// <summary>
    /// JSON 형태의 설명 포맷입니다.
    /// </summary>
    Json,
}

/// <summary>
/// 콘솔 키 입력에 따른 핸들러를 등록하고 실행하는 디스패처입니다.
/// </summary>
public static class KeyDispatcher
{
    private const string BackgroundDispatchingThreadName = "ConsoleKeyDispatcher";

    private const string AnsiEscape = "\u001b";
    private const string AnsiBrightBlueForeground = AnsiEscape + "[94m";
    private const string AnsiResetColor = AnsiEscape + "[0m";

    private static readonly Dictionary<ConsoleKey, string?> HandlerNamesByKey = new Dictionary<ConsoleKey, string?>();
    private static readonly Dictionary<ConsoleKey, Func<Task>> AsyncHandlersByKey = new Dictionary<ConsoleKey, Func<Task>>();
    private static readonly Dictionary<ConsoleKey, Action> SyncHandlersByKey = new Dictionary<ConsoleKey, Action>();
    private static CancellationTokenSource exitDispatchingSource = new CancellationTokenSource();
    private static Thread? backgroundDispatchingThread;

    private static readonly HandlerDescriptionsJsonContext CompactJsonContext = new HandlerDescriptionsJsonContext(new JsonSerializerOptions
    {
        WriteIndented = false,

        // 한글 등 비 ASCII 핸들러 이름이 \uXXXX로 이스케이프되지 않고 그대로 출력되도록 합니다.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });

    private static readonly HandlerDescriptionsJsonContext IndentedJsonContext = new HandlerDescriptionsJsonContext(new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    });

    /// <summary>
    /// 등록되지 않은 키가 입력되었을 때 발생하는 이벤트입니다.
    /// </summary>
    public static event EventHandler<KeyNotRegisteredEventArgs>? KeyNotRegistered;

    /// <summary>
    /// 핸들러 실행 중 예외가 발생했을 때 발생하는 이벤트입니다.
    /// </summary>
    public static event EventHandler<HandlerExceptionEventArgs>? HandlerException;

    /// <summary>
    /// 등록된 핸들러들입니다.
    /// </summary>
    public static IEnumerable<(ConsoleKey key, string? name)> HandlerNames => HandlerNamesByKey.Select(kv => (kv.Key, kv.Value));

    /// <summary>
    /// 키 입력 하나를 읽는 함수입니다. 기본값은 <see cref="Console.ReadKey(bool)"/>입니다.
    /// 테스트에서 콘솔 없이 키 입력을 흉내 낼 때 교체하며, <see cref="Reset"/>하면 기본값으로 돌아갑니다.
    /// </summary>
    internal static Func<ConsoleKeyInfo> KeyReader { get; set; } = ReadKeyFromConsole;

    /// <summary>
    /// 읽을 수 있는 키 입력이 있는지 확인하는 함수입니다. 기본값은 <see cref="Console.KeyAvailable"/>입니다.
    /// 테스트에서 콘솔 없이 키 입력을 흉내 낼 때 교체하며, <see cref="Reset"/>하면 기본값으로 돌아갑니다.
    /// </summary>
    internal static Func<bool> KeyAvailableChecker { get; set; } = IsKeyAvailableOnConsole;

    /// <summary>
    /// 현재 실행 환경에서 콘솔 키 입력을 읽을 수 있는지 여부입니다.
    /// nohup이나 서비스로 실행했거나 표준 입력을 리디렉션한 경우처럼 콘솔 입력이 없는 환경에서는 false입니다.
    /// false인 환경에서 디스패칭을 시도하면 <see cref="InvalidOperationException"/>이 발생하므로, 미리 검사해서 다른 분기로 처리하세요.
    /// </summary>
    public static bool CanReadKeys
    {
        get
        {
            if (Console.IsInputRedirected)
            {
                return false;
            }

            // 콘솔 자체가 없는 경우는 IsInputRedirected만으로 다 잡히지 않으므로,
            // 입력을 소비하지 않는 KeyAvailable을 시험 삼아 읽어 봅니다.
            try
            {
                _ = Console.KeyAvailable;
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }

    /// <summary>
    /// 등록된 핸들러들의 키와 이름을 JSON 문자열로 반환합니다.
    /// Handlers 프로퍼티 아래에 Key와 Name을 가지는 객체의 배열 형태이며, 이름이 없는 핸들러의 Name은 null입니다.
    /// </summary>
    /// <param name="indented">들여쓰기 여부입니다. 기본값은 true입니다.</param>
    /// <returns>등록된 핸들러들의 키와 이름을 담은 JSON 문자열입니다.</returns>
    public static string GetJsonDescriptions(bool indented = true)
    {
        var descriptions = new HandlerDescriptions(
            HandlerNamesByKey.Select(kv => new HandlerDescription(kv.Key.ToString(), kv.Value)).ToArray());

        // 리플렉션 대신 소스 생성기가 만든 메타데이터로 직렬화해서 Native AOT/트리밍 환경에서도 동작합니다.
        var context = indented ? IndentedJsonContext : CompactJsonContext;
        return JsonSerializer.Serialize(descriptions, context.HandlerDescriptions);
    }

    /// <summary>
    /// 등록된 핸들러들의 키와 이름을 테이블 문자열로 반환합니다.
    /// 첫 줄은 KEY, NAME 헤더이고, 이후 핸들러마다 한 줄씩 키 열을 가장 긴 키 이름에 맞춰 정렬합니다.
    /// 이름이 없는 핸들러의 이름은 "-"로 표시하며, 마지막 줄 끝에는 줄바꿈을 붙이지 않습니다.
    /// </summary>
    /// <param name="colorKeys">
    /// 출력 내용에 색을 칠할지 여부입니다. 기본값은 false입니다.
    /// 출력이 파일이나 파이프로 리디렉션되면 이스케이프 문자가 그대로 남으므로, 콘솔에 직접 출력할 때만 사용하세요.
    /// </param>
    /// <returns>등록된 핸들러들의 키와 이름을 담은 테이블 문자열입니다.</returns>
    public static string GetTableDescriptions(bool colorKeys = false)
    {
        const string KeyHeader = "KEY";
        const string NameHeader = "NAME";
        const string ColumnGap = "  ";

        var rows = HandlerNamesByKey.Select(kv => (Key: kv.Key.ToString(), Name: kv.Value ?? "-")).ToList();

        // NOTE: 키 이름은 ConsoleKey 열거형 이름이라 항상 ASCII이므로 문자 수로 정렬해도 어긋나지 않습니다.
        // 이름 열은 마지막 열이라 한글처럼 폭이 넓은 문자가 있어도 정렬에 영향을 주지 않습니다.
        int keyWidth = rows.Select(row => row.Key.Length).Append(KeyHeader.Length).Max();

        var builder = new StringBuilder();

        AppendRow(KeyHeader, NameHeader, colorKey: false);

        foreach (var row in rows)
        {
            builder.AppendLine();
            AppendRow(row.Key, row.Name, colorKeys);
        }

        return builder.ToString();


        void AppendRow(string key, string name, bool colorKey)
        {
            // 키
            if (colorKey)
            {
                builder.Append(AnsiBrightBlueForeground).Append(key).Append(AnsiResetColor);
            }
            else
            {
                builder.Append(key);
            }

            // 키 정렬 공백
            builder.Append(' ', keyWidth - key.Length);

            // 열 구분 공백
            builder.Append(ColumnGap);

            // 이름
            builder.Append(name);
        }
    }

    /// <summary>
    /// 비동기 핸들러를 등록합니다.
    /// </summary>
    /// <param name="key">입력 키입니다.</param>
    /// <param name="handler">키 입력 시 실행할 핸들러입니다.</param>
    /// <param name="name">핸들러의 이름입니다.</param>
    /// <exception cref="ArgumentNullException"><paramref name="handler"/>가 null일 경우 발생합니다.</exception>
    /// <exception cref="ArgumentException">이미 등록된 키를 등록하고자 할 경우 발생합니다.</exception>
    public static void BindAsyncHandler(ConsoleKey key, Func<Task> handler, string? name = default)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (HandlerNamesByKey.ContainsKey(key))
        {
            throw new ArgumentException($"A handler for the key '{key}' is already registered.", nameof(key));
        }

        AsyncHandlersByKey[key] = handler;
        HandlerNamesByKey[key] = name;
    }

    /// <summary>
    /// 핸들러를 등록합니다.
    /// </summary>
    /// <param name="key">입력 키입니다.</param>
    /// <param name="handler">키 입력 시 실행할 핸들러입니다.</param>
    /// <param name="name">핸들러의 이름입니다.</param>
    /// <exception cref="ArgumentNullException"><paramref name="handler"/>가 null일 경우 발생합니다.</exception>
    /// <exception cref="ArgumentException">이미 등록된 키를 등록하고자 할 경우 발생합니다.</exception>
    public static void BindHandler(ConsoleKey key, Action handler, string? name = default)
    {
        ArgumentNullException.ThrowIfNull(handler);

        if (HandlerNamesByKey.ContainsKey(key))
        {
            throw new ArgumentException($"A handler for the key '{key}' is already registered.", nameof(key));
        }

        SyncHandlersByKey[key] = handler;
        HandlerNamesByKey[key] = name;
    }

    /// <summary>
    /// <see cref="KeepDispatching"/>을 반환하게 하는 핸들러를 등록합니다.
    /// </summary>
    /// <param name="key">입력 키입니다.</param>
    public static void BindExitHandler(ConsoleKey key = ConsoleKey.Escape)
    {
        BindHandler(key, () => exitDispatchingSource.Cancel(), "Exit Handler");
    }

    /// <summary>
    /// 등록된 모든 핸들러들의 키와 설명 목록을 콘솔에 출력하는 핸들러를 등록합니다.
    /// </summary>
    /// <param name="key">입력 키입니다.</param>
    /// <param name="format">출력할 형식입니다.</param>
    public static void BindHelpHandler(ConsoleKey key = ConsoleKey.H, DescriptionFormat format = DescriptionFormat.Table)
    {
        const string HelpHandlerName = "Help Handler";

        Action helpHandler = format switch
        {
            DescriptionFormat.Table => static () => Console.WriteLine(GetTableDescriptions(colorKeys: CanUseConsoleColors())),
            DescriptionFormat.Json => static () => Console.WriteLine(GetJsonDescriptions(indented: true)),
            _ => throw new ArgumentOutOfRangeException(nameof(format), "Invalid description format."),
        };

        BindHandler(key, helpHandler, HelpHandlerName);
    }

    /// <summary>
    /// 핸들러를 제거합니다.
    /// </summary>
    /// <param name="key">제거할 입력 키입니다.</param>
    /// <returns>핸들러를 제거했을 경우 true, 그렇지 않으면 false입니다.</returns>
    public static bool RemoveHandler(ConsoleKey key)
    {
        if (HandlerNamesByKey.Remove(key))
        {
            if (SyncHandlersByKey.Remove(key) is false)
            {
                AsyncHandlersByKey.Remove(key);
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// 모든 핸들러와 이벤트 구독을 제거하고 디스패처를 초기 상태로 리셋합니다.
    /// </summary>
    public static void Reset()
    {
        HandlerNamesByKey.Clear();
        AsyncHandlersByKey.Clear();
        SyncHandlersByKey.Clear();
        exitDispatchingSource = new CancellationTokenSource();
        KeyNotRegistered = null;
        HandlerException = null;
        KeyReader = ReadKeyFromConsole;
        KeyAvailableChecker = IsKeyAvailableOnConsole;
    }

    /// <summary>
    /// 키 입력에 따른 핸들러를 실행합니다.
    /// </summary>
    /// <exception cref="InvalidOperationException">등록되지 않은 키가 입력되었을 경우 발생합니다.</exception>
    public static void Dispatch()
    {
        if (TryDispatch() is false)
        {
            throw new InvalidOperationException("No handler found for the pressed key.");
        }
    }

    /// <summary>
    /// 비동기로 키 입력에 따른 핸들러를 실행합니다.
    /// </summary>
    /// <returns>비동기 핸들러 실행 작업입니다.</returns>
    /// <exception cref="InvalidOperationException">등록되지 않은 키가 입력되었을 경우 발생합니다.</exception>
    public static async Task DispatchAsync()
    {
        if (await TryDispatchAsync() is false)
        {
            throw new InvalidOperationException("No handler found for the pressed key.");
        }
    }

    /// <summary>
    /// 키 입력에 따른 핸들러를 실행합니다.
    /// </summary>
    /// <returns>핸들러를 실행했을 경우 true, 해당하는 키에 대한 핸들러가 입력되지 않았을 경우 false입니다.</returns>
    public static bool TryDispatch()
    {
        return TryDispatchAsync().GetAwaiter().GetResult();
    }

    /// <summary>
    /// 비동기로 키 입력에 따른 핸들러를 실행합니다.
    /// </summary>
    /// <returns>핸들러를 실행했을 경우 true, 해당하는 키에 대한 핸들러가 입력되지 않았을 경우 false입니다.</returns>
    public static async Task<bool> TryDispatchAsync()
    {
        var keyInfo = KeyReader();

        if (SyncHandlersByKey.TryGetValue(keyInfo.Key, out var syncHandler))
        {
            try
            {
                syncHandler.Invoke();
            }
            catch (Exception ex)
            {
                HandlerException?.Invoke(null, new HandlerExceptionEventArgs(keyInfo.Key, ex));
            }

            return true;
        }
        else if (AsyncHandlersByKey.TryGetValue(keyInfo.Key, out var asyncHandler))
        {
            try
            {
                await asyncHandler.Invoke();
            }
            catch (Exception ex)
            {
                HandlerException?.Invoke(null, new HandlerExceptionEventArgs(keyInfo.Key, ex));
            }

            return true;
        }
        else
        {
            KeyNotRegistered?.Invoke(null, new KeyNotRegisteredEventArgs(keyInfo.Key));
            return false;
        }
    }

    /// <summary>
    /// 키가 입력된 경우에만 핸들러를 실행합니다.
    /// 그렇지 않은 경우 바로 반환됩니다.
    /// </summary>
    public static void DispatchIfKeyAvailable()
    {
        if (KeyAvailableChecker())
        {
            TryDispatch();
        }
    }

    /// <summary>
    /// 키가 입력된 경우에만 핸들러를 비동기로 실행합니다.
    /// 그렇지 않은 경우 바로 반환됩니다.
    /// </summary>
    /// <returns>비동기 핸들러 실행 작업입니다.</returns>
    public static Task DispatchIfKeyAvailableAsync()
    {
        if (KeyAvailableChecker() is false)
        {
            return Task.CompletedTask;
        }

        return TryDispatchAsync();
    }

    /// <summary>
    /// 디스패칭을 실패할 때 까지 무한 반복합니다.
    /// </summary>
    public static void KeepDispatchingUntilFails()
    {
        while (TryDispatch())
        {
        }
    }

    /// <summary>
    /// 디스패칭을 무한 반복합니다.
    /// 한 번 실행하면 <see cref="BindExitHandler(ConsoleKey)"/>로 등록한 키 입력 전까지 절대 반환되지 않습니다.
    /// </summary>
    public static void KeepDispatching()
    {
        exitDispatchingSource = new CancellationTokenSource();
        var exitToken = exitDispatchingSource.Token;

        while (exitToken.IsCancellationRequested is false)
        {
            TryDispatch();
        }
    }

    /// <summary>
    /// 디스패칭을 비동기로 무한 반복합니다.
    /// <see cref="BindExitHandler(ConsoleKey)"/>로 등록한 키가 입력되면 완료됩니다.
    /// 비동기 핸들러를 스레드 블로킹 없이 await하지만, 키 입력을 기다리는 동안에는 호출 스레드가 블로킹됩니다.
    /// 다른 작업과 동시에 실행하려면 <see cref="StartBackgroundDispatching"/>을 더 권장합니다.
    /// </summary>
    /// <returns>디스패칭 루프 작업입니다.</returns>
    public static async Task KeepDispatchingAsync()
    {
        exitDispatchingSource = new CancellationTokenSource();
        var exitToken = exitDispatchingSource.Token;

        while (exitToken.IsCancellationRequested is false)
        {
            await TryDispatchAsync();
        }
    }

    /// <summary>
    /// 백그라운드 스레드에서 디스패칭을 시작합니다.
    /// 백그라운드 스레드이므로 메인 스레드가 끝나면 디스패칭도 함께 종료됩니다.
    /// 종료 키 입력까지 기다리려면 <see cref="JoinBackgroundDispatching"/>을 호출하세요.
    /// </summary>
    /// <exception cref="InvalidOperationException">이전에 시작한 백그라운드 디스패칭이 아직 실행 중일 경우 발생합니다.</exception>
    public static void StartBackgroundDispatching()
    {
        if (backgroundDispatchingThread?.IsAlive is true)
        {
            throw new InvalidOperationException("Background dispatching is already running.");
        }

        backgroundDispatchingThread = new Thread(KeepDispatching)
        {
            IsBackground = true,
            Name = BackgroundDispatchingThreadName,
        };

        backgroundDispatchingThread.Start();
    }

    /// <summary>
    /// <see cref="StartBackgroundDispatching"/>으로 시작한 디스패칭이 종료될 때까지 기다립니다.
    /// 시작한 적이 없거나 이미 종료되었다면 바로 반환됩니다.
    /// </summary>
    public static void JoinBackgroundDispatching()
    {
        backgroundDispatchingThread?.Join();
    }

    private static ConsoleKeyInfo ReadKeyFromConsole()
    {
        return Console.ReadKey(intercept: true);
    }

    private static bool IsKeyAvailableOnConsole()
    {
        return Console.KeyAvailable;
    }

    /// <summary>
    /// 콘솔 출력에 ANSI 색을 써도 되는지 여부입니다.
    /// 출력이 리디렉션되었거나 NO_COLOR 환경 변수(https://no-color.org)가 설정되어 있으면 false입니다.
    /// </summary>
    private static bool CanUseConsoleColors()
    {
        return Console.IsOutputRedirected is false && string.IsNullOrEmpty(Environment.GetEnvironmentVariable("NO_COLOR"));
    }
}

/// <summary>
/// <see cref="KeyDispatcher.GetJsonDescriptions(bool)"/>가 출력하는 JSON의 최상위 객체입니다.
/// </summary>
internal sealed class HandlerDescriptions
{
    public HandlerDescriptions(HandlerDescription[] handlers)
    {
        Handlers = handlers;
    }

    public HandlerDescription[] Handlers { get; }
}

/// <summary>
/// 등록된 핸들러 하나의 키와 이름입니다.
/// </summary>
internal sealed class HandlerDescription
{
    public HandlerDescription(string key, string? name)
    {
        Key = key;
        Name = name;
    }

    public string Key { get; }

    public string? Name { get; }
}

/// <summary>
/// <see cref="HandlerDescriptions"/>의 JSON 직렬화 메타데이터를 컴파일 시점에 생성하는 컨텍스트입니다.
/// </summary>
[JsonSerializable(typeof(HandlerDescriptions))]
internal sealed partial class HandlerDescriptionsJsonContext : JsonSerializerContext
{
}
