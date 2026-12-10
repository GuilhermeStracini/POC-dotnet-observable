using POCDotNetObservable.Basic;
using POCDotNetObservable.Pitfalls;
using POCDotNetObservable.Reactive;

namespace POCDotNetObservable;

internal static class Program
{
    /// <summary>
    /// Main entry point of the application. Runs each demo in turn.
    /// </summary>
    public static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var output = Console.Out;

        BasicDemo.Run(output);
        ReactiveDemo.Run(output);
        PitfallsDemo.Run(output);
    }
}
