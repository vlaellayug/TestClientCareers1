# Ph.Dashboards

This is used to create custom back-end "dashboards" in Umbraco. This includes:

* Custom Sections / Trees
* Custom Dashboards
* Custom Content Apps

It also contains related services, API controllers etc. for getting data to those dashboards.

The related Angular components will be in `Ph.App_Plugins` project eg. `wwwroot/PhVacancies`

## Custom Sections

There are 3 main custom sections:

* The **Vacancies** section and the **Maintenance** dashboard used for viewing vacancies imported from Azure Search (or GTS).
* **Initialisation** section used for initialising a new site, copying content between cultures, and user cleanup
* **SEO** section used for bulk SEO tasks

## Custom Dashboards

There is a Welcome dashboard shown to Editors in the Content section.

## Custom Content Apps

There are two main content apps:

### Ph.SeoApp

This adds an SEO tab to the top of all Umbraco content pages when they are being edited. It performs a few functions, such as:

* Previewing how the site will look in search results
* Showing the social share image that will be used
* Providing a list of most-used keywords on the page (for SEO help)

### Ph.ContentGrader

This is currently just present on the Blog Detail pages. It "grades" the blog content and provides statistics and recommendations.

Behind the scenes this calls the internal Content Grader API (a custom service we developed) that currently resides at:

https://contentgrader.happydance.dev/ previously
https://contentgrader.phusemarketing.co.uk/

## Disabled User Cleanup

A tool for safely managing and deleting disabled Umbraco users. Found under **Settings > Initialisation > Disabled User Cleanup**.

**Features:**
- Lists all disabled users with their database reference counts
- Shows detailed breakdown of references per table (content versions, audit logs, etc.)
- Allows viewing actual reference data for each table
- Reassigns critical references to another active user
- Safely deletes users with no critical references

**Safety Measures:**
- Only accessible by admin users
- Destructive operations (reassign/delete) only work on localhost
- Prevents deletion of current user
- Prevents deletion of last admin
- Uses Umbraco's `IUserService.Delete()` for proper cleanup

**Database Tables Tracked:**

| Table | Column | Critical | Description |
|-------|--------|----------|-------------|
| `umbracoContentVersion` | userId | Yes | Content version history |
| `umbracoContentVersionCultureVariation` | availableUserId | Yes | Culture variation history |
| `umbracoNode` | nodeUser | Yes | Content/media ownership |
| `umbracoLog` | userId | Yes | Audit log entries |
| `umbracoAudit` | performingUserId | Yes | Audit trail (performer) |
| `umbracoUser2NodeNotify` | userId | No | Node notification subscriptions |
| `umbracoUser2UserGroup` | userId | No | User group memberships |
| `umbracoUserLogin` | userId | No | Login history |
| `umbracoUserStartNode` | userId | No | Start node permissions |
| `umbracoExternalLogin` | userOrMemberKey (GUID) | No | External login providers |
| `umbracoTwoFactorLogin` | userOrMemberKey (GUID) | No | Two-factor authentication |

**Files:**
- Backend: `Services/UserReferencesService.cs`, `Controllers/UserReferencesApiController.cs`
- Models: `Models/UserReferenceInfo.cs`, `Models/UserReferenceDetails.cs`, `Models/UserReferenceData.cs`, `Models/UserReferenceTable.cs`
- Frontend: `Ph.App_Plugins/wwwroot/Ph.Dashboard.UserCleanup/`
- Tree Node: `Ph.App_Plugins/wwwroot/PhInit/BackOffice/Scripts/Ph.Init.UserCleanup.Controller.js`