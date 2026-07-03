(function () {
    'use strict';

    // Angular module for video URL input and validation
    angular.module("umbraco")
        .controller("Ph.VideoUrlController", function (phVideoResources, $scope, $sce, angularHelper) {

            // Initialize scope variables
            $scope.valid = false;
            $scope.additionalErrorMessage = "";
            $scope.inputUrl = '';

            // Initialize model value and handle legacy data formats
            function initModelValue() {
                if (typeof $scope.model.value === "object") {
                    $scope.inputUrl = $scope.model.value.InputUrl || '';
                } else if ($scope.model.value) {
                    $scope.inputUrl = $scope.model.value;
                    $scope.model.value = { InputUrl: $scope.model.value };
                }
            }

            // Validate if a URL is HTTPS
            function isValidHttpsUrl(urlString) {
                try {
                    const url = new URL(urlString);
                    if (url.protocol !== "https:") {
                        $scope.additionalErrorMessage = "Please ensure the protocol is HTTPS";
                        return false;
                    }
                    return true;
                } catch {
                    return false;
                }
            }

            // Update the form validity state
            function updateFormValidity() {
                const form = angularHelper.getCurrentForm($scope);
                if (form && form.videoUrl) {
                    const isEmpty = !$scope.inputUrl;
                    form.videoUrl.$setValidity('videoUrl', $scope.valid || isEmpty);
                }
            }

            // Handle URL input blur event
            $scope.urlBlur = function () {
                const url = $scope.inputUrl;
                $scope.additionalErrorMessage = "";

                if (!url) {
                    $scope.model.value = {};
                    $scope.valid = false;
                    updateFormValidity();
                    return;
                }

                if (!isValidHttpsUrl(url)) {
                    $scope.valid = false;
                    updateFormValidity();
                    return;
                }

                phVideoResources.getVideoFromUrl(url).then(videoResult => {
                    if (videoResult) {
                        $scope.model.value = videoResult;
                        $scope.inputUrl = videoResult.InputUrl;
                        $scope.embedUrl = $sce.trustAsResourceUrl(videoResult.EmbedUrl);
                        $scope.valid = true;
                    } else {
                        $scope.model.value = {};
                        $scope.embedUrl = "";
                        $scope.valid = false;
                    }
                    updateFormValidity();
                });
            };

            // Initialize the model and trigger initial blur event
            initModelValue();
            $scope.urlBlur();
        });
})();
