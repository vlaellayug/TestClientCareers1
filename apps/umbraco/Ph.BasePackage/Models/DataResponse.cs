using System.Diagnostics.CodeAnalysis;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Model for returning a list of a typed data response
    /// </summary>
    /// <typeparam name="T">The type of the data</typeparam>
    public sealed class DataResponse<T>
    {
        /// <summary>
        /// The data returned
        /// </summary>
        public List<T>? Data { get; set; }

        /// <summary>
        /// Whether there is any data
        /// </summary>
        [MemberNotNullWhen(returnValue: true, nameof(Data))]
        public bool HasData => this.Data != null && this.Data.Count != 0;

        /// <summary>
        /// Get or add to the alerts generated when the data was populated
        /// </summary>
        public List<AlertModel> Alerts { get; } = [];

        /// <summary>
        /// Concatenates another data response to this response
        /// </summary>
        /// <param name="response">The response to add</param>
        public void Add(DataResponse<T> response)
        {
            if (response != null)
            {
                if (response.Data != null)
                {
                    this.Data ??= [];
                    this.Data.AddRange(response.Data);
                }

                if (response.Alerts != null)
                {
                    this.Alerts.AddRange(response.Alerts);
                }
            }
        }
    }
}
