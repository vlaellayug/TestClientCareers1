using Umbraco.Cms.Core.Sections;

namespace Ph.Recognitions.Sections
{
    /// <summary>
    /// The recognitions dashboard. This is configured via <see cref="Ph.Recognitions.RecognitionsConfig"/> and created in <see cref="RecognitionsTreeController"/>
    /// </summary>
    public class RecognitionsSection : ISection
    {
        public string Alias => RecognitionsConfig.SectionAlias;

        public string Name => RecognitionsConfig.SectionName;
    }
}
