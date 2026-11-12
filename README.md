# ConsoleKeyDispatcher

ConsoleKeyDispatcher는 콘솔 애플리케이션에서 키 입력에 따라 다양한 액션(동기/비동기 핸들러)을 손쉽게 등록하고 실행할 수 있도록 도와주는 도구입니다.

## 주요 기능

- 특정 키에 동기/비동기 핸들러 등록
- 키 입력이 있을 때만 핸들러 실행 또는 무한 디스패칭 루프 지원 (동기/비동기)
- 백그라운드 스레드에서 디스패칭
- 등록되지 않은 키 입력 및 핸들러 실행 중 발생한 예외를 이벤트로 통지
- 등록된 핸들러 이름 및 키 목록 조회
- 등록된 핸들러 목록을 테이블(기본) 또는 JSON으로 출력하는 도움말 키 등록 (H 기본)
- ESC(기본) 또는 지정한 키로 종료
- nohup 등 키 입력을 읽을 수 없는 실행 환경을 미리 검사

## 설치

.NET 8 이상에서 사용할 수 있습니다.

```bash
dotnet add package ConsoleKeyDispatcher
```

네임스페이스는 패키지 이름과 달리 `ConsoleKeyUtils`입니다.

```csharp
using ConsoleKeyUtils;
```

## 사용 예시

아래는 ConsoleKeyDispatcher.Example 프로젝트의 간단한 사용 예시입니다.

### 시작하기

1. `ConsoleKeyDispatcher.BindHandler` 또는 `ConsoleKeyDispatcher.BindAsyncHandler`로 키와 핸들러를 등록합니다.
2. `ConsoleKeyDispatcher.BindExitHandler`로 종료 키를 등록합니다(기본 ESC).
3. 필요하다면 `ConsoleKeyDispatcher.BindHelpHandler`로 도움말 키를 등록합니다(기본 H).
4. `ConsoleKeyDispatcher.CanReadKeys`로 키 입력을 읽을 수 있는 환경인지 확인합니다.
5. `ConsoleKeyDispatcher.KeepDispatching()`을 호출하여 입력을 처리합니다. 비동기 핸들러가 많다면 `await ConsoleKeyDispatcher.KeepDispatchingAsync()`를 사용할 수 있습니다.

### 예제 코드
```csharp
ConsoleKeyDispatcher.BindHelpHandler();

ConsoleKeyDispatcher.KeyNotRegistered += (sender, e) =>
{
    Console.WriteLine($"Key '{e.Key}' is not registered. Press 'H' for help.");
};

ConsoleKeyDispatcher.HandlerException += (sender, e) =>
{
    Console.WriteLine($"Handler for key '{e.Key}' failed: {e.Exception}");
};

ConsoleKeyDispatcher.BindExitHandler();

ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => Console.WriteLine("Hello, World!"), "Print Hello, World!");

ConsoleKeyDispatcher.BindHandler(ConsoleKey.B, () => Console.WriteLine(DateTime.Now), "Print DateTime.Now");

ConsoleKeyDispatcher.BindHandler(ConsoleKey.C, () =>
{
    Console.Clear();
}, "Console Clear");

ConsoleKeyDispatcher.BindAsyncHandler(ConsoleKey.D, async () =>
{
    await Task.Delay(1000);
    Console.WriteLine("Async operation completed after 1 second.");
}, "Async Operation");

ConsoleKeyDispatcher.BindHandler(
    ConsoleKey.E,
    () => throw new InvalidOperationException("Something went wrong."),
    "Throw Exception");

ConsoleKeyDispatcher.BindAsyncHandler(
    ConsoleKey.F,
    async () =>
    {
        await Task.Delay(100);
        throw new TimeoutException("Async operation timed out.");
    },
    "Throw Async Exception");

if (ConsoleKeyDispatcher.CanReadKeys is false)
{
    Console.WriteLine("Key input is not available (e.g. nohup or redirected input). Exiting.");
    return;
}

Console.WriteLine("Press 'H' for help. Press 'Escape' to exit.");
ConsoleKeyDispatcher.KeepDispatching();
```

## 등록된 핸들러 목록 조회

`HandlerNames`는 `(ConsoleKey key, string? name)` 튜플을 열거합니다. 같은 정보를 사람이 읽기 좋은 테이블이나 JSON 문자열로 받을 수도 있습니다.

아래 예시의 출력은 모두 다음과 같이 핸들러를 등록했을 때의 결과입니다. 두 형식 모두 등록 순서를 보장하지 않습니다.

```csharp
ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => Console.WriteLine("Hello, World!"), "Print Hello, World!");
ConsoleKeyDispatcher.BindAsyncHandler(ConsoleKey.C, () => Task.CompletedTask, "Async Operation");
ConsoleKeyDispatcher.BindExitHandler();
```

### 테이블 형식 출력

`GetTableDescriptions()`는 핸들러 목록을 테이블 문자열로 반환합니다. 키 열을 가장 긴 키 이름에 맞춰 정렬하며, 이름 없이 등록한 핸들러의 이름은 `-`로 표시합니다.

```csharp
Console.WriteLine(ConsoleKeyDispatcher.GetTableDescriptions());
```

```
KEY     NAME
A       Print Hello, World!
C       Async Operation
Escape  Exit Handler
```

`colorKeys: true`를 넘기면 각 행의 키 이름이 ANSI 이스케이프 시퀀스로 밝은 파란색(bright blue)이 됩니다. 출력이 파일이나 파이프로 리디렉션되면 이스케이프 문자가 그대로 남으므로 콘솔에 직접 출력할 때만 사용하세요.
`BindHelpHandler`로 등록한 도움말 키는 출력이 리디렉션되지 않았고 [`NO_COLOR`](https://no-color.org) 환경 변수가 없을 때 자동으로 키를 밝은 파란색으로 출력합니다.

```csharp
Console.WriteLine(ConsoleKeyDispatcher.GetTableDescriptions(colorKeys: true));
```

### JSON 형식 출력

`GetJsonDescriptions()`는 핸들러 목록을 JSON 문자열로 반환합니다. `Handlers` 배열 안에는 핸들러마다 `Key`(키 이름)와 `Name`(핸들러 이름)을 가지는 객체가 들어가며, 이름 없이 등록한 핸들러의 `Name`은 `null`입니다.

```csharp
// 기본값은 들여쓰기 출력입니다.
Console.WriteLine(ConsoleKeyDispatcher.GetJsonDescriptions());

// 한 줄로 받고 싶다면 indented: false를 사용합니다.
Console.WriteLine(ConsoleKeyDispatcher.GetJsonDescriptions(indented: false));
```

기본 호출의 출력은 다음과 같습니다.

```json
{
  "Handlers": [
    {
      "Key": "A",
      "Name": "Print Hello, World!"
    },
    {
      "Key": "C",
      "Name": "Async Operation"
    },
    {
      "Key": "Escape",
      "Name": "Exit Handler"
    }
  ]
}
```

정렬된 결과가 필요하다면 역직렬화 후 직접 정렬해서 사용하세요.

### 도움말 키 등록

`BindHelpHandler`는 등록된 핸들러 목록을 콘솔에 출력하는 핸들러를 등록합니다. `BindExitHandler`처럼 키만 지정하면 되고, 기본 키는 `H`입니다.
출력 형식은 `DescriptionFormat`으로 고르며, 기본값은 위의 테이블(`DescriptionFormat.Table`)입니다. `DescriptionFormat.Json`을 고르면 들여쓰기된 JSON이 출력됩니다.

```csharp
// H 키를 누르면 등록된 핸들러 목록이 테이블로 출력됩니다.
ConsoleKeyDispatcher.BindHelpHandler();

// 키와 출력 형식을 바꿀 수도 있습니다.
ConsoleKeyDispatcher.BindHelpHandler(ConsoleKey.F1, DescriptionFormat.Json);
```

핸들러 실행 시점에 목록을 조회하므로, `BindHelpHandler`를 먼저 호출하고 나중에 등록한 핸들러도 출력에 포함됩니다.

## 백그라운드 디스패칭

`StartBackgroundDispatching()`은 `ConsoleKeyDispatcher`라는 이름의 백그라운드 스레드에서 `KeepDispatching()`을 실행합니다.
백그라운드 스레드이므로 메인 스레드가 끝나면 디스패칭도 함께 종료되며, 종료 키 입력까지 기다리려면 `JoinBackgroundDispatching()`을 호출합니다.

```csharp
ConsoleKeyDispatcher.BindExitHandler();
ConsoleKeyDispatcher.BindHandler(ConsoleKey.A, () => Console.WriteLine("Hello, World!"), "Print Hello, World!");

ConsoleKeyDispatcher.StartBackgroundDispatching();

// 디스패칭과 동시에 다른 작업을 수행합니다.
DoOtherWork();

// ESC 입력으로 디스패칭이 종료될 때까지 기다립니다.
ConsoleKeyDispatcher.JoinBackgroundDispatching();
```

이전에 시작한 백그라운드 디스패칭이 아직 실행 중일 때 다시 `StartBackgroundDispatching()`을 호출하면 `InvalidOperationException`이 발생합니다.

## 키 입력을 읽을 수 없는 환경

`nohup`으로 실행하거나, 서비스로 실행하거나, 표준 입력을 파이프·파일로 리디렉션하면 콘솔 키 입력을 읽을 수 없습니다.
이 상태에서 디스패칭을 시도하면 `InvalidOperationException`이 발생하고, 특히 `StartBackgroundDispatching()`으로 실행 중이라면 이 예외를 받아줄 곳이 없어 프로세스가 종료됩니다.

`CanReadKeys`로 미리 검사해서 다른 분기로 처리할 수 있습니다.

```csharp
if (ConsoleKeyDispatcher.CanReadKeys)
{
    ConsoleKeyDispatcher.KeepDispatching();
}
else
{
    // 키 입력 없이 동작하는 분기입니다. 예를 들어 종료 신호를 기다립니다.
    using var exit = new ManualResetEventSlim();
    using var registration = PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
    {
        context.Cancel = true;
        exit.Set();
    });

    exit.Wait();
}
```

## 핸들러 예외 처리

핸들러 내부에서 발생한 예외는 디스패처가 잡아서 `HandlerException` 이벤트로 통지하며, `Dispatch()`, `KeepDispatching()`, `KeepDispatchingAsync()`를 호출한 쪽으로는 전파되지 않습니다.
덕분에 핸들러 하나가 실패해도 디스패칭 루프는 중단되지 않지만, **`HandlerException`을 구독하지 않으면 예외가 아무 흔적 없이 사라지므로 반드시 구독하는 것을 권장합니다.**

```csharp
ConsoleKeyDispatcher.HandlerException += (sender, e) =>
{
    // e.Key: 예외가 발생한 핸들러에 대응하는 키
    // e.Exception: 발생한 예외
    Console.WriteLine($"Handler for key '{e.Key}' failed: {e.Exception}");
};

ConsoleKeyDispatcher.BindHandler(ConsoleKey.D, () =>
{
    throw new InvalidOperationException("Something went wrong.");
}, "Throw Exception");

ConsoleKeyDispatcher.BindAsyncHandler(ConsoleKey.E, async () =>
{
    await Task.Delay(100);
    throw new TimeoutException("Async operation timed out.");
}, "Throw Async Exception");
```

`D` 키를 누르면 핸들러가 던진 `InvalidOperationException`이, `E` 키를 누르면 비동기 핸들러가 던진 `TimeoutException`이 위 이벤트로 전달되고, 디스패칭 루프는 그대로 계속 동작합니다.

> [!NOTE]
> `HandlerException` 이벤트 구독자 자체에서 발생한 예외는 디스패처가 잡지 않고 호출자에게 전파됩니다.
> 특히 `StartBackgroundDispatching()`으로 실행 중인 경우 이 예외를 받아줄 곳이 없어 프로세스가 종료될 수 있으므로, 구독자 안에서는 예외가 발생하지 않도록 주의하세요.

## 라이선스

MIT License
