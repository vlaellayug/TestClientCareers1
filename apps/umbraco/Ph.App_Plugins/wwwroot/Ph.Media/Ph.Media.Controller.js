(function () {
    'use strict';

    angular.module("umbraco")
        .controller("Ph.Media.Controller",
            function (phMediaResources, notificationsService, navigationService) {
                var vm = this;
                vm.isLoading = false;

                // Handles button click

                vm.addAltText = function () {

                    if (!window.confirm("This may take some time. Are you sure?")) {
                        return;
                    }

                    vm.buttonState = "busy";
                    vm.isLoading = true;

                    // calls API service

                    phMediaResources.addAltText().then(function (response) {

                        vm.isLoading = false;
                        vm.buttonState = "success";

                        if (response.ErrorCount > 0) {
                            notificationsService.warning(response.Message);
                        }
                        else { // OK
                            notificationsService.success(response.Message);
                        }

                        vm.close();

                    });
                }

                vm.close = function () {
                    navigationService.hideDialog();
                }

            });
})();