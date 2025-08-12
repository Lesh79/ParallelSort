using ParallelSort;

var data = new int[] { 5, 1, 9, 2, 6, 3, 7, 8, 4, 0 };
QSort.ParallelQuickSort(data);
Console.WriteLine("ints:   " + string.Join(", ", data));

var words = new[] { "pear", "apple", "banana", "kiwi", "plum" };
QSort.ParallelQuickSort(
    words,
    Comparer<string>.Create((a, b) => a.Length.CompareTo(b.Length))
);
Console.WriteLine("words:  " + string.Join(", ", words));

QSort.ParallelQuickSort(
    data,
    comparer: null,
    maxDegreeOfParallelism: 4,
    minParallelPartitionSize: 50_000,
    insertionSortThreshold: 16
);
Console.WriteLine("ints2:  " + string.Join(", ", data));
