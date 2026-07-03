using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System.Text.Json.Serialization;

namespace Ph.BasePackage.Models
{
    /// <summary>
    /// Represents an alert that can be passed to an Alert HTML helper etc.
    /// </summary>
    public sealed class AlertModel
    {
        /// <summary>
        /// Instantiate a new alert model with the given values
        /// </summary>
        /// <param name="alertType">The alert type</param>
        /// <param name="message">The alert message</param>
        /// <param name="isDismissable">Whether the alert can be dismissed</param>
        /// <param name="exception">Any exception that you wish to add</param>
        public AlertModel(AlertType alertType, string message, bool isDismissable = false, Exception? exception = null)
        {
            this.AlertType = alertType;
            this.Message = message;
            this.IsDismissable = isDismissable;
            this.ExceptionRaised = exception;
            this.Timestamp = DateTime.Now;
        }

        /// <summary>
        /// Instantiates an empty Alert model
        /// </summary>
        public AlertModel()
        {
            this.AlertType = AlertType.Info;
            this.Message = string.Empty;
        }

        /// <summary>
        /// Get or set the type of alert
        /// </summary>
        [Newtonsoft.Json.JsonConverter(typeof(StringEnumConverter))]
        [System.Text.Json.Serialization.JsonConverter(typeof(JsonStringEnumConverter))]
        [JsonProperty("alertType")]
        [JsonPropertyName("alertType")]
        public AlertType AlertType { get; set; }

        /// <summary>
        /// Get or set the alert message
        /// </summary>
        [JsonProperty("message")]
        [JsonPropertyName("message")]
        public string Message { get; set; }

        /// <summary>
        /// Get or set whether this alert can be dismissed
        /// </summary>
        [JsonProperty("isDismissable")]
        [JsonPropertyName("isDismissable")]
        public bool IsDismissable { get; set; }

        /// <summary>
        /// Get or set any exception that was raised
        /// </summary>
        [Newtonsoft.Json.JsonIgnore]
        [System.Text.Json.Serialization.JsonIgnore]
        public Exception? ExceptionRaised { get; set; }

        /// <summary>
        /// The date and time the alert was created
        /// </summary>
        [JsonProperty("timeStamp")]
        [JsonPropertyName("timeStamp")]
        public DateTime Timestamp { get; private set; }

        /// <summary>
        /// Gets a string representation of the alter in the format AlertType: Message
        /// </summary>
        /// <returns>A string representation of the alert type and message</returns>
        public override string ToString()
        {
            return string.Format("{0}: {1}", this.AlertType, this.Message);
        }

        /// <summary>
        /// Renders the message with a timestamp
        /// </summary>
        /// <returns>A stirng with timestamp, alert type and message</returns>
        public string ToTimestampString()
        {
            return string.Format("{0}: {1} - {2}", this.Timestamp, this.AlertType, this.Message);
        }
    }
}