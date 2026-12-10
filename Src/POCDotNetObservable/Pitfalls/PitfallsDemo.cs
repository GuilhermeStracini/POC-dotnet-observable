using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace POCDotNetObservable.Pitfalls;

/// <summary>
/// Demo 3: behaviours that commonly surprise people when using observables.
/// Each method returns what happened so the tests can pin the behaviour down.
/// </summary>
public static class PitfallsDemo
{
    /// <summary>
    /// Runs all pitfall examples.
    /// </summary>
    /// <param name="output">Where to write the demo output.</param>
    public static void Run(TextWriter output)
    {
        output.WriteLine("=== 3. Pitfalls ===");

        var missed = HotSubjectLateSubscriber();
        output.WriteLine(
            $"[hot] late subscriber to a Subject only saw [{string.Join(", ", missed)}] — earlier values are gone"
        );

        var (plain, shared) = ColdObservableSideEffects();
        output.WriteLine(
            $"[cold] 2 subscribers ran the 'expensive' source {plain} times; with Publish().RefCount(): {shared}"
        );

        var (whileSubscribed, afterGc) = ForgottenSubscriptionKeepsObserverAlive();
        output.WriteLine(
            $"[leak] undisposed subscription: observer got {whileSubscribed} values and is still alive after GC: {afterGc}"
        );

        var afterError = ErrorTerminatesSequence();
        output.WriteLine(
            $"[error] after OnError the subject ignored further values; observer got {afterError} values"
        );

        var unhandled = UnhandledOnErrorThrows();
        output.WriteLine(
            $"[error] Subscribe(onNext) without onError rethrows on the producer: {unhandled}"
        );

        var producerSawException = ObserverExceptionReachesProducer();
        output.WriteLine(
            $"[sync] an exception in a subscriber surfaced in the producer's OnNext call: {producerSawException}"
        );
        output.WriteLine();
    }

    /// <summary>
    /// Subjects are hot: values pushed before a subscription exists are not replayed.
    /// </summary>
    /// <returns>The values seen by a subscriber that joined after the first two.</returns>
    public static IReadOnlyList<int> HotSubjectLateSubscriber()
    {
        using var subject = new Subject<int>();
        subject.OnNext(1);
        subject.OnNext(2);

        var seen = new List<int>();
        using (subject.Subscribe(seen.Add))
        {
            subject.OnNext(3);
        }

        return seen;
    }

    /// <summary>
    /// Cold observables re-run their producer for each subscriber. Sharing it with
    /// <c>Publish().RefCount()</c> runs it once.
    /// </summary>
    /// <returns>How often the source ran without and with sharing.</returns>
    public static (int Plain, int Shared) ColdObservableSideEffects()
    {
        using var trigger = new Subject<int>();

        var plainRuns = 0;
        var plain = trigger.Select(v => Expensive(v, ref plainRuns));
        using (plain.Subscribe(_ => { }))
        using (plain.Subscribe(_ => { }))
        {
            trigger.OnNext(1);
        }

        var sharedRuns = 0;
        var shared = trigger.Select(v => Expensive(v, ref sharedRuns)).Publish().RefCount();
        using (shared.Subscribe(_ => { }))
        using (shared.Subscribe(_ => { }))
        {
            trigger.OnNext(1);
        }

        return (plainRuns, sharedRuns);

        static int Expensive(int value, ref int runs)
        {
            runs++; // stands in for an HTTP call, DB query, etc.
            return value;
        }
    }

    /// <summary>
    /// A subscription that is never disposed keeps the observer reachable from the
    /// source, so it keeps receiving values and cannot be garbage-collected
    /// (the classic event-handler memory leak).
    /// </summary>
    /// <returns>Values received and whether the observer survived a full GC.</returns>
    public static (int Received, bool AliveAfterGc) ForgottenSubscriptionKeepsObserverAlive()
    {
        using var source = new Subject<int>();
        var (weak, counter) = SubscribeAndForget(source);

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        source.OnNext(1);
        source.OnNext(2);
        return (counter.Count, weak.IsAlive);
    }

    /// <summary>
    /// <c>OnError</c> is terminal: after it, a subject drops further <c>OnNext</c> calls.
    /// </summary>
    /// <returns>The number of values received in total.</returns>
    public static int ErrorTerminatesSequence()
    {
        using var subject = new Subject<int>();
        var received = 0;
        using var _ = subject.Subscribe(_ => received++, _ => { });

        subject.OnNext(1);
        subject.OnError(new InvalidOperationException("sensor offline"));
        subject.OnNext(2); // silently ignored
        return received;
    }

    /// <summary>
    /// Subscribing without an <c>onError</c> handler means an error is rethrown —
    /// on whatever thread called <c>OnError</c>, i.e. the producer.
    /// </summary>
    /// <returns><c>true</c> if the producer's call threw.</returns>
    public static bool UnhandledOnErrorThrows()
    {
        using var subject = new Subject<int>();
        using var _ = subject.Subscribe(_ => { });
        try
        {
            subject.OnError(new InvalidOperationException("nobody handles me"));
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    /// <summary>
    /// Notifications are synchronous by default: an exception thrown inside one
    /// subscriber propagates back into the producer's <c>OnNext</c> call and other
    /// subscribers after it are not notified.
    /// </summary>
    /// <returns><c>true</c> if the producer observed the subscriber's exception.</returns>
    public static bool ObserverExceptionReachesProducer()
    {
        using var subject = new Subject<int>();
        using var faulty = subject.Subscribe(_ => throw new InvalidOperationException("boom"));
        try
        {
            subject.OnNext(1);
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    private static (WeakReference Weak, Counter Counter) SubscribeAndForget(IObservable<int> source)
    {
        var observer = new LeakyObserver();
        // The subscription token is dropped on the floor — nobody can ever dispose it.
        source.Subscribe(observer.OnValue);
        return (new WeakReference(observer), observer.Counter);
    }

    private sealed class Counter
    {
        public int Count { get; set; }
    }

    private sealed class LeakyObserver
    {
        public Counter Counter { get; } = new();

        public void OnValue(int value) => Counter.Count++;
    }
}
