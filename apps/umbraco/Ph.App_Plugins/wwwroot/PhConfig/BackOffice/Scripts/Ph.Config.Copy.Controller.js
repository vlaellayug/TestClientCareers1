(function () {
    'use strict';

    const allEnvironments = [
        { code: "A", name: "Global" },
        { code: "P", name: "Production" },
        { code: "S", name: "Staging" },
        { code: "D", name: "Development" }
    ];

    angular.module("umbraco").controller("Ph.Config.Copy.Controller",
        function ($scope, formHelper, notificationsService, userService, phConfigResources) {

            let vm = this;
            vm.id = $scope.model.id;
            vm.sourceEnv = $scope.model.sourceEnv;
            vm.sourceEnvName = (allEnvironments.find(e => e.code === vm.sourceEnv) || {}).name || vm.sourceEnv;
            vm.targetOptions = allEnvironments.filter(e => e.code !== vm.sourceEnv);
            vm.targetEnv = null;
            vm.saveButtonState = "init";
            vm.user = null;

            userService.getCurrentUser().then(function (user) {
                vm.user = user;
            });

            vm.close = function () {
                $scope.model.close();
            };

            vm.copy = function () {

                if (!formHelper.submitForm({ scope: $scope }))
                    return;

                vm.saveButtonState = "busy";

                phConfigResources.copySetting({
                    Id: vm.id,
                    SourceEnv: vm.sourceEnv,
                    TargetEnv: vm.targetEnv,
                    UserId: vm.user.id
                }).then(function (response) {
                    vm.saveButtonState = response.Success ? "success" : "error";

                    if (response.Success) {
                        notificationsService.success(response.Message);
                        $scope.model.refreshTable();
                        $scope.model.close();
                    }
                    else {
                        notificationsService.error(response.Message);
                    }
                }, function () {
                    vm.saveButtonState = "error";
                    notificationsService.error("Error copying setting.");
                });
            };
        });
})();
