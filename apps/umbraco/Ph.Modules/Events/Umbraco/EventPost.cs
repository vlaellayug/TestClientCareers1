using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using System.Web;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ph.BasePackage.Extensions;
using Ph.ContentApi.Contracts;
using Ph.ContentApi.Contracts.Attributes;
using Ph.Modules.Extensions;
using Schema.NET;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Strings;


namespace Ph.Modules.Events.Umbraco
{
    /// <summary>
    /// Represents an individual event post
    /// </summary>
    [PublishedModel("event")]
    public class EventPost : StandardContentWithBlocksModelBase, IPopulatableContent
    {
        private const int MAX_RELATED_EVENTS = 3;
        private Dictionary<string, HashSet<TagModel>>? _tagsByCulture;
        private EventAttendanceMode? _eventAttendanceMode = null;

        public EventPost(IPublishedContent content, IPublishedValueFallback publishedValueFallback) : base(content, publishedValueFallback)
        {
        }

        public Task PopulateAsync(IServiceProvider serviceProvider)
        {
            var eventsService = serviceProvider.GetRequiredService<EventsService>();
            var variationContextAccessor = serviceProvider.GetRequiredService<IVariationContextAccessor>();

            RelatedEvents = eventsService.GetRelatedEventsFor(this, MAX_RELATED_EVENTS).Select(x => new EventPostSummary(x));

            PopulateSchema(serviceProvider);

            return Task.CompletedTask;
        }

        /// <summary>
        /// Converts the event to a schema compatible Event object
        /// </summary>
        /// <param name="serviceProvider"></param>
        private void PopulateSchema(IServiceProvider serviceProvider)
        {
            var httpContextAccessor = serviceProvider.GetRequiredService<IHttpContextAccessor>();

            var httpContext = httpContextAccessor.HttpContext;

            if (httpContext == null)
            {
                return;
            }

            var organisation = this.SiteSettings().ToOrganization(httpContext);

            Event post = new()
            {
                Name = Heading.StripTags(),
                Description = Summary?.ToString() ?? string.Empty,
                EndDate = EndDate,
                StartDate = StartDate,
                Organizer = organisation,
                EventAttendanceMode = AttendanceMode switch
                {
                    EventAttendanceMode.InPerson => EventAttendanceModeEnumeration.OfflineEventAttendanceMode,
                    EventAttendanceMode.Online => EventAttendanceModeEnumeration.OnlineEventAttendanceMode,
                    _ => EventAttendanceModeEnumeration.MixedEventAttendanceMode
                }
            };

            if (AttendanceMode == EventAttendanceMode.Online)
            {
                post.Location = new VirtualLocation()
                {
                    Name = Location,
                    Url = Uri.TryCreate(ExternalLink?.Url, UriKind.Absolute, out Uri? uri) ? uri : new Uri(UrlAbsolute())
                };
            }
            else if (AttendanceMode == EventAttendanceMode.InPerson)
            {
                post.Location = Location;
            }

            if (HasImage)
            {
                post.Image = Image.ToImageObject(httpContext) ?? new ImageObject();
            }

            if (FriendlyCategories.Length > 0)
            {
                post.Keywords = string.Join(",", FriendlyCategories.WhereNotNull());
            }

            Schema = post.ToString();
        }

        /// <summary>
        /// Gets the mast image for the event.
        /// </summary>
        [Crop(CropSize.Mast_1216x684, CropDevice.Desktop)]
        [Crop(CropSize.Summary_344x229, CropDevice.Mobile)]
        public override MediaWithCrops? MastImage => base.MastImage;

        /// <summary>
        /// Gets the Start Date of the event. This will always be present.
        /// </summary>
        [Required]
        public DateTime StartDate => this.Value("startDate", fallback: Fallback.ToDefaultValue, defaultValue: CreateDate);

        /// <summary>
        /// Gets the optional end date of the event - this can be null if the event is only on one day
        /// </summary>
        public DateTime? EndDate => this.HasValue("endDate") ? this.Value<DateTime>("endDate") : null;


        /// <summary>
        /// Determines if the event should be shown in the listing ie. it has not expired (ended)
        /// </summary>
        public bool IsActive(DateTime? date = null) => !HasExpired(date);

        /// <summary>
        /// Determines if the event has expired (i.e. finished).
        /// For multi-day events, expired if today is after the <see cref="EndDate"/>.
        /// For one-day events, expired if today is after the <see cref="StartDate"/>.
        /// </summary>
        public bool HasExpired(DateTime? date = null)
        {
            var checkDate = (date ?? DateTime.Today).Date;
            return EventsService.CheckHasExpired(StartDate, EndDate, checkDate);
        }

        /// <summary>
        /// Gets the optional location of the event
        /// </summary>
        public string Location => this.Value<string>("location", fallback: Fallback.ToLanguage) ?? string.Empty;

        /// <summary>
        /// Gets the optional time details (as a string)
        /// </summary>
        public string? Time => this.Value<string>("time", fallback: Fallback.ToLanguage);

        /// <summary>
        /// Additional text for the event
        /// </summary>
        public IHtmlEncodedString? AdditionalText => this.Value<IHtmlEncodedString>("additionalText", fallback: Fallback.ToLanguage);

        /// <summary>
        /// Gets the optional external URL for the event
        /// </summary>
        public Link? ExternalLink => this.Value<Link>("externalLink", fallback: Fallback.ToLanguage);

        [JsonPropertyName("attendanceMode")]
        public string? FriendlyAttendanceMode => this.Value<string>("attendanceMode");

        /// <summary>
        /// Gets the attendance mode enumeration for the event (InPerson, Online, NotSpecified)
        /// </summary>
        [JsonIgnore]
        public EventAttendanceMode AttendanceMode
        {
            get
            {
                return _eventAttendanceMode ??= GetMode();

                EventAttendanceMode GetMode()
                {
                    var mode = this.Value<string>("attendanceMode");

                    return mode switch
                    {
                        "In Person" => EventAttendanceMode.InPerson,
                        "Online" => EventAttendanceMode.Online,
                        _ => EventAttendanceMode.NotSpecified,
                    };
                }
            }
        }

        [JsonPropertyName("categories")]
        public string[] FriendlyCategories => this.Value<string[]>("categories") ?? [];

        /// <summary>
        /// Gets a list of category tags associated with this post. Caches them temporarily to a dictionary, by culture.
        /// </summary>
        public HashSet<TagModel> Categories(ITagQuery tagQuery, string? culture)
        {
            string cultureKey = culture ?? "Default";

            if (_tagsByCulture != null)
            {
                if (_tagsByCulture.TryGetValue(cultureKey, out var tags))
                {
                    return tags;
                }

                tags = tagQuery.GetTagsForProperty(Id, "categories", group: EventsService.EventsTagGroup, culture: culture).WhereNotNull().ToHashSet() ?? [];
                _tagsByCulture.Add(cultureKey, tags);

                return tags;
            }
            else
            {
                var tags = tagQuery.GetTagsForProperty(Id, "categories", group: EventsService.EventsTagGroup, culture: culture).WhereNotNull().ToHashSet() ?? [];

                _tagsByCulture = new Dictionary<string, HashSet<TagModel>>()
                {
                    { cultureKey, tags },
                };

                return tags;
            }
        }

        /// <summary>
        /// Gets whether the post has any category tags
        /// </summary>
        public bool HasCategories(ITagQuery tagQuery, string? culture)
        {
            return Categories(tagQuery, culture)?.Count > 0;
        }

        /// <summary>
        /// Gets the parent event listing page
        /// </summary>
        [JsonIgnore]
        public EventListing EventListing => this.Parent<EventListing>() ?? throw new InvalidOperationException("Event post must be a child of an event listing");

        /// <summary>
        /// Gets the URL of the parent event listing page.
        /// </summary>
        public string? EventListingUrl => EventListing.Url();

        /// <summary>
        /// Gets the expired event notice (from the parent listing if available)
        /// </summary>
        public IHtmlEncodedString ExpiredEventNotice => EventListing.ExpiredEventNotice ?? new HtmlEncodedString("<p>This event has now ended.<p>");

        /// <summary>
        /// Rewrites the event category tag to a URL that searches for that tag
        /// </summary>
        /// <param name="tag">The category tag</param>
        /// <param name="culture">The optional culture</param>
        /// <returns>A URL string</returns>
        public IHtmlEncodedString RewriteEventCategoryTag(TagModel? tag, string? culture = null)
        {
            string url = EventListing.Url(culture: culture);

            if (tag != null)
            {
                url = url + "?category=" + HttpUtility.UrlEncode(tag.Text);
            }

            return new HtmlEncodedString(url);
        }

        public IEnumerable<EventPostSummary>? RelatedEvents { get; private set; }

        /// <summary>
        /// Gets the Schema.org BlogPosting structured data for this blog post. Null if not yet populated or if HttpContext is unavailable.
        /// </summary>
        public string? Schema { get; private set; }
    }
}
