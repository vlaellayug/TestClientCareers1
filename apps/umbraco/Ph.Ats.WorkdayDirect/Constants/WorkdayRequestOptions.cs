namespace Ph.Ats.WorkdayDirect.Constants
{
    public static class WorkdayRequestOptions
    {
        // The .NET 8 typed key for storing the language code in the request
        public static readonly HttpRequestOptionsKey<string> LanguageCode = new("WorkdayLanguageCode");
    }
}