(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Recognitions.Controller",
        function ($routeParams, notificationsService, editorService, overlayService, phRecognitionsResources) {

            let vm = this;
            vm.isLoading = false;
            vm.currentPage = 1;
            vm.totalPages = 1;
            vm.pageSize = 20;
            vm.searchQuery = "";
            vm.items = [];

            vm.showVisibleFilter = false;
            vm.showApproveFilter = false;
            vm.emailSentFilter = false;

            vm.visibleFilter = [
                { key: 'true', name: 'Yes', selected: false },
                { key: 'false', name: 'No', selected: false }
            ];
            vm.approveFilter = [
                { key: 'true', name: 'Yes', selected: false },
                { key: 'false', name: 'No', selected: false }
            ];
            vm.emailSentFilter = [
                { key: 'true', name: 'Yes', selected: false },
                { key: 'false', name: 'No', selected: false }
            ];

            vm.searchVisiblity = null;
            vm.searchIsApproved = null;
            vm.searchEmailSent = null;

            // Gets the recognitions and displays the table
            const getRecognitions = function () {
                vm.isLoading = true;

                phRecognitionsResources.getRecognitions(vm.currentPage, vm.pageSize, vm.searchQuery, vm.searchVisibility, vm.searchIsApproved, vm.searchEmailSent).then(function (data) {
                    vm.items = data.items;
                    vm.isLoading = false;
                    vm.vacanciesTable = true;
                    vm.totalItems = data.totalCount;
                    vm.itemCount = vm.items.length;
                    vm.totalPages = Math.ceil(vm.totalItems / vm.pageSize);                    
                });
            };

            function openConfirmOverlay(content, confirmType, doMethod) {

                var options = {
                    title: 'Confirmation',
                    content: content,
                    disableBackdropClick: true,
                    disableEscKey: true,
                    confirmType: confirmType, // type of confirmation.
                    submit: function () {
                        overlayService.close();
                        doMethod();
                    }
                };

                overlayService.confirm(options);

            }

            vm.edit = function (id) {
                const editor = {
                    view: "/App_Plugins/PhRecognitions/BackOffice/recognitionsTree/edit.html",
                    id: id,
                    size: "medium",
                    submit: function () {
                        editorService.close();
                    },
                    close: function () {
                        editorService.close();
                    },
                    refreshTable: function () {
                        getRecognitions();
                    }
                };
                editorService.open(editor);
            };

            vm.search = function () {

                vm.currentPage = 1;
                getRecognitions();

            };

            vm.clearSearch = function () {
                vm.searchQuery = "";
                vm.currentPage = 1;
                getRecognitions();
            }

            // Pagination functions
            vm.prevPage = function () {
                if (vm.currentPage > 1) {
                    vm.currentPage--;
                    getRecognitions();
                }
            };

            vm.nextPage = function () {
                if (vm.currentPage < vm.totalPages) {
                    vm.currentPage++;
                    getRecognitions();
                }
            };
            vm.setPage = function (pageNumber) {
                vm.currentPage = pageNumber;
                getRecognitions();
            }

            vm.delete = function (id) {
                openConfirmOverlay(`Are you sure you want to delete record with id #${id}?`, null, function () {

                    vm.isLoading = true;

                    phRecognitionsResources.deleteRecognition(id)
                        .then(function (response) {

                            if (response) {
                                notificationsService.success("Recognition successfully deleted!");
                                getRecognitions();
                            }
                            else {
                                notificationsService.error("There is an error deleting the record.");
                                vm.isLoading = false;
                            }
                        });

                });    
            }

            vm.toggleFilter = function (type) {
                switch (type) {
                    case "visible":
                        vm.showVisibleFilter = !vm.showVisibleFilter;
                        vm.showApproveFilter = false;   
                        vm.showEmailSentFilter = false;   
                        break;
                    case "approve":
                        vm.showApproveFilter = !vm.showApproveFilter;
                        vm.showVisibleFilter = false;
                        vm.showEmailSentFilter = false; 
                        break;  
                    case "emailSent":
                        vm.showEmailSentFilter = !vm.showEmailSentFilter; 
                        vm.showApproveFilter = false;
                        vm.showVisibleFilter = false;
                        break; 
                }
            }

            vm.setVisibleFilter = function(){

                var label = vm.getFilterLabel(vm.visibleFilter);
                vm.searchVisibility = label === 'All' ? null : label === 'Yes';

                vm.currentPage = 1;
                getRecognitions();

            }

            vm.setApproveFilter = function () {

                var label = vm.getFilterLabel(vm.approveFilter);
                vm.searchIsApproved = label === 'All' ? null : label === 'Yes';

                vm.currentPage = 1;
                getRecognitions();

            }

            vm.setEmailSentFilter = function () {

                var label = vm.getFilterLabel(vm.emailSentFilter);
                vm.searchEmailSent = label === 'All' ? null : label === 'Yes';

                vm.currentPage = 1;
                getRecognitions();

            }

            vm.getFilterLabel = function (items) {

                // every item is selected
                if (items.every(item => item.selected))
                    return "All";

                // nothing selected
                if (items.every(item => !item.selected))
                    return "All";

                var name = items.filter(item => item.selected)
                    .map(item => item.name)
                    .join(',');
                
                return name;
            }

            getRecognitions();
        });
})();