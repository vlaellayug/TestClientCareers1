using System.Net.Mail;
using System.Text;
using System.Web;
using Ph.JobAlerts.Models;

namespace Ph.JobAlerts.Services.Mocks
{
    /// <summary>
    /// Dummy implementation of a class that builds emails - for testing etc.
    /// </summary>
    public class MockEmailBuilderService : IEmailBuilderService
    {
        public string GenerateAlertEmailContentFor(Uri baseUrl, IJobAlert alert)
        {
            StringBuilder builder = new StringBuilder();

            builder.AppendLine("<html>\n<body>");

            if (alert.Culture == "es-ES")
            {
                builder.AppendLine("<p>Aquí están sus últimas alertas de empleo:</p>");
            }
            else
            {
                builder.AppendLine("<p>Here are your latest job alerts:</p>");
            }

            builder.AppendLine("<ul>");

            foreach (var job in alert.Jobs)
            {
                builder.AppendFormat("<li><a href=\"{0}\" target=\"_blank\" rel=\"noopener\">{1}</a> - {2}</li>\n", job.Url, job.Title, job.Location);
            }

            builder.AppendLine("</ul>");

            builder.AppendFormat("<hr>\n<p>You can <a href=\"{0}\" target=\"_blank\">unsubscribe here</a></p>\n", this.GetUnsubscribeUrlFor(baseUrl, alert));

            builder.AppendLine("</body>\n</html>");

            return builder.ToString();
        }

        public string GenerateVerificationEmailContentFor(Uri baseUrl, JobAlertSubscription subscription)
        {
            StringBuilder builder = new StringBuilder();

            builder.AppendLine("<html>\n<body>");

            if (subscription.Culture == "es-ES")
            {
                builder.AppendLine("<p>Confirme su suscripción a la alerta de empleo:</p>");
            }
            else
            {
                builder.AppendLine("<p>Please confirm your job alert subscription:</p>");
            }

            builder.AppendFormat("<hr>\n<p>You can <a href=\"{0}\" target=\"_blank\">confirm here</a></p>\n", this.GetVerificationUrlFor(baseUrl, subscription));

            builder.AppendLine("</body>\n</html>");

            return builder.ToString();
        }

        public string GetAlertEmailSubjectLineFor(IJobAlert alert)
        {
            if (alert.Culture == "es-ES")
            {
                return "Tus nuevas alertas de empleo";
            }
            else
            {
                return "Your new Job Alerts";
            }
        }

        public MailAddress GetFromEmail()
        {
            return new MailAddress("job-alerts@example.com", "Example Job Alerts");
        }

        public string GetUnsubscribeUrlFor(Uri baseUrl, IJobAlert alert)
        {
            return string.Format("{0}{1}/unsubscribe?id={2}&email={3}", baseUrl, alert.Culture.ToLowerInvariant(), HttpUtility.UrlEncode(alert.SubscriptionId.ToString()), HttpUtility.UrlEncode(alert.EmailTo));
        }

        public string GetVerificationSubjectLine(string culture)
        {
            if (culture == "es-ES")
            {
                return "Please confirm your job alert subscription";
            }
            else
            {
                return "Confirme su suscripción a la alerta de empleo";
            }
        }

        public string GetSignUpSuccessMessage(string culture)
        {
            if (culture == "es-ES")
            {
                return "<p>Le hemos enviado un mensaje de confirmación a la dirección de correo electrónico que proporcionó. Verifique esto y siga las instrucciones para confirmar su suscripción.</p>";
            }
            else
            {
                return "<p>We have sent you a confirmation message to the email address you provided. Please check this and follow the instructions in it to confirm your subscription.<p>";
            }
        }

        public string GetVerificationUrlFor(Uri baseUrl, JobAlertSubscription subscription)
        {
            return string.Format("{0}{1}/subscribe?id={2}&email={3}", baseUrl, subscription.Culture.ToLowerInvariant(), HttpUtility.UrlEncode(subscription.Id.ToString()), HttpUtility.UrlEncode(subscription.Email));
        }

        public string GetResubscribeUrlFor(Uri baseUrl, IJobAlert alert)
        {
            return string.Format("{0}?id={1}&email={2}&resubscribe=true", baseUrl, Uri.EscapeDataString(alert.SubscriptionId.ToString()), Uri.EscapeDataString(alert.EmailTo));
        }
    }
}
