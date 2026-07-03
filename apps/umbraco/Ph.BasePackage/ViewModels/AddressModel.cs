using Microsoft.AspNetCore.Html;
using Ph.BasePackage.Extensions;
using System.Text;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Ph.BasePackage.ViewModels
{
    /// <summary>
    /// Represents an address populated from Umbraco content
    /// </summary>
    public class AddressModel
    {
        private readonly IPublishedElement content;
        private string? _address;
        private string? _addressDelim;
        private readonly Fallback fallbackDefault;

        /// <summary>
        /// Instantiate the address from content
        /// </summary>
        /// <param name="content">The content containing the address</param>
        /// <param name="fallbackDefault">The fallback option</param>
        public AddressModel(IPublishedContent content, Fallback fallbackDefault = default)
        {
            this.content = content;
            this.fallbackDefault = fallbackDefault;
        }

        public AddressModel(IPublishedElement content, Fallback fallbackDefault = default)
        {
            this.content = content;
            this.fallbackDefault = fallbackDefault;
        }

        /// <summary>
        /// Gets the address line 1 (streetAddress)
        /// </summary>
        public virtual string? Address1 => content.Value<string>("address1", fallback: fallbackDefault);

        /// <summary>
        /// Gets the address line 2 (streetAddress)
        /// </summary>
        public virtual string? Address2 => content.Value<string>("address2", fallback: fallbackDefault);

        /// <summary>
        /// Gets the address locality (town / city)
        /// </summary>
        public virtual string? Locality => content.Value<string>("addressLocality", fallback: fallbackDefault);

        /// <summary>
        /// Gets the address region
        /// </summary>
        public virtual string? Region => content.Value<string>("addressRegion", fallback: fallbackDefault);

        /// <summary>
        /// Gets the address post code
        /// </summary>
        public virtual string? PostalCode => content.Value<string>("addressPostcode", fallback: fallbackDefault);

        /// <summary>
        /// Gets the address country
        /// </summary>
        public virtual string? Country => content.Value<string>("addressCountry", fallback: fallbackDefault);

        ///<summary>
        /// Gets the main contact address formatted with newlines
        ///</summary>
        public virtual string Address
        {
            get
            {
                if (_address == null)
                {
                    var address = new StringBuilder();

                    if (!string.IsNullOrEmpty(this.Address1))
                    {
                        address.AppendLine(this.Address1);
                    }

                    if (!string.IsNullOrEmpty(this.Address2))
                    {
                        address.AppendLine(this.Address2);
                    }

                    if (!string.IsNullOrEmpty(this.Locality))
                    {
                        address.AppendLine(this.Locality);
                    }

                    if (!string.IsNullOrEmpty(this.Region))
                    {
                        address.AppendLine(this.Region);
                    }

                    if (!string.IsNullOrEmpty(this.PostalCode))
                    {
                        address.AppendLine(this.PostalCode);
                    }

                    if (!string.IsNullOrEmpty(this.Country))
                    {
                        address.AppendLine(this.Country);
                    }

                    _address = address.ToString();
                }

                return _address;
            }
        }

        /// <summary>
        /// Gets the address comma-delimitted
        /// </summary>
        public virtual string Delimitted(char delimitter = ',')
        {
            if (_addressDelim == null)
            {
                var address = new StringBuilder();

                if (!string.IsNullOrEmpty(this.Address1))
                {
                    address.AppendFormat("{0}{1} ", this.Address1, delimitter);
                }

                if (!string.IsNullOrEmpty(this.Address2))
                {
                    address.AppendFormat("{0}{1} ", this.Address2, delimitter);
                }

                if (!string.IsNullOrEmpty(this.Locality))
                {
                    address.AppendFormat("{0}{1} ", this.Locality, delimitter);
                }

                if (!string.IsNullOrEmpty(this.Region))
                {
                    address.AppendFormat("{0}{1} ", this.Region, delimitter);
                }

                if (!string.IsNullOrEmpty(this.PostalCode))
                {
                    address.AppendFormat("{0}{1} ", this.PostalCode, delimitter);
                }

                if (!string.IsNullOrEmpty(this.Country))
                {
                    address.AppendFormat("{0}{1} ", this.Country, delimitter);
                }

                if (address.Length > 2)
                {
                    address.Length -= 2;
                }

                _addressDelim = address.ToString();
            }

            return _addressDelim;
        }

        /// <summary>
        /// Gets whether there is a main address set
        /// </summary>
        public virtual bool IsSet()
        {
            return !string.IsNullOrEmpty(this.Address);
        }

        ///<summary>
        /// Gets the main contact address formatted with line breaks
        ///</summary>
        public virtual IHtmlContent Formatted()
        {
            return this.Address.ReplaceNewlinesWithBreaks();
        }
    }
}
