using System.Diagnostics.CodeAnalysis;
using Ph.BasePackage.Core;

namespace Ph.BasePackage.Services
{
    /// <summary>
    /// Used to temporarily store candidate application data
    /// </summary>
    public interface IApplicationDataService
    {
        /// <summary>
        /// Stores the application data
        /// </summary>
        /// <param name="data">The data to store</param>
        /// <returns>A hash of the data used as a checksum</returns>
        string StoreApplicationData(IApplyData data);

        /// <summary>
        /// Tries to get the application data based on the application Id
        /// If found, the data is returned via the out parameter and removed from storage
        /// </summary>
        /// <param name="applicationId">The application Id</param>
        /// <param name="data">The application data</param>
        /// <returns>True when found; otherwise false</returns>
        bool TryGetApplicationData(string applicationId, [NotNullWhen(true)] out IApplyData? data);

        /// <summary>
        /// Valdiates the checksum hash for the given application data
        /// </summary>
        /// <param name="applyData">The apply data to validate</param>
        /// <param name="checksum">The checksum to check against</param>
        /// <returns>True of the checksum matches the apply data hash; otherwise false</returns>
        bool ValidateChecksum(IApplyData applyData, string checksum);
    }
}