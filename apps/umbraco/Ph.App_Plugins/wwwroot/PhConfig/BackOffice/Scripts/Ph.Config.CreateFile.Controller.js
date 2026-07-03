(function () {
    'use strict';

    angular.module("umbraco").controller("Ph.Config.CreateFile.Controller",
        function ($scope, notificationsService, userService, phConfigResources) {

            let vm = this;
            vm.isLoading = false;
            vm.environment = $scope.model.environment;
            vm.setting = {
                id: "",
                deletable: false,
                file: null
            };

            vm.close = function () {
                $scope.model.close();
            };

            vm.setFile = function (files) {
                vm.setting.file = files && files.length ? files[0] : null;
                $scope.$applyAsync();
            };

            vm.save = function () {
                if (!vm.setting.id || !vm.setting.file) {
                    notificationsService.error("Add a key and choose a file before saving.");
                    return;
                }

                vm.saveButtonState = "busy";

                readFileAsBase64(vm.setting.file).then(function (contentBase64) {
                    phConfigResources.uploadFileSetting({
                        Id: vm.setting.id,
                        Environment: $scope.model.environment,
                        Env: $scope.model.environment ? $scope.model.environment.charAt(0).toUpperCase() : "A",
                        UserId: vm.user.id,
                        Deletable: vm.setting.deletable,
                        FileName: vm.setting.file.name,
                        ContentType: vm.setting.file.type,
                        ContentBase64: contentBase64
                    }).then(function (response) {
                        if (response.Success) {
                            notificationsService.success(response.Message);
                        }
                        else {
                            notificationsService.error(response.Message);
                        }

                        $scope.model.refreshTable();
                        vm.saveButtonState = "success";
                        $scope.model.close();
                    }, function () {
                        vm.saveButtonState = "error";
                        notificationsService.error("Error uploading file setting.");
                    });
                }, function () {
                    vm.saveButtonState = "error";
                    notificationsService.error("Error reading selected file.");
                });
            };

            userService.getCurrentUser().then(function (user) {
                vm.user = user;
            });

            function readFileAsBase64(file) {
                return new Promise(function (resolve, reject) {
                    const reader = new FileReader();

                    reader.onload = function () {
                        const result = reader.result || "";
                        const base64 = result.toString().split(",")[1] || "";
                        resolve(base64);
                    };

                    reader.onerror = reject;
                    reader.readAsDataURL(file);
                });
            }
        });
})();
