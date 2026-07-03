using Microsoft.Extensions.Logging;
using Ph.BasePackage.Models;
using Ph.SignalR.Hubs;

namespace Ph.SignalR
{
    /// <summary>
    /// SignalR and Umbraco logging extensions
    /// </summary>
    public static class LoggingExtensions
    {
        /// <summary>
        /// Adds the alert to the messages collection and logs it to the passed in loggers
        /// </summary>
        /// <param name="list">The list of alerts to add to</param>
        /// <param name="alert">The alert to add</param>
        /// <param name="logger">The logger to log to Umbraco with</param>
        /// <param name="hubClientService">The hub client to live log with</param>
        public static async Task AddAndLiveLogAsync(this List<AlertModel> list, AlertModel alert, ILogger? logger = null, IHubClientService? hubClientService = null)
        {
            ArgumentNullException.ThrowIfNull(alert);

            list?.Add(alert);

            if (hubClientService != null)
            {
                await hubClientService.SendAlertAsync(alert);
            }

            LogToUmbraco(alert, logger);
        }

        /// <summary>
        /// Adds a list of alerts to the messages collection and logs them to the passed in loggers
        /// </summary>
        /// <param name="list">The list of alerts to add to</param>
        /// <param name="alerts">The alerts to add</param>
        /// <param name="logger">The logger to log to Umbraco with</param>
        /// <param name="hubClientService">The hub client to live log with</param>
        public static async Task AddAndLiveLogAsync(this List<AlertModel> list, IEnumerable<AlertModel> alerts, ILogger? logger = null, IHubClientService? hubClientService = null)
        {
            ArgumentNullException.ThrowIfNull(alerts);

            foreach (var alert in alerts)
            {
                await AddAndLiveLogAsync(list, alert, logger, hubClientService);
            }
        }

        /// <summary>
        /// Logs an alert to the umbraco logger and the SignlaR hub
        /// </summary>
        /// <param name="logger">The logger</param>
        /// <param name="hubClientService">The SignalR hub client</param>
        /// <param name="alert">The alert model to log</param>
        public static async Task LiveLogAsync(this ILogger logger, IHubClientService hubClientService, AlertModel alert)
        {
            await hubClientService.LiveLogAsync(alert, logger);
        }

        /// <summary>
        /// Logs an error message to the umbraco logger and the SignlaR hub
        /// </summary>
        /// <typeparam name="T">The type to log</typeparam>
        /// <param name="logger">The logger</param>
        /// <param name="hubClientService">The SignalR hub client</param>
        /// <param name="message">The error message</param>
        /// <param name="ex">The optional exception</param>
        public static async Task LiveLogErrorAsync(this ILogger logger, IHubClientService hubClientService, string message, Exception? ex = null)
        {
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Danger, message, exception: ex), logger);
        }

        /// <summary>
        /// Logs a warning message to the Umbraco logger and the SignlaR hub
        /// </summary>
        /// <typeparam name="T">The type to log</typeparam>
        /// <param name="logger">The logger</param>
        /// <param name="hubClientService">The SignalR hub client</param>
        /// <param name="message">The warning message</param>
        public static async Task LiveLogWarningAsync(this ILogger logger, IHubClientService hubClientService, string message)
        {
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Warning, message), logger);
        }

        /// <summary>
        /// Logs a warning message to the Umbraco logger and the SignlaR hub
        /// </summary>
        /// <typeparam name="T">The type to log</typeparam>
        /// <param name="logger">The logger</param>
        /// <param name="hubClientService">The SignalR hub client</param>
        /// <param name="message">The information message</param>
        public static async Task LiveLogInfoAsync(this ILogger logger, IHubClientService hubClientService, string message)
        {
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Info, message), logger);
        }

        /// <summary>
        /// Logs a success message to the Umbraco logger and the SignlaR hub
        /// </summary>
        /// <typeparam name="T">The type to log</typeparam>
        /// <param name="logger">The logger</param>
        /// <param name="hubClientService">The SignalR hub client</param>
        /// <param name="message">The success message</param>
        public static async Task LiveLogSuccessAsync(this ILogger logger, IHubClientService hubClientService, string message)
        {
            await hubClientService.LiveLogAsync(new AlertModel(AlertType.Success, message), logger);
        }

        /// <summary>
        /// Logs an alert to the SignalR hub and optionally to the Umbraco logger, if passed in
        /// </summary>
        /// <param name="hubClientService">The SignalR hub client</param>
        /// <param name="alert">The alert model to log</param>
        /// <param name="logger">The optional Umbraco logger</param>
        public static async Task LiveLogAsync(this IHubClientService hubClientService, AlertModel alert, ILogger? logger = null)
        {
            ArgumentNullException.ThrowIfNull(alert);

            if (hubClientService != null)
            {
                await hubClientService.SendAlertAsync(alert);
            }

            if (logger != null)
            {
                LogToUmbraco(alert, logger);
            }
        }

        /// <summary>
        /// Logs a collection of alerts to the SignalR hub and optionally to the Umbraco logger, if passed in
        /// </summary>
        /// <param name="hubClientService">The SignalR hub client</param>
        /// <param name="alerts">The alerts to log</param>
        /// <param name="logger">The optional Umbraco logger</param>
        public static async Task LiveLogAsync(this IHubClientService hubClientService, IEnumerable<AlertModel> alerts, ILogger? logger = null)
        {
            foreach (var alert in alerts) 
            {
                await hubClientService.LiveLogAsync(alert, logger);
            }
        }

        private static void LogToUmbraco(AlertModel alert, ILogger? logger)
        {
            if (logger != null)
            {
                switch (alert.AlertType)
                {
                    case AlertType.Info:
                    case AlertType.Success:
                    default:
                        logger.LogInformation(alert.Message);
                        break;

                    case AlertType.Warning:
                        logger.LogWarning(alert.Message);
                        break;

                    case AlertType.Danger:
                        if (alert.ExceptionRaised != null)
                        {
                            logger.LogError(alert.ExceptionRaised, alert.Message);
                        }
                        else
                        {
                            logger.LogError(alert.Message);
                        }

                        break;
                }
            }
        }
    }
}
