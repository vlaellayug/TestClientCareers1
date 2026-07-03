namespace Ph.Dashboards.Models
{
    public sealed class PageScripts
    {
        public PageScripts()
        {
            this.Scripts = [];
        }

        public int NodeId { get; set; }

        public string PageName { get; set; } = string.Empty;

        public string Url { get; set; } = string.Empty;

        public bool IsGlobal { get; set; }

        public List<ScriptItem> Scripts { get; set; }
    }
}
