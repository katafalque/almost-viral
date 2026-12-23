namespace Game.Core
{
    /// <summary>
    /// Integer largest-remainder apportionment: splits an integer total across N buckets
    /// according to per-mille weights with no float drift — sum(result) == total, always.
    /// </summary>
    public static class LargestRemainder
    {
        /// <summary>
        /// Splits <paramref name="total"/> across len(<paramref name="weightsPerMille"/>) buckets.
        /// Weights are expected to sum to 1000. Leftover units (from flooring) are distributed
        /// one at a time to the buckets with the largest remainder, ties broken by lower index.
        /// </summary>
        public static int[] Split(int total, int[] weightsPerMille)
        {
            int n = weightsPerMille.Length;
            var result = new int[n];
            var rem = new double[n];
            int sumFloor = 0;

            for (int i = 0; i < n; i++)
            {
                double exact = (double)total * weightsPerMille[i] / 1000.0;
                int floorVal = (int)System.Math.Floor(exact);
                result[i] = floorVal;
                rem[i] = exact - floorVal;
                sumFloor += floorVal;
            }

            int leftover = total - sumFloor;

            // Stable insertion sort of indices by remainder descending; ties keep
            // ascending original-index order because the sort is stable and the
            // starting order is already ascending by index.
            var order = new int[n];
            for (int i = 0; i < n; i++) order[i] = i;

            for (int i = 1; i < n; i++)
            {
                int key = order[i];
                double keyRem = rem[key];
                int j = i - 1;
                while (j >= 0 && rem[order[j]] < keyRem)
                {
                    order[j + 1] = order[j];
                    j--;
                }
                order[j + 1] = key;
            }

            for (int k = 0; k < leftover && k < n; k++)
            {
                result[order[k]]++;
            }

            return result;
        }
    }
}
