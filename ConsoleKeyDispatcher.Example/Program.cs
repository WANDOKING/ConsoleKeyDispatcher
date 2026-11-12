namespace ConsoleKeyDispatcher.Example;

using ConsoleKeyUtils;

internal class Program
{
    private static void Main(string[] args)
    {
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
    }
}
