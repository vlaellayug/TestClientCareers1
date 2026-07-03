using Ph.BasePackage.Core;
using Ph.BasePackage.Services;

namespace Ph.Import.Core.Extensions
{
    /// <summary>
    /// Extensions for a <see cref="INewContent"/> and related classes
    /// </summary>
    public static class JobImportModelExtensions
    {
        /// <summary>
        /// Gets the unique hash code for this job entity model
        /// </summary>
        /// <param name="job">The job entity</param>
        /// <param name="hashCodeGenerator">The hash code generator</param>
        /// <returns>A string containing a hash</returns>
        public static string GetUniqueHashCode(this INewContent job, IHashCodeGenerator hashCodeGenerator) => hashCodeGenerator.CreateHashForObject(job);

        /// <summary>
        /// Inserts a string before the first bracket or / eg. changed 'Customer Service Rep(02985) - 5401 s. harlem ave' to 'Customer Service Rep (02985) - 5401 s. harlem ave'
        /// </summary>
        /// <param name="text">The original text</param>
        /// <returns>A new string</returns>
        /// <remarks>This helps the search as it prevents brackets being mashed into the title</remarks>
        public static string AddSpacingToText(this string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return text;
            }

            string? newText = null;

            for (int i = 0; i < text.Length; i++)
            {
                var c = text[i];

                if (c.Equals('(') && i > 1)
                {
                    if (text[i - 1] != ' ')
                    {
                        newText = text.Insert(i, " ");
                        break;
                    }
                }

                if (c.Equals('/') && i > 1)
                {
                    if (text[i - 1] != ' ')
                    {
                        newText = text.Insert(i, " ");

                        if (newText[i + 2] != ' ')
                        {
                            newText = newText.Insert(i + 2, " ");
                            break;
                        }
                    }
                }
            }

            newText ??= text;

            return newText;
        }
    }
}