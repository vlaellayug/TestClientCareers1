(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Analytics.Controller",
        function ($sce, phSeoResources) {

            let vm = this;
            vm.config = {};
            vm.iFrameSrc = "xxxx";
            vm.isLoading = true;

            phSeoResources.getAnalyticsConfig().then(function (data) {
                vm.config = data;
                vm.isLoading = false;

                if (vm.config.HasReport) {
                    vm.iFrameSrc = $sce.trustAsResourceUrl(data.ReportUrl);
                }
                else {
                    vm.iFrameSrc = null;
                }

            }, function (response) {
                //console.log(response);
            });
        });
})();