angular.module('umbraco.resources').factory('phCultureHqStoriesResource', function ($http, umbRequestHelper) {
    var apiBase = Umbraco.Sys.ServerVariables.umbracoSettings.umbracoPath + '/backoffice/Ph/CultureHqStories/';

    return {
        // Search approved stories. An empty query returns the latest approved stories.
        // Paging is cursor-based: pass the nextCursor from the previous response.
        search: function (query, limit, cursor) {
            var params = { limit: limit || 20 };
            if (query) { params.query = query; }
            if (cursor) { params.cursor = cursor; }
            return umbRequestHelper.resourcePromise(
                $http.get(apiBase + 'Search', { params: params }),
                'Failed to load Employee stories'
            );
        }
    };
});
