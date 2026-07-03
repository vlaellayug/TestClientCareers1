namespace Ph.Modules.Sharing
{
    /// <summary>
    /// Options for the <see cref="SocialShareSettings"/>
    /// </summary>
    public sealed class ShareOptions
    {
        /// <summary>
        /// Share to Faceache
        /// </summary>
        public bool Facebook { get; set; }

        /// <summary>
        /// Share to Twatter
        /// </summary>
        public bool Twitter { get; set; }

        /// <summary>
        /// Share to StinkedIn
        /// </summary>
        public bool LinkedIn { get; set; }

        /// <summary>
        /// Share to Pimprest
        /// </summary>
        public bool Pinterest { get; set; }

        /// <summary>
        /// Share to spam
        /// </summary>
        public bool Email { get; set; }

        /// <summary>
        /// Gets the default anti-social share settings
        /// </summary>
        public static readonly ShareOptions Default = new()
        {
            Facebook = true,
            Twitter = true,
            LinkedIn = true
        };

        /// <summary>
        /// Gets the social share settings for the blog
        /// </summary>
        public static readonly ShareOptions Blog = Default;

        /// <summary>
        /// Gets the social share settings for an events page
        /// </summary>
        public static readonly ShareOptions Events = Default;

        /// <summary>
        /// Gets the social share settings for a job detail page
        /// </summary>
        public static readonly ShareOptions Job = Default;
    }
}
