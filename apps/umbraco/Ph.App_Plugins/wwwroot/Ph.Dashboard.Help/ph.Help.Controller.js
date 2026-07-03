(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Help.Controller",
        function (userService) {

            let vm = this;

            userService.getCurrentUser().then(function (user) {
                vm.currentUser = user;
            });

            vm.hasSectionAccess = function(name) {
                return vm.currentUser.allowedSections.includes(name);
            }

        });
})();