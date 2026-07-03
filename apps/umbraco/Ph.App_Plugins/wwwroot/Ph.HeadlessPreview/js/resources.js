angular.module('umbraco.resources')
    .factory('headlessPreviewDashboardResources',
        function ($http) {
            return {
                getPreviewMode: function (nodeId, contentTypeAlias) {
                    return $http.get(`/umbraco/backoffice/headlesspreview/HeadlessPreviewApi/getpreviewmode`);
                },
                getPreviewUrl: function (nodeId, culture) {
                    return $http.get(`/umbraco/backoffice/headlesspreview/HeadlessPreviewApi/getpreviewurl?nodeId=${nodeId}&culture=${culture}`);
                }
            };
        });
