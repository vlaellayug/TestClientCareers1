(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Job.Controller",
        function ($scope, phVacancyResources, notificationsService) {

            const vm = this;
            vm.isLoading = true;
            vm.id = $scope.model.id;
            vm.treeControl = {};
            vm.jsonString = '';

            phVacancyResources.getVacancyJson($scope.model.id).then(function (data) {
                GetJobCacheInfo();
                vm.job = JSON.parse(data);
                vm.jsonString = JSON.stringify(vm.job, null, 2);
                vm.isLoading = false;
            });

            vm.clearCache = function () {
                phVacancyResources.deleteCachedJob($scope.model.id).then(function () {
                    GetJobCacheInfo();
                });
            }

            vm.expandAll = function () {
                if (vm.treeControl && typeof vm.treeControl.expandAll === 'function') {
                    vm.treeControl.expandAll();
                }
            }

            vm.collapseAll = function () {
                if (vm.treeControl && typeof vm.treeControl.collapseAll === 'function') {
                    vm.treeControl.collapseAll();
                }
            }

            vm.copyToClipboard = function () {
                copyJsonToClipboard(vm.jsonString);
            }

            function copyJsonToClipboard(jsonString) {
                if (!jsonString) {
                    return;
                }

                if (navigator.clipboard && navigator.clipboard.writeText) {
                    navigator.clipboard.writeText(jsonString)
                        .then(function () {
                            notificationsService.success('Copied', 'JSON copied to clipboard');
                        })
                        .catch(function () {
                            copyJsonToClipboardFallback(jsonString);
                        });

                    return;
                }

                copyJsonToClipboardFallback(jsonString);
            }

            function copyJsonToClipboardFallback(jsonString) {
                const textArea = document.createElement('textarea');
                textArea.value = jsonString;
                textArea.style.position = 'fixed';
                textArea.style.left = '-9999px';
                document.body.appendChild(textArea);
                textArea.select();

                try {
                    document.execCommand('copy');
                    notificationsService.success('Copied', 'JSON copied to clipboard');
                } catch (err) {
                    notificationsService.error('Error', 'Failed to copy to clipboard');
                }

                document.body.removeChild(textArea);
            }

            function GetJobCacheInfo() {
                phVacancyResources.getJobCacheInfo($scope.model.id).then(function (data) {
                    vm.cacheInfo = data;
                });
            }

        });

})();
