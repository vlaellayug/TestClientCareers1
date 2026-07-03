namespace Ph.SignalR.Hubs
{
    public interface ISignalHub
    {
        /// <summary>
        /// Refreshes the hub (other beers cannot reach)
        /// </summary>
        Task Refreshed(int id);
    }
}
