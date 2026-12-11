namespace ConsoleKeyDispatcher.Example;

internal class Program
{
    private static void Main(string[] args)
    {
        KeyDispatcher.BindHelpHandler();

        KeyDispatcher.KeyNotRegistered += (sender, e) =>
        {
            Console.WriteLine($"Key '{e.Key}' is not registered. Press 'H' for help.");
        };

        KeyDispatcher.HandlerException += (sender, e) =>
        {
            Console.WriteLine($"Handler for key '{e.Key}' failed: {e.Exception}");
        };

        KeyDispatcher.BindExitHandler();

        KeyDispatcher.BindHandler(ConsoleKey.A, () => Console.WriteLine("Hello, World!"), "Print Hello, World!");

        KeyDispatcher.BindHandler(ConsoleKey.B, () => Console.WriteLine(DateTime.Now), "Print DateTime.Now");

        KeyDispatcher.BindHandler(ConsoleKey.C, () =>
        {
            Console.Clear();
        }, "Console Clear");

        KeyDispatcher.BindAsyncHandler(ConsoleKey.D, async () =>
        {
            await Task.Delay(1000);
            Console.WriteLine("Async operation completed after 1 second.");
        }, "Async Operation");

        KeyDispatcher.BindHandler(
            ConsoleKey.E,
            () => throw new InvalidOperationException("Something went wrong."),
            "Throw Exception");

        KeyDispatcher.BindAsyncHandler(
            ConsoleKey.F,
            async () =>
            {
                await Task.Delay(100);
                throw new TimeoutException("Async operation timed out.");
            },
            "Throw Async Exception");

        if (KeyDispatcher.CanReadKeys is false)
        {
            Console.WriteLine("Key input is not available (e.g. nohup or redirected input). Exiting.");
            return;
        }

        Console.WriteLine("Press 'H' for help. Press 'Escape' to exit.");
        KeyDispatcher.KeepDispatching();
    }
}
