using Google.Cloud.Talent.V4;
using Ph.BasePackage.Models;
using Ph.Gts.Api.Extensions;
using Ph.JobsBoard.Extensions;

namespace Ph.JobsBoard.Gts.Services
{
    /// <summary>
    /// Used to model GTS jobs for the XML feed
    /// </summary>
    public sealed class GtsFeedJob
    {
        private string? originalReference;

        private GtsLocation? _location;

        /// <summary>
        /// Instantiates the GTS job feed item from an existing job
        /// </summary>
        /// <param name="job">The job</param>
        public GtsFeedJob(Job job)
        {
            this.GtsJob = job;
        }

        /// <summary>
        /// Gets the actual job
        /// </summary>
        public Job GtsJob { get; private set; } = new Job();

        /// <summary>
        /// The original job req reference
        /// </summary>
        public string OriginalRequisitionId { get => originalReference ?? this.GtsJob.RequisitionId; set => originalReference = value; }

        /// <summary>
        /// Attempts to parse the weird GTS location data into something we can use
        /// </summary>
        public GtsLocation PrimaryLocation
        {
            get
            {
                if (_location == null)
                {
                    _location = new GtsLocation();

                    var addr = this.GtsJob.Addresses.FirstOrDefault() ?? string.Empty;

                    _location.Address = addr;

                    var primaryAddressParts = addr.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

                    if (primaryAddressParts != null)
                    {
                        if (primaryAddressParts.Length > 0) { _location.City = primaryAddressParts[0]; }
                        if (primaryAddressParts.Length > 1) { _location.Region = primaryAddressParts[1]; }
                        if (primaryAddressParts.Length > 2) { _location.Country = primaryAddressParts[2]; }
                    }

                    var primaryLocInfo = this.GtsJob.DerivedInfo.Locations.FirstOrDefault();

                    if (primaryLocInfo?.PostalAddress != null)
                    {
                        _location.PostalCode = primaryLocInfo?.PostalAddress?.PostalCode;
                        _location.LatLng = primaryLocInfo?.LatLng;
                        _location.RegionCode = primaryLocInfo?.PostalAddress?.RegionCode;
                    }
                }

                return _location;
            }
        }

        /// <summary>
        /// Attempts to map the work pattern to the Indeed remote value
        /// </summary>
        public string IndeedRemoteType
        {
            get
            {
                var pattern = this.GtsJob.WorkPattern();

                if (!string.IsNullOrEmpty(pattern))
                {
                    if (pattern.InvariantContains("remote"))
                    {
                        return "Fully remote";
                    }
                    else if (pattern.InvariantContains("hybrid"))
                    {
                        return "Hybrid remote";
                    }

                    return string.Empty;
                }

                return string.Empty;
            }
        }

        /// <summary>
        /// Attempts to map the employment type to the LinkedIn format
        /// </summary>
        public string LinkedInJobType
        {
            get
            {
                if (this.GtsJob.EmploymentTypes == null)
                {
                    return string.Empty;
                }

                var empType = this.GtsJob.EmploymentTypes.FirstOrDefault();

                switch (empType) 
                {
                    case EmploymentType.PartTime:
                        return "PART_TIME";

                    case EmploymentType.FullTime:
                        return "FULL_TIME";

                    case EmploymentType.Contractor:
                    case EmploymentType.ContractToHire:
                        return "CONTRACT";

                    case EmploymentType.Intern:
                        return "INTERNSHIP";

                    case EmploymentType.Volunteer:
                        return "VOLUNTEER";

                    default:
                        return string.Empty;
                }
            }
        }

        /// <summary>
        /// Attempts to map the Work Pattern to the LinkedIn Workplace Type
        /// </summary>
        public string LinkedInWorkplaceType => LinkedInExtensions.ToLinkedInWorkplaceType(this.GtsJob.WorkPattern());

        /// <summary>
        /// Represents the parsed location data
        /// </summary>
        public class GtsLocation : LocationBase
        {
            public string Address { get; set; } = string.Empty;

            public Google.Type.LatLng? LatLng { get; set; }

            public string? RegionCode { get; set; }
        }
    }

}
