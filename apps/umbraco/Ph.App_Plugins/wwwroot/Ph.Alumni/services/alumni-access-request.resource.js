angular.module('umbraco.resources').factory('alumniAccessRequestResource', function ($http, umbRequestHelper) {
    var apiBase = Umbraco.Sys.ServerVariables.umbracoSettings.umbracoPath + '/backoffice/Ph/AlumniAccessRequestAdmin/';

    return {
        listPending: function (pageIndex, pageSize) {
            return umbRequestHelper.resourcePromise(
                $http.get(apiBase + 'Pending', {
                    params: {
                        pageIndex: pageIndex || 0,
                        pageSize: pageSize || 50
                    }
                }),
                'Failed to load pending access requests'
            );
        },

        approve: function (key) {
            return umbRequestHelper.resourcePromise(
                $http.post(apiBase + 'Approve', null, { params: { key: key } }),
                'Failed to approve access request'
            );
        },

        reject: function (key) {
            return umbRequestHelper.resourcePromise(
                $http.post(apiBase + 'Reject', null, { params: { key: key } }),
                'Failed to reject access request'
            );
        }
    };
});
