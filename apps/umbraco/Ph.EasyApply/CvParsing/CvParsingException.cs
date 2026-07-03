namespace Ph.EasyApply.CvParsing
{
    public sealed class CvParsingValidationException : Exception
    {
        public CvParsingValidationException(string message) : base(message) { }

        public CvParsingValidationException(string message, Exception innerException)
            : base(message, innerException) { }
    }

    public sealed class UnsupportedCvFormatException : Exception
    {
        public UnsupportedCvFormatException(string message) : base(message) { }

        public UnsupportedCvFormatException(string message, Exception innerException)
            : base(message, innerException) { }
    }
}
