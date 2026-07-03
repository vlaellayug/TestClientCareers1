(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.BulkUpdate.Controller",
        function ($routeParams, navigationService, notificationsService, editorService, phSeoResources) {

            let vm = this;
            vm.docType = { Key: "", Value: "" };

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            vm.getContentPages = function () {
                vm.isLoading = true;
                phSeoResources.getContentPages(vm.docType.Key).then(function (data) {
                    vm.pages = data.ContentPages;
                    vm.isLoading = false;
                });
            };

            vm.getDocTypes = function () {
                phSeoResources.getDocTypes().then(function (data) {
                    vm.docTypes = data;
                });
            };

            vm.submit = function () {
                vm.isLoading = true;

                phSeoResources.updateContentPages(vm.pages).then(function (response) {
                    if (response.Success) {
                        notificationsService.success("Content Saved", response.Message);
                    } else {
                        notificationsService.warning("Warning", response.Message);
                    }

                    vm.getContentPages();

                }, function (response) {
                    notificationsService.error("Error", response);
                    vm.isLoading = false;
                });
            };

            vm.openContent = function (contentId) {
                const editor = {
                    id: contentId,
                    submit: function () {
                        vm.getContentPages();
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    }
                };
                editorService.contentEditor(editor);
            };

            vm.getDocTypes();
            vm.getContentPages();

        });
})();