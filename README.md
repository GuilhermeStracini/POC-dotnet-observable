# POC .NET Observable

🔬 A proof of concept for experimenting with `IObservable<T>` / `IObserver<T>` (the Observer design pattern) in .NET, both with the base class library alone and with [Rx.NET (System.Reactive)](https://github.com/dotnet/reactive).

## Scope

The PoC is a small console app with three demos, each backed by unit tests that pin the behaviour down:

| # | Demo | Where | What it shows |
|---|------|-------|---------------|
| 1 | Plain BCL observer pattern | [`Src/POCDotNetObservable/Basic`](Src/POCDotNetObservable/Basic) | A hand-written `IObservable<Temperature>` provider (`TemperatureMonitor`) and `IObserver<Temperature>` (`TemperatureReporter`). Subscribing, unsubscribing by disposing the token, `OnNext` / `OnError` / `OnCompleted`, and late subscribers after completion. |
| 2 | Rx.NET | [`Src/POCDotNetObservable/Reactive`](Src/POCDotNetObservable/Reactive) | `Subject<T>` with LINQ operators (`Where`, `Select`, `Buffer`), `CompositeDisposable`, `BehaviorSubject<T>`, `ReplaySubject<T>` and `Observable.Create` with cleanup on dispose. |
| 3 | Pitfalls | [`Src/POCDotNetObservable/Pitfalls`](Src/POCDotNetObservable/Pitfalls) | Hot vs cold sequences, side effects re-running per subscriber, leaks from undisposed subscriptions, terminal errors, unhandled `OnError`, and exceptions travelling back into the producer. |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)

### Running

```bash
dotnet run --project Src/POCDotNetObservable
```

Sample output (trimmed):

```text
=== 1. Plain IObservable<T> / IObserver<T> (no Rx) ===
observers: 2
[kitchen] 20.5 °C
[garage] 20.5 °C
...
[garage] unsubscribed
observers: 1
[kitchen] 22.3 °C
[kitchen] completed
kitchen received 3, garage received 2

=== 3. Pitfalls ===
[hot] late subscriber to a Subject only saw [3] — earlier values are gone
[cold] 2 subscribers ran the 'expensive' source 2 times; with Publish().RefCount(): 1
[leak] undisposed subscription: observer got 2 values and is still alive after GC: True
...
```

### Tests

```bash
dotnet test
```

## Learnings

### The pattern itself

- **Two interfaces, three notifications.** `IObservable<T>.Subscribe` returns an `IDisposable`; the observer receives zero or more `OnNext` calls followed by at most one of `OnError` or `OnCompleted`. After a terminal notification nothing else may be sent.
- **Unsubscribing is disposing.** There is no `Unsubscribe` method on the interfaces — the token returned by `Subscribe` is the only handle. Make `Dispose` idempotent (`TemperatureMonitor` uses `Interlocked.Exchange`).
- **Notify a snapshot of observers.** An observer may unsubscribe itself (or others) from inside `OnNext`. Iterating the live list throws `InvalidOperationException: Collection was modified`; copying it under a lock first avoids that and keeps the provider thread-safe.
- **Decide what late subscribers get.** A provider that has already completed should call `OnCompleted` on new observers immediately rather than registering them and never calling them.
- **Hand-rolling is fine for learning, not for production.** The contract has many sharp edges (serialised notifications, terminal state, reentrancy). Rx's `Subject<T>` and `Observable.Create` handle them for you, which is why the Rx docs advise against implementing `IObservable<T>` directly.

### Rx.NET

- `Subject<T>` is both an observer and an observable — a bridge from imperative code (`OnNext(x)`) to the reactive world.
- `BehaviorSubject<T>` always has a current value and gives it to new subscribers; `ReplaySubject<T>` replays a buffer of past values; plain `Subject<T>` replays nothing.
- Operators (`Where`, `Select`, `Buffer`, …) build new observables; nothing runs until something subscribes.
- `Observable.Create` returns a disposable that runs on unsubscribe — that is where resources (timers, sockets, handlers) are released.
- `CompositeDisposable` groups subscriptions so they can be torn down together.

### Pitfalls (when *not* to reach for observables)

- **Hot sequences drop values.** Anything pushed into a `Subject<T>` before a subscription exists is gone. Use `ReplaySubject` / `BehaviorSubject` if late subscribers need state.
- **Cold sequences repeat work.** Each subscription to a cold observable runs the pipeline again. Two subscribers ⇒ two HTTP calls. Share with `Publish().RefCount()` (or `Replay`) when that matters.
- **Forgotten subscriptions leak.** The source holds a reference to the observer for as long as the subscription is alive; dropping the token means it can never be disposed, so the observer is never collected — the same leak as forgotten `event +=` handlers.
- **Errors are terminal.** After `OnError` the sequence is dead; later `OnNext` calls are silently ignored. Retry/resubscribe logic must be explicit (`Retry`, `Catch`).
- **No `onError` handler means a rethrow — on the producer.** `Subscribe(onNext)` without an error handler rethrows the exception from whichever code called `OnError`.
- **Notifications are synchronous by default.** An exception thrown in one subscriber bubbles up into the producer's `OnNext` call and the remaining subscribers are not notified. Introduce schedulers (`ObserveOn`) or catch inside subscribers deliberately.
- **Harder to debug and reason about.** Stack traces are deep and control flow is inverted. For a simple request/response or a single async value, `Task<T>` / `IAsyncEnumerable<T>` is usually the clearer choice.

## Resources

- [.NET API reference for `IObservable<T>`](https://learn.microsoft.com/en-us/dotnet/api/system.iobservable-1?view=net-10.0)
- [Observer design pattern – Microsoft Docs](https://learn.microsoft.com/en-us/dotnet/standard/events/observer-design-pattern)
- [CodeProject – Observer C# pattern with IObservable and IObserver](https://www.codeproject.com/Tips/872481/Observer-Csharp-Pattern-with-IObservable-and-IObse)
- [Intro to Rx – Creating observable sequences](https://introtorx.com/chapters/creating-observable-sequences)
- [HackerNoon – Guide to observer design pattern in .NET](https://hackernoon.com/an-essential-guide-to-observer-design-pattern-in-net-c)
- [5 reasons *not* to use observables](https://www.gustavwengel.dk/5-reasons-to-not-use-observables)
- [Gist example from omnibs](https://gist.github.com/omnibs/6b2cbdba2685693448ee6779736a00c2)
- [dotnet/reactive (Rx.NET) on GitHub](https://github.com/dotnet/reactive)
