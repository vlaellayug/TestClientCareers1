(function () {
    'use strict';

    // Used to input a 3rd party Mp4 video URL with preview.

    angular.module("umbraco")
        .controller("Ph.Mp4VideoUrlController",
            function ($scope, $sce, angularHelper, phVideoResources) {

                $scope.valid = false;
                $scope.additionalErrorMessage = "";

                function isValidHttpUrl(string) {
                    let url;
                    try {
                        url = new URL(string);
                    } catch (_) {
                        return false;
                    }

                    const isHttps = url.protocol === "https:";
                    if (!isHttps) {
                        $scope.additionalErrorMessage = "Please ensure the protocol is HTTPS";
                    }

                    return isHttps;
                }

                function updateForm() {
                    var form = angularHelper.getCurrentForm($scope);

                    if (form.videoUrl) {
                        form.videoUrl.$setValidity('videoUrl', $scope.valid || ($scope.model.value === undefined || $scope.model.value.length === 0));
                    }
                }

                $scope.urlBlur = function () {

                    const url = $scope.model.value;
                    $scope.valid = true;
                    $scope.additionalErrorMessage = "";

                    if (!isValidHttpUrl(url)) {
                        $scope.valid = false;
                        $scope.videoUrl = "";
                        updateForm();
                        return;
                    }

                    if (url.endsWith(".mp4")) {

                        phVideoResources.checkUrlExists(url).then(function (isValid) {

                            if (isValid) {
                                $scope.videoUrl = $sce.trustAsResourceUrl(url);
                                $scope.valid = true;
                                videoplayer.load();
                            }
                            else {
                                $scope.valid = false;
                                $scope.videoUrl = "";
                            }

                            updateForm();
                        });

                    } else {
                        $scope.valid = false;
                        $scope.videoUrl = "";
                    }

                    updateForm();

                };

                $scope.urlBlur();
            });
})();