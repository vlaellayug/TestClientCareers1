(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Config.Env.Controller",
        function ($routeParams, navigationService, phConfigResources, notificationsService) {

            let vm = this;
            vm.key = phConfigResources.getKeyFromSession();
            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            vm.getVariables = function () {
                vm.isLoading = true;
                phConfigResources.getEnvironmentVariables(vm.key).then(function (data) {
                    vm.environment = data;
                });
            };

            vm.addKey = function () {
                phConfigResources.validateKey(vm.key).then(function (ok) {

                    if (ok) {
                        phConfigResources.addKeyToSession(vm.key);
                        vm.getVariables();
                    }
                    else {
                        vm.key = null;
                        notificationsService.error("The key you entered is not valid");
                    }
                });
            };

            vm.getVariables();

        });
})();