(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.AtsJobSearch.Controller",
        function ($routeParams, $scope, navigationService, editorService, phVacancyResources) {

            const vm = this;
            const infiniteMode = $scope.model && $scope.model.infiniteMode;

            vm.isLoading = false;
            vm.search = {};
            vm.jobs = null;
            vm.config = null;
            vm.alerts = [];

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            vm.search.id = infiniteMode ? $scope.model.id : null;

            phVacancyResources.getConfig().then(function (data) {
                vm.config = data;
            });

            vm.submitForm = function () {

                vm.isLoading = true;

                phVacancyResources.searchAtsVacancies(vm.search).then(function (response) {
                    vm.isLoading = false;
                    vm.jobs = null;

                    if (response.HasData) {
                        vm.jobs = response.Data;
                        vm.alerts = response.Alerts ?? [];
                    }
                    else {
                        vm.alerts = response.Alerts;
                    }

                    if (!vm.jobs) {
                        vm.alerts.push({ message: "No jobs found matching your criteria", alertType: "warning" });
                    }
                });
            }

            vm.clearForm = function () {
                vm.jobs = null;
                vm.search = {};
                vm.alerts = [];
            }

            vm.openAtsJobDetail = function (id) {
                const editor = {
                    view: "/App_Plugins/PhVacancies/BackOffice/vacanciesTree/jobAts.html",
                    id: id,
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    }
                };
                editorService.open(editor);
            };

            if (infiniteMode) {
                vm.submitForm();
            }

        });
})();