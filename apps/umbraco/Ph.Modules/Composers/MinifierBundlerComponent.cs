using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.WebAssets;

#pragma warning disable IDE0130

namespace Ph.Modules
{
    /// <summary>
    /// Bundle names
    /// </summary>
    public static class Bundles
    {
        /// <summary>
        /// Javascript
        /// </summary>
        public static class Scripts
        {
            public const string AppJs = "app";
        }

        /// <summary>
        /// Style sheets
        /// </summary>
        public static class Css
        {
            public const string StyleCss = "style";
        }

        /// <summary>
        /// Sass style sheets
        /// </summary>
        public static class Sass
        {
            public const string StyleSass = "~/_Templates/css/style.scss";
        }

        /// <summary>
        /// Paths used by Smidge
        /// </summary>
        public static class Paths
        {
            public const string BundlePath = "phb";
            public const string CompositePath = "phc";
        }
    }
}

namespace Ph.Modules.Composers
{
    public class MinifierBundlerComponent : IComponent
    {
        private readonly IRuntimeMinifier minifier;
        private readonly IWebHostEnvironment webHostEnvironment;

        public MinifierBundlerComponent(IRuntimeMinifier runtimeMinifier, IWebHostEnvironment webHostEnvironment)
        {
            minifier = runtimeMinifier;
            this.webHostEnvironment = webHostEnvironment;
        }

        public void Initialize()
        {
            var bundleOptions = webHostEnvironment.IsDevelopment() ? BundlingOptions.NotOptimizedNotComposite : BundlingOptions.OptimizedAndComposite;

            minifier.CreateJsBundle(Bundles.Scripts.AppJs,
                bundleOptions,
                [
                   "~/scripts/plugins/tom-select.complete.js",
                   "~/scripts/app.js"
                ]);
        }

        public void Terminate()
        {
        }
    }

    public class MyComposer : ComponentComposer<MinifierBundlerComponent>
    {
    }
}

#pragma warning restore IDE0130
