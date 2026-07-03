(function () {
    'use strict';

    // Used to edit create a new setting config

    angular.module("umbraco").controller("Ph.Config.Create.Controller",
        function ($scope, formHelper, notificationsService, userService, phConfigResources) {

            let vm = this;
            vm.isLoading = true;
            vm.setting = null;
            vm.properties = [];
            vm.environment = $scope.model.environment;

            vm.close = function () {
                $scope.model.close();
            }

            vm.save = function () {

                if (!formHelper.submitForm({ scope: $scope }))
                    return;

                vm.saveButtonState = "busy";

                let setting = {
                    UserId: vm.user.id,
                    Environment: $scope.model.environment
                };

                angular.forEach(vm.properties, function (property) {
                    if (property.editable) {
                        setting[property.alias] = property.value;
                    }
                });

                setting.Deletable = !!parseInt(setting.Deletable); // 1 or 0 to boolean

                phConfigResources.createSetting(setting).then(function (response) {

                    if (response.Success) {
                        notificationsService.success(response.Message);
                    }
                    else {
                        notificationsService.error(response.Message);
                    }

                    $scope.model.refreshTable();
                    vm.isLoading = false;
                    vm.saveButtonState = "success";
                    $scope.model.close();

                }, function () {
                    notificationsService.error("Error creating Setting.");
                });
            }

            const initForm = function() {
                vm.setting = {
                    "Id": null,
                    "Value": null,
                    "Deletable": 0
                }
                vm.isLoading = false;
                initProperties();
            };

            userService.getCurrentUser().then(function (user) {
                vm.user = user;
            });

            const initProperties = function () {

                vm.properties = [
                    {
                        alias: "Id",
                        label: "Key",
                        description: "The key Id",
                        validation: {
                            mandatory: true
                        },
                        config: {
                            maxChars: 255
                        },
                        view: "textbox",
                        editable: true,
                        value: vm.setting.Id
                    },
                    {
                        alias: "Value",
                        label: "Value",
                        description: "The new value",
                        validation: {
                            mandatory: true
                        },
                        config: {
                            rows: 8
                        },
                        view: "textarea",
                        editable: true,
                        value: vm.setting.Value,
                    },
                    {
                        alias: "Deletable",
                        label: "Deletable?",
                        view: "boolean",
                        editable: true,
                        value: vm.setting.Deletable,
                        description: "Whether this can be deleted"
                    },

                ];
            }

            initForm();
        });
})();
