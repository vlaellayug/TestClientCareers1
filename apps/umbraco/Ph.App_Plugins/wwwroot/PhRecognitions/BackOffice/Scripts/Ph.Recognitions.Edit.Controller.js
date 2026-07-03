(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Recognitions.Edit.Controller",
        function ($scope, formHelper, notificationsService, userService, phRecognitionsResources) {
            
            let vm = this;
            vm.isLoading = true;
            vm.recognition = null;
            vm.properties = [];

            vm.close = function () {
                $scope.model.close();
            }

            vm.save = function () {

                if (!formHelper.submitForm({ scope: $scope }))
                    return;

                vm.saveButtonState = "busy";

                var model = {
                    userEmail: vm.user.email,
                    id: vm.recognition.id
                };

                angular.forEach(vm.properties, function (property) {
                    if (property.editable) {
                        model[property.alias] = property.value;
                    }                    
                });

                phRecognitionsResources.updateRecognition(model).then(function (response) {

                    notificationsService.success("Recognition successfully updated.")
                    vm.recognition = response;
                    $scope.model.refreshTable();

                    vm.saveButtonState = "success";
                    vm.isLoading = false;

                }, function () {
                    notificationsService.error("Error saving recognition.");
                    vm.saveButtonState = "init";
                });
            }

            vm.sendEmail = function () {

                vm.sendEmailButtonState = "busy";

                phRecognitionsResources.sendEmail(vm.recognition.id).then(function (response) {

                    notificationsService.success("Email successfully sent.")
                    vm.recognition = response;
                    $scope.model.refreshTable();

                    vm.sendEmailButtonState = "success";
                    vm.isLoading = false;
                }, function () {
                    notificationsService.error("Error sending recognition email.");
                    vm.sendEmailButtonState = "init";
                });
            }

            phRecognitionsResources.getRecognition($scope.model.id).then(function (data) {

                vm.recognition = data;
                vm.isLoading = false;
              
                initProperties();

            });

            userService.getCurrentUser().then(function (user) {
                vm.user = user;
            });

            const initProperties = function () {
                
                vm.properties = [    
                    {
                        alias: "id",
                        label: "Id",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.recognition.id
                    },
                    {
                        alias: "createdDateFormatted",
                        label: "Created At",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.recognition.createdDateFormatted
                    },
                    {
                        alias: "name",
                        label: "Name",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.recognition.name
                    },
                    {
                        alias: "position",
                        label: "Position",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.recognition.position
                    },
                    {
                        alias: "recipientsName",
                        label: "Recipients Name",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.recognition.recipientsName
                    },
                    {
                        alias: "recipientsEmail",
                        label: "Recipients Email",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.recognition.recipientsEmail
                    },
                    {
                        alias: "pillar",
                        label: "Pillar",
                        description: "",
                        view: "readonlyvalue",
                        value: vm.recognition.pillar
                    },
                    {
                        alias: "message",
                        label: "Message",
                        description: "",
                        validation: {
                            mandatory: true                            
                        },
                        config: {
                            maxChars: 4000,
                            rows: 4
                        },
                        view: "textarea",
                        editable: true,
                        value: vm.recognition.message
                    },                    
                    {
                        alias: "approve",
                        label: "Approve",                        
                        view: "boolean",
                        editable: true,
                        value: vm.recognition.approve ? "1" : "0",
                        description: "You can approve this recognition but will not be visible to the API until you check the <strong>Visible</strong> field"
                    },
                    {
                        alias: "visible",
                        label: "Visible",
                        view: "boolean",
                        editable: true,
                        value: vm.recognition.visible ? "1" : "0",
                        description: "If this is checked and approved, this recognition will be visible to the API"
                    },
                    {
                        alias: "updatedAt",
                        label: "Last Updated",
                        description: "The message last update date",
                        view: "readonlyvalue",
                        value: vm.recognition.updatedAt
                    },
                    {
                        alias: "approvedAt",
                        label: "Approved At",
                        description: "The date it was approved",
                        view: "readonlyvalue",
                        value: vm.recognition.approvedAt
                    },
                    {
                        alias: "emailSentAt",
                        label: "Email Sent",
                        description: "The date an email was sent",
                        view: "readonlyvalue",
                        value: vm.recognition.emailSentAt
                    }
                ];
            }
        });
})();