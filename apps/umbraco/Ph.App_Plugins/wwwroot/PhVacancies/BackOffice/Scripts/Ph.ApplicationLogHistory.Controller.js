(function () {
    'use strict';

    angular.module("umbraco").controller("Ph.ApplicationLogHistory.Controller",
        function ($routeParams, navigationService, phVacancyResources, notificationsService) {

            const vm = this;
            vm.isLoading = true;

            vm.monthlyTotals = [];
            vm.selectedMonthErrors = null;
            vm.selectedMonthLabel = "";

            // object to hold the sum of all historical months
            vm.grandTotals = {
                Total: 0,
                Success: 0,
                Error: 0,
                Rate: 0,
                Sessions: 0,
                Conversions: 0,
                ConvRate: 0
            };

            navigationService.syncTree({ tree: $routeParams.tree, path: [], forceReload: false });

            function calculatePercentage(part, total) {
                if (!total || total === 0) return 0;
                return Math.round((part / total) * 100 * 10) / 10;
            }

            function loadHistoricalData() {
                vm.isLoading = true;
                vm.monthlyTotals = [];
                vm.mtdTotals = null;

                // 1. Fetch historical closed months
                phVacancyResources.getMonthlyTotals().then(function (data) {
                    data.forEach(function (m) {
                        m.SuccessRate = calculatePercentage(m.SuccessCount, m.TotalCount);
                        m.ConversionRate = calculatePercentage(m.DistinctGroupCount - m.DistinctErrorGroupCount, m.DistinctGroupCount);
                    });

                    vm.monthlyTotals = data;
                    vm.calculateGrandTotals(); // Recalculate with what we have
                    vm.isLoading = false;
                }, function (err) {
                    notificationsService.error("Error", "Failed to load historical totals.");
                    vm.isLoading = false;
                });

                // 2. Fetch the 'Open' current month
                phVacancyResources.getCurrentMonthTotals().then(function (mtd) {
                    mtd.SuccessRate = calculatePercentage(mtd.SuccessCount, mtd.TotalCount);
                    mtd.ConversionRate = calculatePercentage(mtd.DistinctGroupCount - mtd.DistinctErrorGroupCount, mtd.DistinctGroupCount);
                    mtd.IsLive = true;

                    vm.mtdTotals = mtd;
                    vm.calculateGrandTotals(); // Recalculate to include MTD
                });
            }

            // 3. Centralized summation logic
            vm.calculateGrandTotals = function () {
                let sumTotal = 0, sumSuccess = 0, sumSessions = 0, sumConversions = 0;

                // Sum up the closed months
                vm.monthlyTotals.forEach(function (m) {
                    sumTotal += m.TotalCount;
                    sumSuccess += m.SuccessCount;
                    sumSessions += m.DistinctGroupCount;
                    sumConversions += (m.DistinctGroupCount - m.DistinctErrorGroupCount);
                });

                // Add the MTD row if it has loaded
                if (vm.mtdTotals) {
                    sumTotal += vm.mtdTotals.TotalCount;
                    sumSuccess += vm.mtdTotals.SuccessCount;
                    sumSessions += vm.mtdTotals.DistinctGroupCount;
                    sumConversions += (vm.mtdTotals.DistinctGroupCount - vm.mtdTotals.DistinctErrorGroupCount);
                }

                // Assign to VM for the footer row
                vm.grandTotals.Total = sumTotal;
                vm.grandTotals.Success = sumSuccess;
                vm.grandTotals.Rate = calculatePercentage(sumSuccess, sumTotal);
                vm.grandTotals.Sessions = sumSessions;
                vm.grandTotals.Conversions = sumConversions;
                vm.grandTotals.ConvRate = calculatePercentage(sumConversions, sumSessions);
            };

            vm.viewMonthlyErrors = function (year, month) {
                vm.selectedMonthLabel = year + "-" + (month < 10 ? '0' + month : month);
                vm.selectedMonthErrors = null;

                phVacancyResources.getMonthlyErrors(year, month).then(function (data) {
                    vm.selectedMonthErrors = data;
                });
            };

            loadHistoricalData();
        });
})();