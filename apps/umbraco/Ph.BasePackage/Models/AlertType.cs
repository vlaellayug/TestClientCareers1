namespace Ph.BasePackage.Models
{
    /// <summary>
    /// The type of alert that can be add to <see cref="AlertModel"/>
    /// </summary>
	public enum AlertType
    {
        /// <summary>
        /// Information
        /// </summary>
		Info,

        /// <summary>
        /// Success
        /// </summary>
		Success,

        /// <summary>
        /// Warning
        /// </summary>
		Warning,

        /// <summary>
        /// Error
        /// </summary>
		Danger
    }
}