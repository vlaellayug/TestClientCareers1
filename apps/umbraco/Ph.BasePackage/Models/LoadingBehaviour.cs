namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents the behaviour for image or iframe loading - see https://github.com/scott-little/lazyload
    /// </summary>
    public enum LoadingBehaviour
    {
        /// <summary>
        /// The default - uses browser's default behaviour
        /// </summary>
        Auto,

        /// <summary>
        /// Tells browser to lazy load the element
        /// </summary>
        Lazy,

        /// <summary>
        /// Tells the browser to always eager load the element right away
        /// </summary>
        Eager
    }
}
