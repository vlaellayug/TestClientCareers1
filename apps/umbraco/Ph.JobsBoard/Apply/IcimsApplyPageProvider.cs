using Ph.BasePackage.Configuration;
using Ph.JobsBoard.Services.Abstractions;

namespace Ph.JobsBoard.Apply
{
    /// <summary>
    /// Provides functionality for handling job applications submitted through iCIMS.
    /// </summary>
    public sealed class IcimsApplyPageProvider : ApplyPageProviderBase<IcimsApplicationPage>
    {
        public IcimsApplyPageProvider(IJobBoardSiteService siteService) : base(siteService)
        {
        }

        public override ApplicationFormProvider Provider => ApplicationFormProvider.Icims;
    }
}
