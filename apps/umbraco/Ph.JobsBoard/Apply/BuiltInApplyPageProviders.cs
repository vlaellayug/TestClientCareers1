using Ph.BasePackage.Configuration;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Provides functionality for handling job applications submitted through Workday.
    /// This class is a concrete implementation of <see cref="ApplyPageProviderBase{T}"/>
    /// for the Workday application system.
    /// </summary>
    public sealed class WorkdayApplyPageProvider : ApplyPageProviderBase<WorkdayApplicationPage>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="WorkdayApplyPageProvider"/> class.
        /// </summary>
        /// <param name="siteService">The job board site service, used for site-specific operations.</param>
        public WorkdayApplyPageProvider(IJobBoardSiteService siteService) : base(siteService)
        {
        }

        /// <summary>
        /// Gets the identifier for this provider, indicating it handles Workday applications.
        /// </summary>
        public override ApplicationFormProvider Provider => ApplicationFormProvider.Workday;
    }

    /// <summary>
    /// Provides functionality for handling job applications submitted through Greenhouse.
    /// This class is a concrete implementation of <see cref="ApplyPageProviderBase{T}"/>
    /// for the Greenhouse application system.
    /// </summary>
    public sealed class GreenhouseApplyPageProvider : ApplyPageProviderBase<GreenhouseApplicationPage>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="GreenhouseApplyPageProvider"/> class.
        /// </summary>
        /// <param name="siteService">The job board site service, used for site-specific operations.</param>
        public GreenhouseApplyPageProvider(IJobBoardSiteService siteService) : base(siteService)
        {
        }

        /// <summary>
        /// Gets the identifier for this provider, indicating it handles Greenhouse applications.
        /// </summary>
        public override ApplicationFormProvider Provider => ApplicationFormProvider.Greenhouse;
    }

    /// <summary>
    /// Provides functionality for handling job applications submitted through SAP SuccessFactors.
    /// This class is a concrete implementation of <see cref="ApplyPageProviderBase{T}"/>
    /// for the SuccessFactors application system.
    /// </summary>
    public sealed class SuccessFactorsApplyPageProvider : ApplyPageProviderBase<SuccessFactorsApplicationPage>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SuccessFactorsApplyPageProvider"/> class.
        /// </summary>
        /// <param name="siteService">The job board site service, used for site-specific operations.</param>
        public SuccessFactorsApplyPageProvider(IJobBoardSiteService siteService) : base(siteService)
        {
        }

        /// <summary>
        /// Gets the identifier for this provider, indicating it handles SuccessFactors applications.
        /// </summary>
        public override ApplicationFormProvider Provider => ApplicationFormProvider.SuccessFactors;
    }

    /// <summary>
    /// Provides functionality for handling job applications submitted through Ashby.
    /// This class is a concrete implementation of <see cref="ApplyPageProviderBase{T}"/>
    /// for the Ashby application system.
    /// </summary>
    public sealed class AshbyApplyPageProvider : ApplyPageProviderBase<AshbyApplicationPage>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AshbyApplyPageProvider"/> class.
        /// </summary>
        /// <param name="siteService">The job board site service, used for site-specific operations.</param>
        public AshbyApplyPageProvider(IJobBoardSiteService siteService) : base(siteService)
        {
        }

        /// <summary>
        /// Gets the identifier for this provider, indicating it handles Ashby applications.
        /// </summary>
        public override ApplicationFormProvider Provider => ApplicationFormProvider.Ashby;
    }

    /// <summary>
    /// Provides a mock implementation for handling job applications, typically used for testing or development.
    /// This class is a concrete implementation of <see cref="ApplyPageProviderBase{T}"/>
    /// for a simulated or fake Applicant Tracking System (ATS).
    /// </summary>
    public sealed class MockApplyPageProvider : ApplyPageProviderBase<MockApplicationPage>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MockApplyPageProvider"/> class.
        /// </summary>
        /// <param name="siteService">The job board site service, used for site-specific operations.</param>
        public MockApplyPageProvider(IJobBoardSiteService siteService) : base(siteService)
        {
        }

        /// <summary>
        /// Gets the identifier for this provider, indicating it's a mock or fake ATS provider.
        /// </summary>
        public override ApplicationFormProvider Provider => ApplicationFormProvider.FakeAts;
    }
}