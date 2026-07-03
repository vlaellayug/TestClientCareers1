namespace Ph.Modules.Events.Umbraco
{
    /// <summary>
    /// Represents the attendance mode of an event.
    /// </summary>
    public enum EventAttendanceMode
    {
        /// <summary>
        /// The attendance mode is not specified. This is the default value.
        /// </summary>
        NotSpecified = 0,

        /// <summary>
        /// The event is attended in person.
        /// </summary>
        InPerson = 1,

        /// <summary>
        /// The event is attended online.
        /// </summary>
        Online = 2,
    }
}
