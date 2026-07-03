namespace Ph.BasePackage.Configuration
{
    /// <summary>
    /// Represents the different providers that can be used to handle job applications.
    /// </summary>
    public enum ApplicationFormProvider
    {
        /// <summary>
        /// No application form provider is set
        /// </summary>
        None = 0,

        /// <summary>
        /// Mock ATS demo form provider is set
        /// </summary>
        FakeAts = 1,

        /// <summary>
        /// Workday custom forms are used to handle job applications
        /// </summary>
        Workday = 2,

        /// <summary>
        /// Greenhouse custom forms are used to handle job applications
        /// </summary>
        Greenhouse = 3,

        /// <summary>
        /// SAP SucccessFactors custom forms are used to handle job applications
        /// </summary>
        SuccessFactors = 4,

        /// <summary>
        /// Ashby custom forms are used to handle job applications
        /// </summary>
        Ashby = 5,

        /// <summary>
        /// iCIMS custom forms are used to handle job applications
        /// </summary>
        Icims = 6
    }
}
