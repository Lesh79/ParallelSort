using System.Collections.Concurrent;
using ParallelSort;

namespace Test_Qsort;

[TestFixture]
public class QSortTests
{
    [Test]
    public void Ints_DefaultComparer_Equals_Sort()
    {
        var rnd = new Random(42);
        var a = Enumerable.Range(-500, 1000).OrderBy(_ => rnd.Next()).ToArray();
        var expected = (int[])a.Clone();
        Array.Sort(expected);

        QSort.ParallelQuickSort(a);

        Assert.That(a, Is.EqualTo(expected));
    }

    [Test]
    public void Words_ByLength_Equals_Sort()
    {
        var words = new[] { "pear", "apple", "banana", "kiwi", "plum", "fig", "grape" };
        var cmp = Comparer<string>.Create((x, y) => x.Length.CompareTo(y.Length));

        var expected = (string[])words.Clone();
        Array.Sort(expected, cmp);

        QSort.ParallelQuickSort(words, cmp, maxDegreeOfParallelism: 4, minParallelPartitionSize: 2);

        Assert.That(words, Is.EqualTo(expected));
    }

    [Test]
    public void Parallelism_Is_Used()
    {
        if (Environment.ProcessorCount < 2)
            Assert.Ignore("Одноядерная машина — параллельность не проверяем.");

        var rnd = new Random(79);
        var arr = Enumerable.Range(0, 20_000).Select(_ => rnd.Next()).ToArray();

        int inFlight = 0, maxInFlight = 0;
        var threads = new ConcurrentDictionary<int, byte>();

        var cmp = Comparer<int>.Create((x, y) =>
        {
            int now = Interlocked.Increment(ref inFlight);
            int snap;
            while (now > (snap = Volatile.Read(ref maxInFlight)))
                Interlocked.CompareExchange(ref maxInFlight, now, snap);

            Thread.SpinWait(2_000);

            threads.TryAdd(Environment.CurrentManagedThreadId, 0);

            int res = x.CompareTo(y);
            Interlocked.Decrement(ref inFlight);
            return res;
        });

        QSort.ParallelQuickSort(
            arr, cmp,
            maxDegreeOfParallelism: Math.Max(2, Environment.ProcessorCount),
            minParallelPartitionSize: 1_024,  
            insertionSortThreshold: 16
        );

        Assert.That(maxInFlight, Is.GreaterThan(1), "Сравнения не перекрывались.");
        Assert.That(threads.Count, Is.GreaterThan(1), "Работал только один поток.");
        Assert.That(arr, Is.Ordered);
    }
}
