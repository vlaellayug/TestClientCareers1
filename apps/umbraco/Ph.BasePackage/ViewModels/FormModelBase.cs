using Ph.BasePackage.Core;
using System.ComponentModel.DataAnnotations;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.ViewModels
{
    /// <summary>
	/// This is the base class that all form-based models should inherits from. Can't be instantiated directly, so don't even try bud.
    /// </summary>
	/// <remarks>
	/// Implements the IValidatableObject interface, allowing the model to validate itself during model binding so you don't have to write the logic to do so
	/// in the body of a controller anymore. Probably makes our model smarter than the average bear, though. Anyhoo, you should re-implement the interface in any child
	/// classes, override the Validate method and call the base method in the overriden method call.
	/// </remarks>
    public abstract class FormModelBase : IValidatableObject
    {
        private static readonly string[] CheckStringArray = ["Check"];

        /// <summary>
        /// Backing field for the client specific email subject.
        /// </summary>
        protected string? autoRespondEmailSubject;

        /// <summary>
        /// Backing field for the email subject.
        /// </summary>
        protected string? emailSubject;

        /// <summary>
        /// Gets the allowed difference in time between instance creation and model binding (to trap bots who might submit too quickly)
        /// Default is 2, can be overridden in derived classes.
        /// </summary>
        protected virtual int Difference => 2;

        /// <summary>
        /// Creates a new vanilla instance of the class with email to and from
        /// </summary>
        public FormModelBase(string emailTo, string emailFrom)
        {
            this.EmailFrom = emailFrom;
            this.EmailTo = emailTo;
            this.Check = DateTime.Now.Ticks;
        }

        /// <summary>
        /// Creates a new vanilla instance of the class.
        /// </summary>
        public FormModelBase()
        {
            this.Check = DateTime.Now.Ticks;
        }

        /// <summary>
        /// Creates a new instance of the model base, setting properties on itself from the passed in instance of IPublishedContent.
        /// </summary>
        /// <param name="content">
        /// Represents the content page in Umbraco that has the relevant properties on it to create the model.
        /// </param>
        /// <param name="clientEmailSubject">
        /// Represents a optional email subject. Will attempt to pick this up off the provided instance of IPublishedContent. If we can't, a sensible default will be set
        /// instead.
        /// </param>
        /// <param name="redirectPageId">
        /// Optional override redirect page ID (otherwise this will be set from the "successPage" property on the Content)
        /// </param>
        public FormModelBase(IPublishedContent content, string? clientEmailSubject = null, int? redirectPageId = null)
            : this()
        {
            if (redirectPageId.HasValue)
            {
                this.RedirectToPageId = redirectPageId.Value;
            }
            else
            {
                if (content.HasValue(PhConstants.Content.SuccessPage))
                {
                    var redirectPage = content.Value<IPublishedContent>(PhConstants.Content.SuccessPage);

                    if (redirectPage != null)
                    {
                        this.RedirectToPageId = redirectPage.Id;
                    }
                }
                else
                {
                    this.RedirectToPageId = content.Id;
                }
            }

            this.SenderPageId = content.Id;

            this.emailSubject = emailSubject ?? content.Value<string>("emailSubject", defaultValue: null, fallback: Fallback.ToDefaultValue) ?? clientEmailSubject ?? "New website enquiry";

            this.autoRespondEmailSubject = autoRespondEmailSubject ?? content.Value<string>("autorespondEmailSubject", defaultValue: null, fallback: Fallback.ToDefaultValue) ?? "Thank you for getting in touch";
        }

        /// <summary>
        /// The id of the content page within Umbraco to redirect to upon a successful submission.
        /// </summary>
        public virtual int RedirectToPageId { get; set; }

        /// <summary>
        /// The id of the content page within Umbraco that the form using the model itself sits upon.
        /// </summary>
        public virtual int SenderPageId { get; set; }

        /// <summary>
        /// An email subject line for a autorespond message. To be used when sending out confirmation emails on the back of a successful submission. Returns a
        /// default if the applicable content is not found on the provided Umbraco content node.
        /// </summary>
        public virtual string AutoRespondEmailSubject
        {
            get
            {
                if (string.IsNullOrEmpty(this.autoRespondEmailSubject))
                {
                    return "Thank you for your enquiry";
                }

                return this.autoRespondEmailSubject;
            }
            set => this.autoRespondEmailSubject = value;
        }

        /// <summary>
        /// An email subject line. To be used when sending out confirmation emails on the back of a successful submission. Returns a default if the applicable content
        /// is not found on the provided Umbraco content node.
        /// </summary>
        public virtual string EmailSubject
        {
            get
            {
                if (string.IsNullOrEmpty(this.emailSubject))
                {
                    return "New website enquiry";
                }

                return this.emailSubject;
            }
            set => this.emailSubject = value;
        }

        /// <summary>
        /// Represents who should receive the email
        /// </summary>
        public virtual string? EmailTo { get; set; }

        /// <summary>
        /// Represents who the sender of the email is
        /// </summary>
        public virtual string? EmailFrom { get; set; }

        /// <summary>
        /// IT'S A TRAP. Used to ensnare robots and other pesky automations from submitting the from the model is used for.
        /// </summary>
        /// <remarks>
		/// If this property has been bound during model binding, then it's safe to assume a robot has submitted the form.
		/// </remarks>
        [Range(0, 0, ErrorMessage = "Please leave this field blank.")]
        [Display(Name = "Ignore")]
        public string? HoneyPot { get; set; }

        /// <summary>
        /// Holds the ticks of the date time of when the model was created.
        /// </summary>
        /// <remarks>
        /// This can then be checked to see if the form using the model was submitted rather fast, indicating a possible robot submission.
        /// </remarks>
        [Required]
        public long Check { get; set; }

        /// <summary>
        /// Method implementated from the IValidatableObject interface. Validates the current object, returning a collection of ValidationResult, which details
        /// tresspasses against the model.
        /// </summary>
        /// <param name="validationContext">
        /// Represents the current validation context. Passed in during model binding if the model is used in a controller action.
        /// </param>
        /// <returns>
        /// A collection of ValidationResult, which details tresspasses against the model.
        /// </returns>
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            var dateViewed = new DateTime(this.Check);

            TimeSpan difference = DateTime.Now - dateViewed;

            if (this.Check == 0 || difference.TotalSeconds < this.Difference)
            {
                // The constructor for ValidationResult takes two parameters - a string error message, and a string array of the afflicted class properties.
                yield return new ValidationResult("Your submission was entered too quickly - are you a robot? Try again in a little while. " + "", CheckStringArray);
            }
        }
    }
}