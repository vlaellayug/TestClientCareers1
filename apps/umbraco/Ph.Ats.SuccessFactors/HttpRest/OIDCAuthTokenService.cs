using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Ph.Rest;

namespace Ph.Ats.SuccessFactors.HttpRest
{
    /// <summary>
    /// This is a placeholder in case ever implemented, but currently it is not.
    /// </summary>
    public class OIDCAuthTokenService : ITokenService
    {
        public void AddTokenToHeader(HttpRequestHeaders headers, IAccessToken token)
        {
            throw new NotImplementedException();
        }

        public Task<IAccessToken> GetAuthToken(HttpClient client, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }
    }
}
