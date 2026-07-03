using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Models;

namespace Ph.Modules.Composers
{
    /// <summary>
    /// Custom MVC model validation to help improve performance
    /// </summary>
    /// <remarks>
    /// See https://github.com/umbraco/Umbraco-CMS/issues/12579
    /// </remarks>
    public sealed class CustomMvcConfigureOptions : IConfigureOptions<MvcOptions>
    {
        public void Configure(MvcOptions options)
        {
            options.ModelValidatorProviders.Insert(0, new BypassRenderingModelValidatorProvider());
            options.ModelMetadataDetailsProviders.Add(new BypassRenderingModelValidationMetadataProvider());
        }
    }

    public class BypassRenderingModelValidationMetadataProvider : IValidationMetadataProvider
    {
        public void CreateValidationMetadata(ValidationMetadataProviderContext context)
        {
            if (typeof(ContentModel).IsAssignableFrom(context.Key.ModelType)
                || typeof(IPublishedContent).IsAssignableFrom(context.Key.ModelType))
            {
                context.ValidationMetadata.ValidateChildren = false;
            }
        }
    }

    public class BypassRenderingModelValidatorProvider : IModelValidatorProvider
    {
        public void CreateValidators(ModelValidatorProviderContext context)
        {
            if (typeof(ContentModel).IsAssignableFrom(context.ModelMetadata.ModelType)
                || typeof(IPublishedContent).IsAssignableFrom(context.ModelMetadata.ModelType))
            {
                context.Results.Add(new ValidatorItem
                {
                    Validator = new BypassRenderingModelValidator(),
                    IsReusable = true
                });
            }
        }
    }

    public class BypassRenderingModelValidator : IModelValidator
    {
        public IEnumerable<ModelValidationResult> Validate(ModelValidationContext context) => Array.Empty<ModelValidationResult>();
    }
}
