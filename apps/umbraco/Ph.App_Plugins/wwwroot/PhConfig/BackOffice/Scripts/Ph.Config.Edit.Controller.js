(function () {
    'use strict';

    // Used to edit an existing setting config

    angular.module("umbraco").controller("Ph.Config.Edit.Controller",
        function ($scope, formHelper, notificationsService, userService, phConfigResources) {

            let vm = this;
            vm.isLoading = true;
            vm.setting = null;
            vm.properties = [];
            vm.environment = $scope.model.environment;
            vm.key = phConfigResources.getKeyFromSession();

            vm.close = function () {
                $scope.model.close();
            }

            vm.setFile = function (files) {
                vm.replacementFile = files && files.length ? files[0] : null;
                $scope.$applyAsync();
            };

            vm.save = function () {

                if (!formHelper.submitForm({ scope: $scope }))
                    return;

                vm.saveButtonState = "busy";

                let setting = {
                    UserId: vm.user.id,
                    Id: $scope.model.id,
                    Env: $scope.model.env
                };

                angular.forEach(vm.properties, function (property) {
                    if (property.editable) {
                        setting[property.alias] = property.value;
                    }
                });

                setting.Deletable = !!parseInt(setting.Deletable); // 1 or 0 to boolean

                // An empty Value means "do not change the stored value" — used when the editor only
                // wants to toggle the Deletable flag.
                if (setting.Value === "" || setting.Value === undefined) {
                    setting.Value = null;
                }

                if (vm.setting.ValueType === "File") {
                    if (!vm.replacementFile) {
                        // No replacement file supplied — just persist the Deletable flag change.
                        phConfigResources.updateSetting({
                            Id: $scope.model.id,
                            Env: $scope.model.env,
                            UserId: vm.user.id,
                            Deletable: setting.Deletable,
                            Value: null
                        }).then(function (response) {
                            if (response.Success) {
                                notificationsService.success(response.Message);
                            }
                            else {
                                notificationsService.error(response.Message);
                            }

                            $scope.model.refreshTable();
                            vm.isLoading = false;
                            $scope.model.close();
                        }, function () {
                            notificationsService.error("Error saving Setting");
                        });

                        return;
                    }

                    readFileAsBase64(vm.replacementFile).then(function (contentBase64) {
                        phConfigResources.uploadFileSetting({
                            Id: $scope.model.id,
                            Env: $scope.model.env,
                            UserId: vm.user.id,
                            Deletable: setting.Deletable,
                            FileName: vm.replacementFile.name,
                            ContentType: vm.replacementFile.type,
                            ContentBase64: contentBase64
                        }).then(function (response) {
                            if (response.Success) {
                                notificationsService.success(response.Message);
                            }
                            else {
                                notificationsService.error(response.Message);
                            }

                            $scope.model.refreshTable();
                            vm.isLoading = false;
                            $scope.model.close();
                        }, function () {
                            notificationsService.error("Error saving file setting");
                        });
                    }, function () {
                        notificationsService.error("Error reading selected file.");
                    });

                    return;
                }

                phConfigResources.updateSetting(setting).then(function (response) {

                    if (response.Success) {
                        notificationsService.success(response.Message);
                    }
                    else {
                        notificationsService.error(response.Message);
                    }

                    $scope.model.refreshTable();
                    vm.isLoading = false;
                    $scope.model.close();

                }, function () {
                    notificationsService.error("Error saving Setting");
                });
            }

            vm.addKey = function () {
                phConfigResources.validateKey(vm.key).then(function (ok) {

                    if (ok) {
                        phConfigResources.addKeyToSession(vm.key);
                        phConfigResources.getEncryptedValue(vm.key, $scope.model.id, $scope.model.env).then(function (encryptedValue) {
                            vm.properties[1].value = encryptedValue;
                        });
                    }
                    else {
                        vm.key = null;
                        notificationsService.error("The key you entered is not valid");
                    }
                });
            };

            phConfigResources.getSetting($scope.model.id, $scope.model.env).then(function (data) {
                vm.setting = data;
                vm.isLoading = false;
                initProperties();
            });

            userService.getCurrentUser().then(function (user) {
                vm.user = user;
            });

            const initProperties = function () {

                if (vm.setting.ValueType === "File") {
                    vm.properties = [
                        {
                            alias: "Id",
                            label: "Key",
                            description: "",
                            view: "readonlyvalue",
                            value: vm.setting.Id
                        },
                        {
                            alias: "FileName",
                            label: "File Name",
                            description: "",
                            view: "readonlyvalue",
                            value: vm.setting.FileName
                        },
                        {
                            alias: "ContentLength",
                            label: "Size",
                            description: "",
                            view: "readonlyvalue",
                            value: vm.setting.ContentLength + " bytes"
                        },
                        {
                            alias: "Sha256Hash",
                            label: "SHA-256",
                            description: "",
                            view: "readonlyvalue",
                            value: vm.setting.Sha256Hash
                        },
                        {
                            alias: "Deletable",
                            label: "Deletable?",
                            view: "boolean",
                            editable: true,
                            value: vm.setting.Deletable ? 1 : 0,
                            description: "Whether this can be deleted"
                        },
                        {
                            alias: "Updated",
                            label: "Last Updated",
                            description: "",
                            view: "readonlyvalue",
                            value: vm.setting.Updated
                        },
                        {
                            alias: "UserLogin",
                            label: "Updated By",
                            description: "",
                            view: "readonlyvalue",
                            value: vm.setting.UserLogin
                        }
                    ];

                    return;
                }

                vm.properties = [
                    {
                        alias: "Id",
                        label: "Key",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.setting.Id
                    },
                    {
                        alias: "CurrentValue",
                        label: "Current Value",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.setting.CurrentValue
                    },
                    {
                        alias: "Value",
                        label: "Value",
                        description: "The new value. Leave empty to keep the existing value (useful when only toggling Deletable).",
                        config: {
                            maxChars: 1024,
                            rows: 2
                        },
                        view: "textarea",
                        editable: true,
                        value: vm.setting.Value
                    },
                    {
                        alias: "Deletable",
                        label: "Deletable?",
                        view: "boolean",
                        editable: true,
                        value: vm.setting.Deletable ? 1 : 0,
                        description: "Whether this can be deleted"
                    },
                    {
                        alias: "Updated",
                        label: "Last Updated",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.setting.Updated
                    },
                    {
                        alias: "UserLogin",
                        label: "Updated By",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.setting.UserLogin
                    }
                ];
            }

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
