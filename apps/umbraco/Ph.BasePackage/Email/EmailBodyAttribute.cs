namespace Ph.BasePackage.Email
{
    /// <summary>
    /// Used to annotate properties of a Model that can be sent to the <seealso cref="EmailBuilder"/> as fields that are output into the mail body
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class EmailBodyAttribute : Attribute
    {
    }
}