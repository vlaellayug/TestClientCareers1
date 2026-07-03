using System.Xml.Linq;

namespace Ph.BasePackage.Extensions
{
    /// <summary>
    /// XML helper extensions
    /// </summary>
    public static class XmlExtensions
    {
        /// <summary>
        /// Gets a strongly typed value from the child of this XElement
        /// </summary>
        /// <typeparam name="T">The type</typeparam>
        /// <param name="element">The element</param>
        /// <param name="name">The name of the element</param>
        /// <param name="ns">Namespace</param>
        /// <param name="defaultValue">The default value if parsing fails and required is false</param>
        /// <param name="required">If set to <c>true</c> then this is required</param>
        /// <param name="trimValue">Set to true to trim string values</param>
        /// <returns>A strongly typed value or the default</returns>
        /// <exception cref="System.ArgumentException">The element name must exist if required is false</exception>
        public static T GetTypedValueFromChild<T>(this XElement element, string name, XNamespace ns, T defaultValue = default, bool required = false, bool trimValue = true) where T : struct
        {
            var child = element.Element(ns + name);

            if (child == null)
            {
                if (required)
                    throw new ArgumentException(String.Format("Cannot retrieve a value from field '{0}' of type {1}", name, typeof(T).Name));
                else
                    return defaultValue;
            }

            return GetTypedValue(child, defaultValue, required, trimValue);
        }

        /// <summary>
        /// Gets a strongly typed value from the child of this XElement
        /// </summary>
        /// <typeparam name="T">The type</typeparam>
        /// <param name="element">The element</param>
        /// <param name="name">The name of the element</param>
        /// <param name="defaultValue">The default value if parsing fails and required is false</param>
        /// <param name="required">If set to <c>true</c> then this is required</param>
        /// <param name="trimValue">Set to true to trim string values</param>
        /// <returns>A strongly typed value or the default</returns>
        /// <exception cref="System.ArgumentException">The element name must exist if required is false</exception>
        public static T GetTypedValueFromChild<T>(this XElement element, string name, T defaultValue = default, bool required = false, bool trimValue = true) where T : struct
        {
            if (element == null)
            {
                if (required)
                    throw new ArgumentException(String.Format("Cannot retrieve a value from field '{0}' of type {1}", name, typeof(T).Name));
                else
                    return defaultValue;
            }

            var child = element.Element(name);

            if (child == null)
            {
                if (required)
                    throw new ArgumentException(String.Format("Cannot retrieve a value from child field '{0}' of type {1}", name, typeof(T).Name));
                else
                    return defaultValue;
            }

            return GetTypedValue(child, defaultValue, required, trimValue);
        }

        /// <summary>
        /// Gets a strongly typed value from the child of this XElement
        /// </summary>
        /// <typeparam name="T">The type</typeparam>
        /// <param name="element">The element</param>
        /// <param name="name">The name</param>
        /// <param name="required">If set to <c>true</c> then this is required</param>
        /// <param name="trimValue">Set to true to trim string values</param>
        /// <returns>A strongly typed value or the default value if cannot be parsed</returns>
        public static T GetTypedValueFromChild<T>(this XElement element, string name, bool required = false, bool trimValue = true) where T : struct
        {
            return GetTypedValueFromChild<T>(element, name, default, required, trimValue);
        }

        /// <summary>
        /// Gets a strongly typed value from this XElement
        /// </summary>
        /// <typeparam name="T">The type</typeparam>
        /// <param name="element">The element</param>
        /// <param name="defaultValue">The default value if parsing fails and required is false</param>
        /// <param name="required">If set to <c>true</c> then this is required</param>
        /// <param name="trimValue">Set to true to trim string values</param>
        /// <returns>A strongly typed value or the default value if cannot be parsed. If required is true throws an exception if value cannot be found.</returns>
        /// <exception cref="System.ArgumentNullException">The element cannot be null</exception>
        /// <exception cref="System.ArgumentOutOfRangeException"></exception>
        public static T GetTypedValue<T>(this XElement element, T defaultValue, bool required = false, bool trimValue = true) where T : struct
        {
            if (element == null)
            {
                if (!required)
                    return defaultValue;
                else
                    throw new ArgumentNullException(nameof(element), "The element cannot be null");
            }

            string value = element.Value;

            if (trimValue && value != null)
            {
                value = value.Trim();
            }

            value ??= string.Empty;

            T converted;

            try
            {
                converted = (T)Convert.ChangeType(value, typeof(T));
            }
            catch (FormatException)
            {
                if (!required)
                    converted = defaultValue;
                else
                    throw new ArgumentException(String.Format("Cannot retrieve a value from {0} of type {1}", element.Name, typeof(T).Name));
            }

            return converted;
        }

        /// <summary>
        /// Gets a strongly typed value from this XElement
        /// </summary>
        /// <typeparam name="T">The type</typeparam>
        /// <param name="element">The element</param>
        /// <param name="required">If set to <c>true</c> then this is required</param>
        /// <param name="trimValue">Set to true to trim string values</param>
        /// <returns>A strongly typed value or the default value if cannot be parsed</returns>
        /// <exception cref="System.ArgumentNullException">The element cannot be null</exception>
        /// <exception cref="System.ArgumentOutOfRangeException"></exception>
        public static T GetTypedValue<T>(this XElement element, bool required = false, bool trimValue = true) where T : struct
        {
            return GetTypedValue<T>(element, default, required, trimValue);
        }

        /// <summary>
        /// Gets a strongly tyed attribute from this XElement
        /// </summary>
        /// <typeparam name="T">The type to return</typeparam>
        /// <param name="element">The element</param>
        /// <param name="name">The name of the attribute</param>
        /// <param name="defaultValue">The default value</param>
        /// <param name="required">Whether it is required - in this case it throws if not found</param>
        /// <returns>A strongly typed value or the default value if cannot be parsed</returns>
        public static T GetTypedAttribute<T>(this XElement element, string name, T defaultValue, bool required = false)
        {
            var attr = element.Attribute(name);

            if (attr == null)
            {
                if (!required)
                    return defaultValue;
                else
                    throw new ArgumentNullException($"The attribute '{name}' does not exist on the element '{element.Name}'");
            }

            string value = attr.Value;

            T converted;

            try
            {
                converted = (T)Convert.ChangeType(value, typeof(T));
            }
            catch (FormatException)
            {
                if (!required)
                    converted = defaultValue;
                else
                    throw new ArgumentException(String.Format("Cannot retrieve a value from {0} of type {1}", element.Name, typeof(T).Name));
            }

            return converted;
        }

        /// <summary>
        /// Gets a strongly tyed attribute from this XElement or the default value for the type
        /// </summary>
        /// <typeparam name="T">The type to return</typeparam>
        /// <param name="element">The element</param>
        /// <param name="name">The name of the attribute</param>
        /// <param name="required">Whether it is required - in this case it throws if not found</param>
        /// <returns>A strongly typed value or the default value if cannot be parsed</returns>
        public static T GetTypedAttribute<T>(this XElement element, string name, bool required = false) where T : struct
        {
            return GetTypedAttribute(element, name, default(T), required);
        }

        /// <summary>
        /// Gets an integer from this XElement
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="name">The name of the attribute</param>
        /// <param name="defaultValue">The default value</param>
        /// <param name="required">Whether it is required - in this case it throws if not found</param>
        /// <returns>An integer or the default value if cannot be parsed</returns>
        public static int GetTypedAttribute(this XElement element, string name, int defaultValue, bool required = false)
        {
            var attr = element.Attribute(name);

            if (attr == null)
            {
                if (!required)
                    return defaultValue;
                else
                    throw new ArgumentNullException($"The attribute '{name}' does not exist on the element '{element.Name}'");
            }

            string value = attr.Value;

            if (int.TryParse(value, out int converted))
            {
                return converted;
            }

            return defaultValue;
        }

        /// <summary>
        /// Gets a string from this XElement
        /// </summary>
        /// <param name="element">The element</param>
        /// <param name="name">The name of the attribute</param>
        /// <param name="defaultValue">The default string value</param>
        /// <param name="required">Whether it is required - in this case it throws if not found</param>
        /// <returns>A string or the default value if cannot be parsed</returns>
        public static string GetTypedAttribute(this XElement element, string name, string defaultValue, bool required = false)
        {
            var attr = element.Attribute(name);

            if (attr == null)
            {
                if (!required)
                    return defaultValue;
                else
                    throw new ArgumentNullException($"The attribute '{name}' does not exist on the element '{element.Name}'");
            }

            return attr.Value ?? defaultValue;
        }

    }
}