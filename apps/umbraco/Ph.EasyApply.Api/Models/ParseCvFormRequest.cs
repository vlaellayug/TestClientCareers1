using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Ph.EasyApply.Api.Models
{
    /// <summary>
    /// Represents the multipart form payload used by the application API CV parsing endpoint.
    /// </summary>
    public sealed class ParseCvFormRequest
    {
        /// <summary>
        /// Gets or sets the uploaded CV file as multipart/form-data.
        /// </summary>
        [Required]
        public required IFormFile File { get; init; }
    }
}
