using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace POCDotNetObservable.Reactive;

/// <summary>
/// Demo 2: the same ideas using Rx.NET (System.Reactive) — <see cref="Subject{T}"/>,
/// its stateful siblings, LINQ operators and <see cref="Observable.Create{TResult}(Func{IObserver{TResult}, IDisposable})"/>.
/// </summary>
public static class ReactiveDemo
{
    /// <summary>
    /// Runs all the Rx examples.
    /// </summary>
    /// <param name="output">Where to write the demo output.</param>
    public static void Run(TextWriter output)
    {
        output.WriteLine("=== 2. Rx.NET (System.Reactive) ===");
        SubjectWithOperators(output);
        BehaviorAndReplaySubjects(output);
        CustomObservable(output);
        output.WriteLine();
    }

    /// <summary>
    /// A <see cref="Subject{T}"/> is both an <see cref="IObserver{T}"/> (you push into it)
    /// and an <see cref="IObservable{T}"/> (others subscribe to it). LINQ operators build
    /// new observables on top of it.
    /// </summary>
    /// <param name="output">Where to write the demo output.</param>
    /// <returns>The values received by the filtered subscriber.</returns>
    public static IReadOnlyList<string> SubjectWithOperators(TextWriter output)
    {
        output.WriteLine("--- Subject<T> + LINQ operators ---");
        var received = new List<string>();

        using var orders = new Subject<decimal>();
        using var subscriptions = new CompositeDisposable(
            orders
                .Where(amount => amount >= 100m)
                .Select(amount => $"big order: {amount:0.00}")
                .Subscribe(
                    message =>
                    {
                        received.Add(message);
                        output.WriteLine(message);
                    },
                    () => output.WriteLine("orders completed")
                ),
            orders
                .Buffer(3)
                .Subscribe(batch =>
                    output.WriteLine($"batch of {batch.Count}, total {batch.Sum():0.00}")
                )
        );

        orders.OnNext(25m);
        orders.OnNext(150m);
        orders.OnNext(80m);

        // Disposing a single subscription unsubscribes only that observer.
        var late = orders.Subscribe(amount => output.WriteLine($"late subscriber saw {amount}"));
        orders.OnNext(300m);
        late.Dispose();

        orders.OnNext(99m);
        orders.OnCompleted();
        return received;
    }

    /// <summary>
    /// <see cref="BehaviorSubject{T}"/> replays its current value to new subscribers;
    /// <see cref="ReplaySubject{T}"/> replays a buffer of past values.
    /// </summary>
    /// <param name="output">Where to write the demo output.</param>
    /// <returns>What a late subscriber received from each subject.</returns>
    public static (int Behavior, IReadOnlyList<int> Replay) BehaviorAndReplaySubjects(
        TextWriter output
    )
    {
        output.WriteLine("--- BehaviorSubject<T> / ReplaySubject<T> ---");

        using var status = new BehaviorSubject<int>(0);
        status.OnNext(1);
        status.OnNext(2);
        var behaviorValue = -1;
        using (status.Subscribe(v => behaviorValue = v))
        {
            output.WriteLine($"late BehaviorSubject subscriber got current value {behaviorValue}");
        }

        using var history = new ReplaySubject<int>(bufferSize: 2);
        history.OnNext(1);
        history.OnNext(2);
        history.OnNext(3);
        var replayed = new List<int>();
        using (history.Subscribe(replayed.Add))
        {
            output.WriteLine(
                $"late ReplaySubject(2) subscriber got [{string.Join(", ", replayed)}]"
            );
        }

        return (behaviorValue, replayed);
    }

    /// <summary>
    /// Builds an observable with <c>Observable.Create</c>; the returned disposable
    /// runs when the subscriber unsubscribes, which is where resources are released.
    /// </summary>
    /// <param name="output">Where to write the demo output.</param>
    /// <returns>The values received and whether the cleanup ran.</returns>
    public static (IReadOnlyList<int> Values, bool CleanedUp) CustomObservable(TextWriter output)
    {
        output.WriteLine("--- Observable.Create ---");
        var cleanedUp = false;
        var values = new List<int>();

        var countdown = Observable.Create<int>(observer =>
        {
            for (var i = 3; i > 0; i--)
            {
                observer.OnNext(i);
            }

            observer.OnCompleted();
            return Disposable.Create(() =>
            {
                cleanedUp = true;
                output.WriteLine("countdown resources released");
            });
        });

        using (
            countdown.Subscribe(
                v =>
                {
                    values.Add(v);
                    output.WriteLine($"countdown {v}");
                },
                () => output.WriteLine("lift-off")
            )
        ) { }

        return (values, cleanedUp);
    }
}
