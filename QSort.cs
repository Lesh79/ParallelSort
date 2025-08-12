namespace ParallelSort;

public static class QSort
{
    public static T[] ParallelQuickSort<T>(
        T[] array,
        IComparer<T>? comparer = null,
        int? maxDegreeOfParallelism = null,
        int minParallelPartitionSize = 32_768,
        int insertionSortThreshold = 24
    )
    {
        if (array == null) throw new ArgumentNullException(nameof(array));
        comparer ??= Comparer<T>.Default;
        if (array.Length <= 1) return array;

        int dop = Math.Max(1, maxDegreeOfParallelism ?? Environment.ProcessorCount);
        int maxParallelDepth = (int)Math.Log2(dop);

        QuickSort(array, 0, array.Length - 1, comparer, maxParallelDepth,
            minParallelPartitionSize, insertionSortThreshold);

        return array;
    }

    private static void QuickSort<T>(
        T[] a, int left, int right, IComparer<T> cmp,
        int depthLeft, int minParallelSize, int insThreshold)
    {
        while (left < right)
        {
            if (right - left + 1 <= insThreshold)
            {
                InsertionSort(a, left, right, cmp);
                return;
            }

            int pivotIndex = MedianOfThree(a, left, right, cmp);
            int p = Partition(a, left, right, pivotIndex, cmp);

            int leftSize = p - 1 - left + 1;
            int rightSize = right - (p + 1) + 1;

            int smallL, smallR, bigL, bigR;
            if (leftSize < rightSize)
            {
                smallL = left;
                smallR = p - 1;
                bigL = p + 1;
                bigR = right;
            }
            else
            {
                smallL = p + 1;
                smallR = right;
                bigL = left;
                bigR = p - 1;
            }

            Task? t = null;
            if (depthLeft > 0 && (bigR - bigL + 1) >= minParallelSize)
            {
                int d = depthLeft - 1;
                t = Task.Run(() =>
                    QuickSort(a, bigL, bigR, cmp, d, minParallelSize, insThreshold));
            }

            if (smallL < smallR)
                QuickSort(a, smallL, smallR, cmp, depthLeft, minParallelSize, insThreshold);

            if (t != null) t.Wait();

            if (t == null)
            {
                left = bigL;
                right = bigR;
            }
            else return;
        }
    }

    private static void InsertionSort<T>(T[] a, int left, int right, IComparer<T> cmp)
    {
        for (int i = left + 1; i <= right; i++)
        {
            T key = a[i];
            int j = i - 1;
            while (j >= left && cmp.Compare(a[j], key) > 0)
            {
                a[j + 1] = a[j];
                j--;
            }

            a[j + 1] = key;
        }
    }

    private static int MedianOfThree<T>(T[] a, int left, int right, IComparer<T> cmp)
    {
        int mid = left + ((right - left) >> 1);

        if (cmp.Compare(a[left], a[mid]) > 0) Swap(a, left, mid);
        if (cmp.Compare(a[left], a[right]) > 0) Swap(a, left, right);
        if (cmp.Compare(a[mid], a[right]) > 0) Swap(a, mid, right);

        return mid;
    }

    private static int Partition<T>(T[] a, int left, int right, int pivotIndex, IComparer<T> cmp)
    {
        T pivot = a[pivotIndex];
        Swap(a, pivotIndex, right);
        int i = left;

        for (int j = left; j < right; j++)
        {
            if (cmp.Compare(a[j], pivot) <= 0)
            {
                Swap(a, i, j);
                i++;
            }
        }

        Swap(a, i, right);
        return i;
    }

    private static void Swap<T>(T[] a, int i, int j)
    {
        if (i == j) return;
        (a[i], a[j]) = (a[j], a[i]);
    }
}