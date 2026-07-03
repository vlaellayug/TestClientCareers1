(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.OpenAI.Dash.Controller",
        function (phOpenAIResource) {

            let vm = this;

            vm.stats = null;

            const fetchMonthlyStats = function () {
                phOpenAIResource.getMonthlyTokenSums().then(function (data) {
                    vm.stats = data;
                });
            };

            fetchMonthlyStats();

        });
})();