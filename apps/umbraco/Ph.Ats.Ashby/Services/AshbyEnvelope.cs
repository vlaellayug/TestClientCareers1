using Ph.Ats.Ashby.Models;
using Ph.Rest;

namespace Ph.Ats.Ashby.Services
{
    /// <summary>
    /// Helpers for translating Ashby's <c>{ success, results, errors }</c> envelope into the project's
    /// standard <see cref="ResponseWrapper{TOut}"/> shape.
    /// </summary>
    internal static class AshbyEnvelope
    {
        /// <summary>
        /// Maps the inner Ashby envelope onto <see cref="ResponseWrapper{TOut}"/>.
        /// Preserves transport-level failures from the rest client and surfaces Ashby
        /// error details when <c>success=false</c>.
        /// </summary>
        public static ResponseWrapper<TOut> Unwrap<TInner, TOut>(
            ResponseWrapper<AshbyResponse<TInner>> response,
            Func<TInner?, TOut> selectModel)
        {
            var result = new ResponseWrapper<TOut>
            {
                Json = response.Json,
                JsonRequested = response.JsonRequested,
                Token = response.Token,
                RequestUrl = response.RequestUrl,
                StatusCode = response.StatusCode,
                StatusReason = response.StatusReason,
                ErrorModel = response.ErrorModel,
                ErrorMessage = response.ErrorMessage,
            };

            if (!response.Success || response.Model is null)
            {
                result.Success = false;
                return result;
            }

            var envelope = response.Model;

            if (!envelope.Success)
            {
                result.Success = false;
                var joined = envelope.Errors is { Count: > 0 } ? string.Join("; ", envelope.Errors) : null;
                result.ErrorMessage = joined ?? result.ErrorMessage ?? "Ashby API returned success=false with no error details.";
                return result;
            }

            result.Success = true;
            result.Model = selectModel(envelope.Results);
            return result;
        }
    }
}
