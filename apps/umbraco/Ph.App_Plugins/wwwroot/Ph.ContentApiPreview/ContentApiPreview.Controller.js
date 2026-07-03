(function () {
    'use strict';

    /**
     * @ngdoc controller
     * @name Ph.ContentApiPreview.Controller
     * @description
     * Controls the ContentApi Preview content app.
     * Displays the JSON response from the custom ContentApi for the current content node.
     */
    function ContentApiPreviewController($scope, $http, $routeParams, $rootScope, editorState, notificationsService) {
        const vm = this;
        const apiBaseUrl = '/umbraco/backoffice/PhContentApi/Preview/GetContent';

        // View model properties
        vm.isLoading = true;
        vm.hasError = false;
        vm.errorMessage = '';
        vm.jsonResponse = null;
        vm.jsonString = '';
        vm.isPublished = false;
        vm.showPreview = false;
        vm.culture = null;
        vm.treeControl = {}; // Control object for JSON tree directive

        // Public methods
        vm.fetchContent = fetchContent;
        vm.toggleVersion = toggleVersion;
        vm.copyToClipboard = copyToClipboard;
        vm.expandAll = expandAll;
        vm.collapseAll = collapseAll;

        // Initialize
        init();

        function init() {
            const state = editorState.getCurrent();

            if (!state) {
                showError('Unable to get current editor state');
                return;
            }

            // Get culture from route params
            vm.culture = $routeParams.cculture || $routeParams.mculture || null;

            // Determine if content is published
            const activeVariant = state.variants ? state.variants.find(v => v.active) : null;
            if (activeVariant) {
                // Content is published if state is not 'Draft' and not 'NotCreated'
                vm.isPublished = activeVariant.state !== 'Draft' && activeVariant.state !== 'NotCreated';
            }

            // Fetch content - show published if published, preview if not
            vm.showPreview = !vm.isPublished;
            fetchContent();

            // Listen for content saved event to refresh
            const unsubscribe = $rootScope.$on('content.saved', function () {
                // Re-check publish status
                const currentState = editorState.getCurrent();
                if (currentState) {
                    const variant = currentState.variants ? currentState.variants.find(v => v.active) : null;
                    if (variant) {
                        vm.isPublished = variant.state !== 'Draft' && variant.state !== 'NotCreated';
                    }
                }
                fetchContent();
            });

            // Cleanup on destroy
            $scope.$on('$destroy', function () {
                unsubscribe();
            });
        }

        function fetchContent() {
            const state = editorState.getCurrent();

            if (!state || !state.key) {
                showError('Unable to get content ID');
                return;
            }

            vm.isLoading = true;
            vm.hasError = false;

            const params = {
                id: state.key,
                preview: vm.showPreview
            };

            if (vm.culture) {
                params.culture = vm.culture;
            }

            $http.get(apiBaseUrl, { params: params })
                .then(function (response) {
                    vm.jsonResponse = response.data;
                    vm.jsonString = JSON.stringify(response.data, null, 2);
                    vm.isLoading = false;
                })
                .catch(function (error) {
                    const message = error.data?.error || error.statusText || 'Unknown error';
                    showError('Failed to fetch content: ' + message);
                });
        }

        function toggleVersion() {
            fetchContent();
        }

        function copyToClipboard() {
            if (!vm.jsonString) {
                return;
            }

            navigator.clipboard.writeText(vm.jsonString)
                .then(function () {
                    notificationsService.success('Copied', 'JSON copied to clipboard');
                })
                .catch(function () {
                    // Fallback for older browsers
                    const textArea = document.createElement('textarea');
                    textArea.value = vm.jsonString;
                    textArea.style.position = 'fixed';
                    textArea.style.left = '-9999px';
                    document.body.appendChild(textArea);
                    textArea.select();
                    try {
                        document.execCommand('copy');
                        notificationsService.success('Copied', 'JSON copied to clipboard');
                    } catch (err) {
                        notificationsService.error('Error', 'Failed to copy to clipboard');
                    }
                    document.body.removeChild(textArea);
                });
        }

        function expandAll() {
            if (vm.treeControl && typeof vm.treeControl.expandAll === 'function') {
                vm.treeControl.expandAll();
            }
        }

        function collapseAll() {
            if (vm.treeControl && typeof vm.treeControl.collapseAll === 'function') {
                vm.treeControl.collapseAll();
            }
        }

        function showError(message) {
            vm.isLoading = false;
            vm.hasError = true;
            vm.errorMessage = message;
        }
    }

    // Inject dependencies
    ContentApiPreviewController.$inject = [
        '$scope',
        '$http',
        '$routeParams',
        '$rootScope',
        'editorState',
        'notificationsService'
    ];

    // Register controller
    angular.module('umbraco').controller('Ph.ContentApiPreview.Controller', ContentApiPreviewController);
})();
