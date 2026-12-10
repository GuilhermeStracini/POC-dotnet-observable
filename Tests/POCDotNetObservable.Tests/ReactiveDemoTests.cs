using FluentAssertions;
using POCDotNetObservable.Reactive;

namespace POCDotNetObservable.Tests;

public class ReactiveDemoTests
{
    [Fact]
    public void SubjectWithOperators_ShouldOnlyPassFilteredAndProjectedValues()
    {
        var received = ReactiveDemo.SubjectWithOperators(TextWriter.Null);

        received.Should().Equal("big order: 150.00", "big order: 300.00");
    }

    [Fact]
    public void SubjectWithOperators_LateSubscriber_ShouldOnlySeeValuesWhileSubscribed()
    {
        using var writer = new StringWriter();

        ReactiveDemo.SubjectWithOperators(writer);

        var output = writer.ToString();
        output.Should().Contain("late subscriber saw 300");
        output.Should().NotContain("late subscriber saw 99");
        output.Should().Contain("orders completed");
    }

    [Fact]
    public void BehaviorAndReplaySubjects_ShouldReplayCurrentAndBufferedValues()
    {
        var (behavior, replay) = ReactiveDemo.BehaviorAndReplaySubjects(TextWriter.Null);

        behavior.Should().Be(2);
        replay.Should().Equal(2, 3);
    }

    [Fact]
    public void CustomObservable_ShouldEmitValuesAndRunCleanup()
    {
        var (values, cleanedUp) = ReactiveDemo.CustomObservable(TextWriter.Null);

        values.Should().Equal(3, 2, 1);
        cleanedUp.Should().BeTrue();
    }
}
