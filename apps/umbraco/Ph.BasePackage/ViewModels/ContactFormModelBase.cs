using Ph.BasePackage.Email;
using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.ViewModels
{
    /// <summary>
    /// You may also inherit from <see cref="FormModelBase"/> if you don't need consent checkbox
    /// </summary>
    public class ContactFormModelBase : FormModelBase
    {
        /// <summary>
        /// Required empty constructor
        /// </summary>
        public ContactFormModelBase()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ContactFormModelBase"/> class.
        /// </summary>
        /// <param name="content">Represents the form content page in Umbraco that has the relevant properties on it to create the model.</param>
        /// <param name="clientEmailSubject">Optional client email subject</param>
        /// <param name="redirectPageId">Optionally overide the default redirect page derived from the content page</param>
        public ContactFormModelBase(IPublishedContent content, string? clientEmailSubject = null, int? redirectPageId = null)
            : base(content, clientEmailSubject, redirectPageId)
        {
        }

        /// <summary>
        /// Gets the submitter's name
        /// </summary>
        [Required(ErrorMessage = "Please fill in your name")]
        [EmailBody]
        public string? Name { get; set; }

        /// <summary>
        /// Get the submitter's email address
        /// </summary>
        [Display(Name = "Email")]
        [Required(ErrorMessage = "Please enter your email address")]
        [DataType(System.ComponentModel.DataAnnotations.DataType.EmailAddress)]
        [EmailAddress]
        [EmailBody]
        public override string? EmailFrom { get; set; }
    }
}