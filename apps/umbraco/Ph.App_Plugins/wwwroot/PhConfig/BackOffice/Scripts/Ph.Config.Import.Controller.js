(function () {
    'use strict';

    angular.module("umbraco").controller("Ph.Config.Import.Controller",
        function ($scope, formHelper, notificationsService, userService, phConfigResources) {

            let vm = this;
            vm.environment = $scope.model.environment;
            vm.preview = null;
            vm.result = null;
            vm.previewButtonState = "init";
            vm.saveButtonState = "init";
            vm.user = null;
            vm.model = {
                json: "",
                deletable: true,
                wrapInPhCreative: true
            };

            vm.close = function () {
                $scope.model.close();
            };

            vm.buildRequest = function () {
                return {
                    Json: vm.model.json,
                    Environment: vm.environment,
                    UserId: vm.user.id,
                    Deletable: vm.model.deletable,
                    WrapInPhCreative: vm.model.wrapInPhCreative
                };
            };

            vm.previewImport = function () {

                if (!formHelper.submitForm({ scope: $scope }))
                    return;

                vm.previewButtonState = "busy";
                vm.preview = null;
                vm.result = null;

                phConfigResources.previewImportSettings(vm.buildRequest()).then(function (response) {
                    vm.preview = response;
                    vm.previewButtonState = response.Success ? "success" : "error";

                    if (!response.Success) {
                        notificationsService.error(response.Message || "Could not preview the import.");
                    }
                }, function () {
                    vm.previewButtonState = "error";
                    notificationsService.error("Error previewing settings.");
                });
            };

            vm.backToEdit = function () {
                vm.preview = null;
                vm.result = null;
                vm.previewButtonState = "init";
                vm.saveButtonState = "init";
            };

            vm.save = function () {

                if (!vm.preview || !vm.preview.Success) {
                    notificationsService.error("Run a preview before importing.");
                    return;
                }

                vm.saveButtonState = "busy";
                vm.result = null;

                phConfigResources.importSettings(vm.buildRequest()).then(function (response) {
                    vm.result = response;
                    vm.saveButtonState = response.Success ? "success" : "error";

                    if (response.Success) {
                        notificationsService.success(response.Message);
                    }
                    else {
                        notificationsService.error(response.Message);
                    }

                    $scope.model.refreshTable();
                }, function () {
                    vm.saveButtonState = "error";
                    notificationsService.error("Error importing settings.");
                });
            };

            userService.getCurrentUser().then(function (user) {
                vm.user = user;
            });
        });
})();
