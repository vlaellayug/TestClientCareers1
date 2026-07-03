using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Ph.Dashboards.Models;
using Ph.Dashboards.Services;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Web.BackOffice.Controllers;
using Umbraco.Cms.Web.Common.Attributes;

namespace Ph.Dashboards.Controllers
{
    /// <summary>
    /// API controller for managing user references and deletion
    /// </summary>
    [PluginController("phusers")]
    public sealed class UserReferencesApiController : UmbracoAuthorizedJsonController
    {
        private readonly UserReferencesService userReferencesService;
        private readonly IBackOfficeSecurityAccessor backOfficeSecurityAccessor;
        private readonly IHttpContextAccessor httpContextAccessor;

        public UserReferencesApiController(
            UserReferencesService userReferencesService,
            IBackOfficeSecurityAccessor backOfficeSecurityAccessor,
            IHttpContextAccessor httpContextAccessor)
        {
            this.userReferencesService = userReferencesService;
            this.backOfficeSecurityAccessor = backOfficeSecurityAccessor;
            this.httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// Gets all disabled users with their reference counts
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserReferenceInfo>>> GetDisabledUsersWithReferences()
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            var users = await userReferencesService.GetDisabledUsersWithReferencesAsync();
            return Ok(users);
        }

        /// <summary>
        /// Gets detailed references for a specific user
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<UserReferenceDetails>> GetUserReferences(int userId)
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            var details = await userReferencesService.GetUserReferencesAsync(userId);

            if (details == null)
            {
                return NotFound(new { message = "User not found" });
            }

            return Ok(details);
        }

        /// <summary>
        /// Gets the actual data from a reference table for a specific user
        /// </summary>
        [HttpGet]
        public async Task<ActionResult<UserReferenceData>> GetReferenceData(int userId, string tableName)
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            var data = await userReferencesService.GetReferenceDataAsync(userId, tableName);

            if (data == null)
            {
                return NotFound(new { message = "Table not found or not allowed" });
            }

            return Ok(data);
        }

        /// <summary>
        /// Gets active users that can receive reassigned references
        /// </summary>
        [HttpGet]
        public ActionResult<IEnumerable<UserReferenceInfo>> GetActiveUsersForReassignment(int excludeUserId)
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            var users = userReferencesService.GetActiveUsersForReassignment(excludeUserId);
            return Ok(users);
        }

        /// <summary>
        /// Reassigns all critical references to another user (without deleting)
        /// </summary>
        [HttpPost]
        public async Task<ActionResult> ReassignReferences(int userId, int reassignToUserId)
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (!IsLocalhost())
            {
                return BadRequest(new { success = false, message = "This operation is only allowed on localhost for safety reasons." });
            }

            var (success, message, totalReassigned) = await userReferencesService.ReassignReferencesAsync(userId, reassignToUserId);

            if (success)
            {
                return Ok(new { success = true, message, totalReassigned });
            }

            return BadRequest(new { success = false, message });
        }

        /// <summary>
        /// Deletes a user if they have no critical references
        /// </summary>
        [HttpDelete]
        public async Task<ActionResult> DeleteUser(int userId)
        {
            if (!IsAdmin())
            {
                return Forbid();
            }

            if (!IsLocalhost())
            {
                return BadRequest(new { success = false, message = "This operation is only allowed on localhost for safety reasons." });
            }

            var currentUserId = backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser?.Id ?? -1;
            var (success, message) = await userReferencesService.DeleteUserAsync(userId, currentUserId);

            if (success)
            {
                return Ok(new { success = true, message });
            }

            return BadRequest(new { success = false, message });
        }

        private bool IsAdmin()
        {
            var isAuthenticated = backOfficeSecurityAccessor.BackOfficeSecurity?.IsAuthenticated() ?? false;
            var isAdmin = backOfficeSecurityAccessor.BackOfficeSecurity?.CurrentUser?.IsAdmin() ?? false;
            return isAuthenticated && isAdmin;
        }

        private bool IsLocalhost()
        {
            var host = httpContextAccessor.HttpContext?.Request.Host.Host;
            return host == "localhost" || host == "127.0.0.1";
        }
    }
}
