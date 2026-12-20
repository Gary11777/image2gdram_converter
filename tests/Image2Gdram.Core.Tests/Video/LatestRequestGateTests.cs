using System.Collections.Concurrent;
using Image2Gdram.Core.Video;

namespace Image2Gdram.Core.Tests.Video;

public class LatestRequestGateTests
{
    [Fact]
    public void No_request_is_latest_before_the_first_begin()
    {
        var gate = new LatestRequestGate();

        Assert.False(gate.IsLatest(0));
        Assert.False(gate.IsLatest(1));
        Assert.False(gate.IsLatest(-1));
    }

    [Fact]
    public void Only_the_last_begin_request_is_latest()
    {
        var gate = new LatestRequestGate();

        long first = gate.BeginRequest();
        long second = gate.BeginRequest();
        long third = gate.BeginRequest();

        Assert.Equal(1, first);
        Assert.Equal(2, second);
        Assert.Equal(3, third);
        Assert.False(gate.IsLatest(first));
        Assert.False(gate.IsLatest(second));
        Assert.True(gate.IsLatest(third));
    }

    [Fact]
    public void Invalidate_makes_every_outstanding_request_stale()
    {
        var gate = new LatestRequestGate();
        long id = gate.BeginRequest();
        Assert.True(gate.IsLatest(id));

        gate.Invalidate();

        Assert.False(gate.IsLatest(id));
        long next = gate.BeginRequest();
        Assert.True(next > id);
        Assert.True(gate.IsLatest(next));
        Assert.False(gate.IsLatest(id));
    }

    [Fact]
    public void Concurrent_begins_issue_distinct_ids_with_a_single_latest()
    {
        var gate = new LatestRequestGate();
        var ids = new ConcurrentBag<long>();

        Parallel.For(0, 1000, _ => ids.Add(gate.BeginRequest()));

        long[] issued = ids.ToArray();
        Assert.Equal(1000, issued.Distinct().Count());
        long latest = issued.Max();
        Assert.True(gate.IsLatest(latest));
        Assert.Equal(1, issued.Count(gate.IsLatest));
    }
}
