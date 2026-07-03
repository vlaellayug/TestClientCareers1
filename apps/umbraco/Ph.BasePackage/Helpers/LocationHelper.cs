using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Ph.BasePackage.Helpers
{
    public static class LocationHelper
    {
        // 1. Source of Truth: 2-Letter Code -> Official Name
        // We use this to validate if an input is ALREADY a valid code.
        private static readonly Dictionary<string, string> Country2LetterCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            { "AF", "Afghanistan" },
            { "AX", "Aland Islands" },
            { "AL", "Albania" },
            { "DZ", "Algeria" },
            { "AS", "American Samoa" },
            { "AD", "Andorra" },
            { "AO", "Angola" },
            { "AI", "Anguilla" },
            { "AQ", "Antarctica" },
            { "AG", "Antigua and Barbuda" },
            { "AR", "Argentina" },
            { "AM", "Armenia" },
            { "AW", "Aruba" },
            { "AU", "Australia" },
            { "AT", "Austria" },
            { "AZ", "Azerbaijan" },
            { "BS", "Bahamas" },
            { "BH", "Bahrain" },
            { "BD", "Bangladesh" },
            { "BB", "Barbados" },
            { "BY", "Belarus" },
            { "BE", "Belgium" },
            { "BZ", "Belize" },
            { "BJ", "Benin" },
            { "BM", "Bermuda" },
            { "BT", "Bhutan" },
            { "BO", "Bolivia" },
            { "BQ", "Bonaire, Sint Eustatius and Saba" },
            { "BA", "Bosnia and Herzegovina" },
            { "BW", "Botswana" },
            { "BV", "Bouvet Island" },
            { "BR", "Brazil" },
            { "IO", "British Indian Ocean Territory" },
            { "BN", "Brunei Darussalam" },
            { "BG", "Bulgaria" },
            { "BF", "Burkina Faso" },
            { "BI", "Burundi" },
            { "CV", "Cabo Verde" },
            { "KH", "Cambodia" },
            { "CM", "Cameroon" },
            { "CA", "Canada" },
            { "KY", "Cayman Islands" },
            { "CF", "Central African Republic" },
            { "TD", "Chad" },
            { "CL", "Chile" },
            { "CN", "China" },
            { "CX", "Christmas Island" },
            { "CC", "Cocos (Keeling) Islands" },
            { "CO", "Colombia" },
            { "KM", "Comoros" },
            { "CG", "Congo" },
            { "CD", "Congo, Democratic Republic of the" },
            { "CK", "Cook Islands" },
            { "CR", "Costa Rica" },
            { "CI", "Côte d'Ivoire" },
            { "HR", "Croatia" },
            { "CU", "Cuba" },
            { "CW", "Curaçao" },
            { "CY", "Cyprus" },
            { "CZ", "Czechia" },
            { "DK", "Denmark" },
            { "DJ", "Djibouti" },
            { "DM", "Dominica" },
            { "DO", "Dominican Republic" },
            { "EC", "Ecuador" },
            { "EG", "Egypt" },
            { "SV", "El Salvador" },
            { "GQ", "Equatorial Guinea" },
            { "ER", "Eritrea" },
            { "EE", "Estonia" },
            { "SZ", "Eswatini" },
            { "ET", "Ethiopia" },
            { "FK", "Falkland Islands (Malvinas)" },
            { "FO", "Faroe Islands" },
            { "FJ", "Fiji" },
            { "FI", "Finland" },
            { "FR", "France" },
            { "GF", "French Guiana" },
            { "PF", "French Polynesia" },
            { "TF", "French Southern Territories" },
            { "GA", "Gabon" },
            { "GM", "Gambia" },
            { "GE", "Georgia" },
            { "DE", "Germany" },
            { "GH", "Ghana" },
            { "GI", "Gibraltar" },
            { "GR", "Greece" },
            { "GL", "Greenland" },
            { "GD", "Grenada" },
            { "GP", "Guadeloupe" },
            { "GU", "Guam" },
            { "GT", "Guatemala" },
            { "GG", "Guernsey" },
            { "GN", "Guinea" },
            { "GW", "Guinea-Bissau" },
            { "GY", "Guyana" },
            { "HT", "Haiti" },
            { "HM", "Heard Island and McDonald Islands" },
            { "VA", "Holy See" },
            { "HN", "Honduras" },
            { "HK", "Hong Kong" },
            { "HU", "Hungary" },
            { "IS", "Iceland" },
            { "IN", "India" },
            { "ID", "Indonesia" },
            { "IR", "Iran" },
            { "IQ", "Iraq" },
            { "IE", "Ireland" },
            { "IM", "Isle of Man" },
            { "IL", "Israel" },
            { "IT", "Italy" },
            { "JM", "Jamaica" },
            { "JP", "Japan" },
            { "JE", "Jersey" },
            { "JO", "Jordan" },
            { "KZ", "Kazakhstan" },
            { "KE", "Kenya" },
            { "KI", "Kiribati" },
            { "KP", "Korea (North)" },
            { "KR", "Korea" },
            { "KW", "Kuwait" },
            { "KG", "Kyrgyzstan" },
            { "LA", "Lao People's Democratic Republic" },
            { "LV", "Latvia" },
            { "LB", "Lebanon" },
            { "LS", "Lesotho" },
            { "LR", "Liberia" },
            { "LY", "Libya" },
            { "LI", "Liechtenstein" },
            { "LT", "Lithuania" },
            { "LU", "Luxembourg" },
            { "MO", "Macao" },
            { "MG", "Madagascar" },
            { "MW", "Malawi" },
            { "MY", "Malaysia" },
            { "MV", "Maldives" },
            { "ML", "Mali" },
            { "MT", "Malta" },
            { "MH", "Marshall Islands" },
            { "MQ", "Martinique" },
            { "MR", "Mauritania" },
            { "MU", "Mauritius" },
            { "YT", "Mayotte" },
            { "MX", "Mexico" },
            { "FM", "Micronesia" },
            { "MD", "Moldova" },
            { "MC", "Monaco" },
            { "MN", "Mongolia" },
            { "ME", "Montenegro" },
            { "MS", "Montserrat" },
            { "MA", "Morocco" },
            { "MZ", "Mozambique" },
            { "MM", "Myanmar" },
            { "NA", "Namibia" },
            { "NR", "Nauru" },
            { "NP", "Nepal" },
            { "NL", "Netherlands" },
            { "NC", "New Caledonia" },
            { "NZ", "New Zealand" },
            { "NI", "Nicaragua" },
            { "NE", "Niger" },
            { "NG", "Nigeria" },
            { "NU", "Niue" },
            { "NF", "Norfolk Island" },
            { "MK", "North Macedonia" },
            { "MP", "Northern Mariana Islands" },
            { "NO", "Norway" },
            { "OM", "Oman" },
            { "PK", "Pakistan" },
            { "PW", "Palau" },
            { "PS", "Palestine" },
            { "PA", "Panama" },
            { "PG", "Papua New Guinea" },
            { "PY", "Paraguay" },
            { "PE", "Peru" },
            { "PH", "Philippines" },
            { "PN", "Pitcairn" },
            { "PL", "Poland" },
            { "PT", "Portugal" },
            { "PR", "Puerto Rico" },
            { "QA", "Qatar" },
            { "RE", "Réunion" },
            { "RO", "Romania" },
            { "RU", "Russia" },
            { "RW", "Rwanda" },
            { "BL", "Saint Barthélemy" },
            { "SH", "Saint Helena" },
            { "KN", "Saint Kitts and Nevis" },
            { "LC", "Saint Lucia" },
            { "MF", "Saint Martin" },
            { "PM", "Saint Pierre and Miquelon" },
            { "VC", "Saint Vincent and the Grenadines" },
            { "WS", "Samoa" },
            { "SM", "San Marino" },
            { "ST", "Sao Tome and Principe" },
            { "SA", "Saudi Arabia" },
            { "SN", "Senegal" },
            { "RS", "Serbia" },
            { "SC", "Seychelles" },
            { "SL", "Sierra Leone" },
            { "SG", "Singapore" },
            { "SX", "Sint Maarten" },
            { "SK", "Slovakia" },
            { "SI", "Slovenia" },
            { "SB", "Solomon Islands" },
            { "SO", "Somalia" },
            { "ZA", "South Africa" },
            { "GS", "South Georgia and the South Sandwich Islands" },
            { "SS", "South Sudan" },
            { "ES", "Spain" },
            { "LK", "Sri Lanka" },
            { "SD", "Sudan" },
            { "SR", "Suriname" },
            { "SJ", "Svalbard and Jan Mayen" },
            { "SE", "Sweden" },
            { "CH", "Switzerland" },
            { "SY", "Syrian Arab Republic" },
            { "TW", "Taiwan" },
            { "TJ", "Tajikistan" },
            { "TZ", "Tanzania" },
            { "TH", "Thailand" },
            { "TL", "Timor-Leste" },
            { "TG", "Togo" },
            { "TK", "Tokelau" },
            { "TO", "Tonga" },
            { "TT", "Trinidad and Tobago" },
            { "TN", "Tunisia" },
            { "TR", "Turkey" },
            { "TM", "Turkmenistan" },
            { "TC", "Turks and Caicos Islands" },
            { "TV", "Tuvalu" },
            { "UG", "Uganda" },
            { "UA", "Ukraine" },
            { "AE", "United Arab Emirates" },
            { "GB", "United Kingdom" },
            { "US", "United States" },
            { "UY", "Uruguay" },
            { "UZ", "Uzbekistan" },
            { "VU", "Vanuatu" },
            { "VE", "Venezuela" },
            { "VN", "Vietnam" },
            { "VG", "Virgin Islands (British)" },
            { "VI", "Virgin Islands (U.S.)" },
            { "WF", "Wallis and Futuna" },
            { "EH", "Western Sahara" },
            { "YE", "Yemen" },
            { "ZM", "Zambia" },
            { "ZW", "Zimbabwe" }
        };

        // 2. Source of Truth: Common Aliases -> 2-Letter Code
        private static readonly Dictionary<string, string> CountryAliasMap = new(StringComparer.InvariantCultureIgnoreCase)
        {
            // United States
            { "usa", "us" },
            { "united states", "us" },
            { "united states of america", "us" },
            
            // United Kingdom
            { "uk", "gb" },
            { "united kingdom", "gb" },
            { "great britain", "gb" },
            { "united kingdom of great britain and northern ireland", "gb" },
            { "britain", "gb" },
            { "northern ireland", "gb" },
            { "england", "gb" },
            { "scotland", "gb" },
            { "wales", "gb" },
            
            // Common translations
            { "deutschland", "de" },
            { "españa", "es" },
            { "french republic", "fr" },
            { "republic of ireland", "ie" },
            { "italia", "it" },
            { "korea, republic of", "kr" },
            { "south korea", "kr" },
            { "republic of korea", "kr" },
            { "holland", "nl" },
            { "russian federation", "ru" },
            { "vietnam", "vn" },
            { "yugoslavia", "yu" },
            { "luxor", "eg" }
        };

        // 3. Source of Truth: 3-Letter Code -> 2-Letter Code
        private static readonly Dictionary<string, string> Country3LetterTo2Map = new(StringComparer.OrdinalIgnoreCase)
        {
            { "GRL", "GL" }, { "CZE", "CZ" }, { "CUB", "CU" }, { "UKR", "UA" }, { "NRU", "NR" },
            { "BRA", "BR" }, { "SGP", "SG" }, { "SAU", "SA" }, { "NOR", "NO" }, { "FRA", "FR" },
            { "BLZ", "BZ" }, { "PRY", "PY" }, { "AIA", "AI" }, { "SVN", "SI" }, { "BLM", "BL" },
            { "PRT", "PT" }, { "IRQ", "IQ" }, { "VCT", "VC" }, { "MEX", "MX" }, { "ETH", "ET" },
            { "TTO", "TT" }, { "KOR", "KR" }, { "IMN", "IM" }, { "ARM", "AM" }, { "MDG", "MG" },
            { "BGR", "BG" }, { "PRK", "KP" }, { "ISR", "IL" }, { "PNG", "PG" }, { "ABW", "AW" },
            { "AZE", "AZ" }, { "LBN", "LB" }, { "CHN", "CN" }, { "BWA", "BW" }, { "GRC", "GR" },
            { "PSE", "PS" }, { "TGO", "TG" }, { "VIR", "VI" }, { "VUT", "VU" }, { "BIH", "BA" },
            { "AUS", "AU" }, { "WLF", "WF" }, { "IRN", "IR" }, { "SGS", "GS" }, { "CYM", "KY" },
            { "COM", "KM" }, { "LVA", "LV" }, { "HUN", "HU" }, { "TKM", "TM" }, { "GTM", "GT" },
            { "COL", "CO" }, { "RUS", "RU" }, { "ATA", "AQ" }, { "HND", "HN" }, { "FRO", "FO" },
            { "MYS", "MY" }, { "CHE", "CH" }, { "ARG", "AR" }, { "MTQ", "MQ" }, { "LTU", "LT" },
            { "DZA", "DZ" }, { "SHN", "SH" }, { "MCO", "MC" }, { "GNB", "GW" }, { "BRB", "BB" },
            { "GMB", "GM" }, { "SWE", "SE" }, { "AGO", "AO" }, { "KGZ", "KG" }, { "ZAF", "ZA" },
            { "SPM", "PM" }, { "URY", "UY" }, { "CRI", "CR" }, { "ECU", "EC" }, { "NAM", "NA" },
            { "CAF", "CF" }, { "KHM", "KH" }, { "IRL", "IE" }, { "NIC", "NI" }, { "GEO", "GE" },
            { "ZMB", "ZM" }, { "MAC", "MO" }, { "MMR", "MM" }, { "MSR", "MS" }, { "HMD", "HM" },
            { "AND", "AD" }, { "VEN", "VE" }, { "NCL", "NC" }, { "ZWE", "ZW" }, { "THA", "TH" },
            { "BEN", "BJ" }, { "MKD", "MK" }, { "TZA", "TZ" }, { "CAN", "CA" }, { "NER", "NE" },
            { "MHL", "MH" }, { "SVK", "SK" }, { "LUX", "LU" }, { "LBY", "LY" }, { "ANT", "AN" },
            { "MDV", "MV" }, { "MLT", "MT" }, { "GIN", "GN" }, { "CXR", "CX" }, { "ASM", "AS" },
            { "UZB", "UZ" }, { "MRT", "MR" }, { "COG", "CG" }, { "TWN", "TW" }, { "MAF", "MF" },
            { "ESP", "ES" }, { "PLW", "PW" }, { "SJM", "SJ" }, { "FIN", "FI" }, { "SDN", "SD" },
            { "JAM", "JM" }, { "SUR", "SR" }, { "MNP", "MP" }, { "GIB", "GI" }, { "ATG", "AG" },
            { "NLD", "NL" }, { "BMU", "BM" }, { "BOL", "BO" }, { "SRB", "RS" }, { "TUV", "TV" },
            { "KNA", "KN" }, { "SLV", "SV" }, { "MOZ", "MZ" }, { "MNE", "ME" }, { "BEL", "BE" },
            { "NZL", "NZ" }, { "JEY", "JE" }, { "MNG", "MN" }, { "DEU", "DE" }, { "TUN", "TN" },
            { "BFA", "BF" }, { "TCA", "TC" }, { "ROU", "RO" }, { "GRD", "GD" }, { "NPL", "NP" },
            { "TUR", "TR" }, { "YEM", "YE" }, { "TKL", "TK" }, { "GUY", "GY" }, { "GNQ", "GQ" },
            { "BHR", "BH" }, { "PYF", "PF" }, { "DOM", "DO" }, { "POL", "PL" }, { "VAT", "VA" },
            { "COK", "CK" }, { "PHL", "PH" }, { "LBR", "LR" }, { "MUS", "MU" }, { "GGY", "GG" },
            { "BDI", "BI" }, { "JPN", "JP" }, { "BVT", "BV" }, { "PCN", "PN" }, { "LAO", "LA" },
            { "FLK", "FK" }, { "KAZ", "KZ" }, { "LCA", "LC" }, { "SMR", "SM" }, { "KWT", "KW" },
            { "MLI", "ML" }, { "TON", "TO" }, { "SEN", "SN" }, { "UMI", "UM" }, { "KIR", "KI" },
            { "JOR", "JO" }, { "UGA", "UG" }, { "LKA", "LK" }, { "NGA", "NG" }, { "CPV", "CV" },
            { "ATF", "TF" }, { "IDN", "ID" }, { "PRI", "PR" }, { "SYC", "SC" }, { "IND", "IN" },
            { "AUT", "AT" }, { "MDA", "MD" }, { "VGB", "VG" }, { "HRV", "HR" }, { "TLS", "TL" },
            { "PAK", "PK" }, { "USA", "US" }, { "MYT", "YT" }, { "CIV", "CI" }, { "CCK", "CC" },
            { "CMR", "CM" }, { "PER", "PE" }, { "ALA", "AX" }, { "FSM", "FM" }, { "MWI", "MW" },
            { "GAB", "GA" }, { "HTI", "HT" }, { "BTN", "BT" }, { "DMA", "DM" }, { "SLE", "SL" },
            { "ITA", "IT" }, { "TCD", "TD" }, { "DNK", "DK" }, { "COD", "CD" }, { "TJK", "TJ" },
            { "ERI", "ER" }, { "WSM", "WS" }, { "CHL", "CL" }, { "SOM", "SO" }, { "IOT", "IO" },
            { "NFK", "NF" }, { "SWZ", "SZ" }, { "QAT", "QA" }, { "SLB", "SB" }, { "BLR", "BY" },
            { "ESH", "EH" }, { "LSO", "LS" }, { "EST", "EE" }, { "GUM", "GU" }, { "HKG", "HK" },
            { "KEN", "KE" }, { "OMN", "OM" }, { "REU", "RE" }, { "LIE", "LI" }, { "NIU", "NU" },
            { "BHS", "BS" }, { "EGY", "EG" }, { "ISL", "IS" }, { "ARE", "AE" }, { "GBR", "GB" },
            { "DJI", "DJ" }, { "SYR", "SY" }, { "GHA", "GH" }, { "AFG", "AF" }, { "PAN", "PA" },
            { "FJI", "FJ" }, { "GLP", "GP" }, { "STP", "ST" }, { "RWA", "RW" }, { "GUF", "GF" },
            { "BRN", "BN" }, { "VNM", "VN" }, { "BGD", "BD" }, { "ALB", "AL" }, { "MAR", "MA" },
            { "CYP", "CY" }, { "SSD", "SS" }, { "SXM", "SX" }, { "CWV", "CW" }, { "BES", "BQ" }
        };

        // LAZY IMPLEMENTATIONS for Reverse Maps

        // Lazy Reverse Map (2-letter -> 3-letter)
        private static readonly Lazy<Dictionary<string, string>> _lazy2To3Map = new(() =>
            Country3LetterTo2Map
                .GroupBy(kvp => kvp.Value) // Group by 2-letter code to handle duplicates
                .ToDictionary(g => g.Key, g => g.First().Key, StringComparer.OrdinalIgnoreCase)
        );

        // Lazy Reverse Map (Official Name -> 2-letter)
        private static readonly Lazy<Dictionary<string, string>> _lazyNameTo2Map = new(() =>
            Country2LetterCodes
                .GroupBy(kvp => kvp.Value)
                .ToDictionary(g => g.Key, g => g.First().Key, StringComparer.OrdinalIgnoreCase)
        );

        // Public accessors for testing or internal use if needed
        public static Dictionary<string, string> Country2LetterTo3Map => _lazy2To3Map.Value;

        public static Dictionary<string, string> CountryNamesToCodes => _lazyNameTo2Map.Value;

        public static Dictionary<string, string> GetIso2LetterCountryCodes() => Country2LetterCodes;

        public static string ToTwoLetterCountryCode(string? country)
        {
            if (string.IsNullOrEmpty(country))
                return string.Empty;

            var trimmedCountry = country.Replace(".", string.Empty).Trim();

            // 1. Check if it's ALREADY a valid 2-letter code (e.g., input was "AF")
            // (Using the official list, not the alias list)
            if (trimmedCountry.Length == 2 && Country2LetterCodes.ContainsKey(trimmedCountry))
            {
                return trimmedCountry.ToUpperInvariant();
            }

            // 2. Check Aliases (e.g., "USA", "Holland")
            if (CountryAliasMap.TryGetValue(trimmedCountry, out var aliasCode))
            {
                return aliasCode;
            }

            // 3. Check Official Full Names (e.g., "Afghanistan")
            // Accessing the Lazy map here
            if (CountryNamesToCodes.TryGetValue(trimmedCountry, out var officialCode))
            {
                return officialCode;
            }

            // 4. Fallback check for 3-letter code input (e.g., "AFG" -> "AF")
            if (trimmedCountry.Length == 3 && Country3LetterTo2Map.TryGetValue(trimmedCountry, out var iso3Code))
            {
                return iso3Code;
            }

            return string.Empty;
        }

        public static bool TryGetCountryNameFromIso2Code(string? iso2Code, [NotNullWhen(returnValue: true)] out string? country)
        {
            country = null;
            if (string.IsNullOrEmpty(iso2Code) || iso2Code.Length != 2) return false;
            return Country2LetterCodes.TryGetValue(iso2Code, out country);
        }

        public static string GetCountryNameFromIso2CodeOrDefault(string? iso2Code, string fallback)
        {
            if (string.IsNullOrEmpty(iso2Code) || iso2Code.Length != 2) return fallback;
            return Country2LetterCodes.TryGetValue(iso2Code, out var country) ? country : fallback;
        }

        public static bool TryGetIso2CodeFromCountryName(string? country, [NotNullWhen(returnValue: true)] out string? iso2Code)
        {
            iso2Code = null;
            var code = ToTwoLetterCountryCode(country);
            if (!string.IsNullOrEmpty(code))
            {
                iso2Code = code;
                return true;
            }
            return false;
        }

        public static bool TryGetIso2CodeFromIso3Code(string? iso3Code, [NotNullWhen(returnValue: true)] out string? iso2Code)
        {
            iso2Code = null;
            if (string.IsNullOrEmpty(iso3Code) || iso3Code.Length != 3) return false;
            return Country3LetterTo2Map.TryGetValue(iso3Code, out iso2Code);
        }

        public static string GetIso2CodeFromIso3Code(string? iso3Code, string fallback)
        {
            if (string.IsNullOrEmpty(iso3Code) || iso3Code.Length != 3) return fallback;
            return Country3LetterTo2Map.TryGetValue(iso3Code, out var iso2Code) ? iso2Code : fallback;
        }

        public static bool TryGetIso3CodeFromIso2Code(string? iso2Code, [NotNullWhen(returnValue: true)] out string? iso3Code)
        {
            iso3Code = null;
            if (string.IsNullOrEmpty(iso2Code) || iso2Code.Length != 2) return false;
            return Country2LetterTo3Map.TryGetValue(iso2Code, out iso3Code);
        }

        public static string GetIso3CodeFromIso2Code(string? iso2Code, string fallback)
        {
            if (string.IsNullOrEmpty(iso2Code) || iso2Code.Length != 2) return fallback;
            return Country2LetterTo3Map.TryGetValue(iso2Code, out var iso3Code) ? iso3Code : fallback;
        }
    }
}