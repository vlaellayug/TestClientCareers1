(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.LogHistory.Controller",
        function ($routeParams, navigationService, phVacancyResources, userService) {

            const vm = this;
            vm.selectedDate = null;
            vm.log = null;
            vm.umbLogSearch = false;
            let logSearchVisible = false;
            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            // only show umbraco log search box to admins

            userService.getCurrentUser().then(function (user) {
                vm.umbLogSearch = logSearchVisible = user.userGroups.includes('admin');
            });

            phVacancyResources.getImportLogHistory().then(function (data) {
                vm.logHistory = data;

                // creates the dropdown list keys

                vm.dateKeys = Object.keys(vm.logHistory).sort(function (a, b) {
                    // Sort dates in descending order (latest first)
                    return new Date(b) - new Date(a);
                });
            });

            // Gets an indvidual log entry by Id

            vm.getLogById = function (id) {

                vm.umbLogSearch = false;
                phVacancyResources.getImportLogHistoryById(id).then(function (data) {
                    if (data) {
                        vm.logDate = data.DateStarted;
                        vm.log = JSON.parse(data.MessagesJson);
                    }
                    else {
                        console.error(`No data was returned for log ${id}`)
                    }
                });
            }

            // Adds a day on to the selected date to get the date range

            vm.getEndDate = function () {

                const startDate = new Date(vm.selectedDate);

                // seconds * minutes * hours * milliseconds = 1 day 
                const day = 60 * 60 * 24 * 1000;

                var endDate = new Date(startDate.getTime() + day);

                return new Date(endDate);
            }

            // clears the log, which hides it

            vm.goBack = function () {
                vm.umbLogSearch = logSearchVisible;
                vm.log = null;
            }

        });
})();