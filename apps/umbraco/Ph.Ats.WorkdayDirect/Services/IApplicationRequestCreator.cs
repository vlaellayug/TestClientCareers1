using Ph.Ats.WorkdayDirect.Models;
using Ph.Ats.WorkdayDirect.Soap.Models.Apply;

namespace Ph.Ats.WorkdayDirect.Services
{
    /// <summary>
    /// Used to create typed SOAP requests from data
    /// </summary>
    /// <remarks>
    /// These SOAP objects can then be serialised to XML for use with the <see cref="Soap.ISoapClient"/>
    /// </remarks>
    public interface IApplicationRequestCreator
    {
        /// <summary>
        /// Generates the SOAP object for a candidate application
        /// </summary>
        /// <param name="app">The candidate application data</param>
        /// <returns>A SOAP object that can be serialised to XML</returns>
        Task<CandidateRequestSoapEnvelope> GenerateSoapRequestAsync(CandidateApplicationData app, string? languageCode = null, CancellationToken ct = default);

        /// <summary>
        /// Generates the raw SOAP XML string for a candidate application
        /// </summary>
        /// <param name="app">The candidate application data</param>
        /// <returns>An XML SOAP request</returns>
        Task<string> GenerateSoapRequestXmlAsync(CandidateApplicationData app, string? languageCode = null, CancellationToken ct = default);

        /// <summary>
        /// Serialises the given candidate SOAP envelope as XML
        /// </summary>
        /// <param name="envelope">The candidate request SOAP envelope</param>
        /// <returns>SOAP XML</returns>
        string SerializeSoapEnvelopeAsXml(CandidateRequestSoapEnvelope envelope);
    }
}