(function () {
    'use strict';

    // Used to display a list of job applications

    angular.module("umbraco").controller("Ph.Applications.Controller",
        function ($routeParams, navigationService, editorService, phVacancyResources, notificationsService) {

            const vm = this;
            vm.isLoading = true;
            vm.applications = [];
            vm.jobId = null;
            vm.applicationId = null;
            vm.alerts = [];

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            const getApplications = function () {
                vm.isLoading = true;

                phVacancyResources.getApplications(vm.jobId, vm.applicationId).then(function (data) {
                    vm.applications = data.Data;
                    vm.alerts = data.Alerts;
                    vm.isLoading = false;
                }, function (err) {
                    notificationsService.error(err.errorMsg);
                });

            };

            vm.submitForm = function () {
                getApplications();
            }

            vm.resetForm = function () {
                vm.jobId = vm.applicationId = null;
                getApplications();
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

            getApplications();

            vm.openCandidate = function (email) {
                const editor = {
                    view: "/App_Plugins/PhVacancies/BackOffice/vacanciesTree/candidates.html",
                    id: email,
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    }
                };
                editorService.open(editor);
            };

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