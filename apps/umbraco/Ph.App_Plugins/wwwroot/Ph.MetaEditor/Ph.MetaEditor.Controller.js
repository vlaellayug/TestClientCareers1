(function () {
    'use strict';
    function phMetaEditorController($scope, validationMessageService, editorState, userService, phOpenAIResource) {

        // Initialize config
        $scope.model.config = $scope.model.config || {};

        // Initialize scope variables
        $scope.maxChars = $scope.model.config.maxChars || 0;
        $scope.maxCharsLimit = $scope.model.config.maxChars > 0;
        $scope.charsCount = 0;
        $scope.nearMaxLimit = false;
        $scope.validLength = true;
        $scope.reset = false;

        // Safely access configEnabled
        $scope.configEnabled = Umbraco?.Sys?.ServerVariables?.phFeaturesConfig?.OpenAI?.SeoAdviser || false;

        let parentData = {};

        $scope.metaDescription = "";
        $scope.originalDescription = $scope.model.value;

        const state = editorState.getCurrent();

        if (state.ModelState == null) { // probably preview in doctype editor
            return;
        }

        $scope.enabled = state.id > 0;

        // Fetch parent data with error handling
        phOpenAIResource.getParentData(state).then(function (response) {
            parentData = response;
        }).catch(function (error) {
            console.log("No parent data found (which is fine if root node): ", error);
        });


        // Generate Meta Description
        $scope.generateMetaDescription = function () {
            getMetaDescription();
        }

        function getMetaDescription() {
            $scope.buttonGenerate = 'busy';

            // Synchronous call
            const pageData = phOpenAIResource.getPageData(state, parentData);

            // Proceed with fetching the current user
            userService.getCurrentUser().then(function (user) {
                const request = {
                    "PageId": state.id,
                    "Culture": pageData.culture,
                    "UserId": user.id,
                    "SimulateResponse": false,
                    "Alias": pageData.alias,
                    "PageTitle": pageData.pageTitle,
                    "ParentAlias": pageData.parentAlias,
                    "ParentTitle": pageData.parentTitle
                };

                // Generate Meta Description
                phOpenAIResource.generateMetaDescription(request).then(function (response) {
                    if (response.HasText) {
                        $scope.buttonGenerate = "success";
                        $scope.metaDescription = response.Text;
                    } else {
                        $scope.buttonGenerate = "danger";
                    }
                }).catch(function (error) {
                    console.warn("Error generating meta description:", error);
                    $scope.buttonGenerate = "danger";
                });

            }).catch(function (error) {
                console.warn("Error fetching current user:", error);
                $scope.buttonGenerate = "danger";
            });
        }

        // Use Suggestion
        $scope.useSuggestion = function () {
            $scope.model.value = $scope.metaDescription;
            $scope.metaDescription = "";
            if ($scope.originalDescription) {
                $scope.reset = true;
            }
        }

        // Delete Suggestion
        $scope.deleteSuggestion = function () {
            $scope.metaDescription = "";
        }

        // Reset Meta Description
        $scope.resetMetaDescription = function () {
            $scope.model.value = $scope.originalDescription;
            $scope.reset = false;
        }

        // Handle form submission
        $scope.$on("formSubmitting", function () {
            if ($scope.textareaFieldForm && $scope.textareaFieldForm.textarea) {
                $scope.textareaFieldForm.textarea.$setValidity("maxChars", $scope.validLength);
            } else {
                console.warn("textareaFieldForm is not defined.");
            }
        });

        // Check Length Validity
        function checkLengthValidity() {
            $scope.validLength = !($scope.maxCharsLimit && $scope.charsCount > $scope.maxChars);
        }

        // Constants for nearMaxLimit calculation
        const NEAR_MAX_PERCENTAGE = 0.8;
        const NEAR_MAX_CHAR_THRESHOLD = 50;

        // Handle changes
        $scope.change = function () {
            if ($scope.model.value) {
                $scope.charsCount = $scope.model.value.length;
                checkLengthValidity();
                $scope.nearMaxLimit = $scope.maxCharsLimit && $scope.validLength &&
                    $scope.charsCount > Math.max($scope.maxChars * NEAR_MAX_PERCENTAGE, $scope.maxChars - NEAR_MAX_CHAR_THRESHOLD);
            }
        }

        // Assign change handler
        $scope.model.onValueChanged = $scope.change;
        $scope.change();

        // Fetch mandatory message with error handling
        validationMessageService.getMandatoryMessage($scope.model.validation).then(function (value) {
            $scope.mandatoryMessage = value;
        }).catch(function (error) {
            console.error("Error fetching mandatory message:", error);
            // Optionally set a default message
            $scope.mandatoryMessage = "This field is required.";
        });
    }

    phMetaEditorController.$inject = ['$scope', 'validationMessageService', 'editorState', 'userService', 'phOpenAIResource'];
    angular.module('umbraco').controller("Ph.MetaEditor.Controller", phMetaEditorController);
})();
