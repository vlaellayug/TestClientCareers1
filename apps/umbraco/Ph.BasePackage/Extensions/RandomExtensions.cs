namespace Ph.BasePackage.Extensions
{
    public static class RandomExtensions
    {
        /// <summary>
        /// Generates a random double within a range
        /// </summary>
        /// <param name="random">The randomizer</param>
        /// <param name="minValue">The min value</param>
        /// <param name="maxValue">The max value</param>
        /// <returns></returns>
        public static double NextDouble(this Random random, double minValue, double maxValue)
        {
            return random.NextDouble() * (maxValue - minValue) + minValue;
        }
    }
}
