namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents a distance using various common units
    /// </summary>
    public sealed class DistanceValue : IComparable<DistanceValue>
    {
        /// <summary>
        /// Gets the distance in kilometers
        /// </summary>
        public double Kilometers { get; private set; }

        /// <summary>
        /// Gets the distance in meters
        /// </summary>
        public double Meters { get; private set; }

        /// <summary>
        /// Gets the distance in miles
        /// </summary>
        public double Miles { get; private set; }

        /// <summary>
        /// Gets the distance in nautical miles
        /// </summary>
        public double NauticalMiles { get; private set; }

        /// <summary>
        /// Gets the distance in imperial feet
        /// </summary>
        public double Feet { get; private set; }

        /// <summary>
        /// Initialise a new Distance using the base unit of meters
        /// </summary>
        /// <param name="meters">A distance in meters</param>
        public DistanceValue(double meters)
        {
            this.Meters = meters;
            this.Miles = meters * 0.000621371192237334;
            this.Kilometers = meters / 1000;
            this.NauticalMiles = meters * 0.000539956803;
            this.Feet = meters / 3.2808399;
        }

        /// <summary>
        /// Display the distance in a formatted fashion
        /// </summary>
        /// <param name="unit">The unit type to show</param>
        /// <returns>A formatted string</returns>
        public string ToHumanReadableFormat(DistanceUnit unit)
        {
            switch (unit)
            {
                case DistanceUnit.Miles:
                    return string.Format("{0:0,0} miles", this.Miles);

                case DistanceUnit.Kilometers:
                    return string.Format("{0:0,0.0} km", this.Kilometers);

                case DistanceUnit.Meters:
                    return string.Format("{0:0,0.0} meters", this.Meters);

                case DistanceUnit.NauticalMiles:
                    return string.Format("{0:0,0} nautical miles", this.NauticalMiles);

                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Used to compare a distance value to another distance value
        /// </summary>
        /// <param name="that">The value to compare to</param>
        /// <returns>0 if they are equal; -1 if this value is less than the one being compared to; otherwise 1 (indcating that is</returns>
        public int CompareTo(DistanceValue? that)
        {
            if (that == null)
            {
                return 1;
            }

            if (this.Meters == that.Meters)
            {
                return 0;
            }

            if (this.Meters < that.Meters)
            {
                return -1;
            }

            return 1;
        }

        /// <summary>
        /// Gets the distance as a readable string
        /// </summary>
        /// <returns>A string with the human readable distance in Km and Miles</returns>
        public override string ToString()
        {
            if (this.Meters < 1000)
            {
                return String.Format("{0:0,0.0000} meters ({1:0,0.0000} feet)", this.Meters, this.Feet);
            }
            else
            {
                return String.Format("{0:0,0.0000} Km ({1:0,0.0000} miles)", this.Kilometers, this.Miles);
            }
        }
    }
}