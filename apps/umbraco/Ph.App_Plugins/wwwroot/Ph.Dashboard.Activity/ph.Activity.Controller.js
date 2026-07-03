(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Activity.Controller",
        function (phActivityResources, userService) {

            let vm = this;

            vm.activity = null;
            vm.mode = false;
            vm.currentUser = null;

            userService.getCurrentUser().then(function (user) {
                vm.currentUser = user;
            });

            const fetchActivity = function (userId) {
                phActivityResources.getActivity(userId, 20).then(function (data) {
                    vm.activity = data;
                });

                if (userId) {
                    vm.heading = "Recent Activity by " + vm.currentUser.name;
                }
                else {
                    vm.heading = "All Recent Activity";
                }
            };

            vm.toggleMode = function () {
                vm.mode = !vm.mode;

                if (vm.mode) {
                    fetchActivity(vm.currentUser.id);
                }
                else {
                    fetchActivity(null);
                }
            };

            fetchActivity(null);
        });
})();