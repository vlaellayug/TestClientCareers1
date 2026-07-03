angular.module('umbraco.resources').factory('alumniResource', function ($http, umbRequestHelper) {
    var apiBase = Umbraco.Sys.ServerVariables.umbracoSettings.umbracoPath + '/backoffice/Ph/AlumniAdmin/';

    return {
        list: function (pageIndex, pageSize, search) {
            var params = { pageIndex: pageIndex || 0, pageSize: pageSize || 50 };
            if (search) { params.search = search; }
            return umbRequestHelper.resourcePromise(
                $http.get(apiBase + 'List', { params: params }),
                'Failed to load alumni list'
            );
        },
        get: function (key) {
            return umbRequestHelper.resourcePromise(
                $http.get(apiBase + 'GetByKey', { params: { key: key } }),
                'Failed to load alumni detail'
            );
        },
        update: function (key, dto) {
            return umbRequestHelper.resourcePromise(
                $http.put(apiBase + 'Update', dto, { params: { key: key } }),
                'Failed to update alumni'
            );
        },
        remove: function (key) {
            return umbRequestHelper.resourcePromise(
                $http.delete(apiBase + 'Delete', { params: { key: key } }),
                'Failed to delete alumni'
            );
        },
        listAvailableTags: function () {
            return umbRequestHelper.resourcePromise(
                $http.get(apiBase + 'Tags'),
                'Failed to load tag list'
            );
        },
        getTagsForAlumni: function (key) {
            return umbRequestHelper.resourcePromise(
                $http.get(apiBase + 'TagsForAlumni', { params: { key: key } }),
                'Failed to load alumni tags'
            );
        },
        setTagsForAlumni: function (key, tagKeys) {
            return umbRequestHelper.resourcePromise(
                $http.post(apiBase + 'SetTagsForAlumni', { tagKeys: tagKeys }, { params: { key: key } }),
                'Failed to save alumni tags'
            );
        },
        listAvailableHistoricalTeams: function () {
            return umbRequestHelper.resourcePromise(
                $http.get(apiBase + 'HistoricalTeams'),
                'Failed to load historical-team list'
            );
        },
        getHistoricalTeamsForAlumni: function (key) {
            return umbRequestHelper.resourcePromise(
                $http.get(apiBase + 'HistoricalTeamsForAlumni', { params: { key: key } }),
                'Failed to load alumni historical teams'
            );
        },
        setHistoricalTeamsForAlumni: function (key, teamKeys) {
            return umbRequestHelper.resourcePromise(
                $http.post(apiBase + 'SetHistoricalTeamsForAlumni', { teamKeys: teamKeys }, { params: { key: key } }),
                'Failed to save alumni historical teams'
            );
        }
    };
});
