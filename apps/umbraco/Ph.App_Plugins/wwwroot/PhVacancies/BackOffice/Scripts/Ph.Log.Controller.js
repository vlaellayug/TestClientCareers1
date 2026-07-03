(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Log.Controller",
        function ($routeParams, navigationService, phVacancyResources) {

            const vm = this;
            vm.isLoading = false;

            phVacancyResources.getConfig().then(function (data) {
                vm.config = data;
            });

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            phVacancyResources.getImportLog().then(function (data) {
                vm.log = data;
                vm.isLoading = false;
            });

        });
})();