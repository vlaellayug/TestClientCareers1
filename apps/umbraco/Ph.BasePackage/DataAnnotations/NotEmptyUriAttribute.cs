using Ph.BasePackage.Extensions;
using System.ComponentModel.DataAnnotations;

namespace Ph.BasePackage.DataAnnotations
{
    /// <summary>
    /// Used to validate whether a URI is empty
    /// </summary>
    public sealed class NotEmptyUriAttribute : ValidationAttribute
    {
        public override bool IsValid(object? value)
        {
            if (value == null || value is not Uri)
            {
                return false;
            }

            var uri = (Uri)value;

            return !uri.IsEmpty();
        }
    }
}
