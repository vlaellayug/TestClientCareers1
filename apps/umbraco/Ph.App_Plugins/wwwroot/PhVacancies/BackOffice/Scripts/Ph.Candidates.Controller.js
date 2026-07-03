(function () {
    'use strict';

    // Used to search for candidates

    angular.module("umbraco").controller("Ph.Candidates.Controller",
        function ($routeParams, $scope, editorService, navigationService, phVacancyResources) {

            const vm = this;
            const infiniteMode = $scope.model && $scope.model.infiniteMode;

            vm.isLoading = false;
            vm.candidates = null;
            vm.jobId = null;
            vm.email = infiniteMode ? $scope.model.id : null;
            vm.alerts = [];

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            const getCandidates = function () {
                vm.isLoading = true;
                phVacancyResources.getCandidates(vm.email, vm.jobId).then(function (data) {
                    vm.candidates = data.Data;
                    vm.alerts = data.Alerts;
                    vm.isLoading = false;
                });
            };

            vm.submitForm = function () {
                getCandidates();
            }

            vm.resetForm = function () {
                vm.email = null;
                vm.jobId = null;
                vm.candidates = null;
                $routeParams.id = null;
            }

            vm.copy = function (text) {
                navigator.clipboard.writeText(text).then(
                    () => {
                        //console.log("Copied");
                    },
                    () => {
                        console.warn("Failed to copy");
                    }
                );
            }

            vm.searchById = function(jobId) {
                vm.jobId = jobId;
                vm.email = null;
                getCandidates();
            }

            vm.searchByEmail = function (email) {
                vm.email = email;
                getCandidates();
            }

            if (infiniteMode) {
                getCandidates();
            }

            vm.openJobSearch = function (jobId) {
                const editor = {
                    view: "/App_Plugins/PhVacancies/BackOffice/vacanciesTree/atsJobSearch.html",
                    id: jobId,
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    }
                };
                editorService.open(editor);
            };

        });
})();