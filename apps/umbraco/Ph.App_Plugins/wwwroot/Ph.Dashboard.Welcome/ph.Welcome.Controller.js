(function () {
    'use strict';
    angular.module("umbraco").controller("Ph.Welcome.Controller",
        function ($http, userService) {

            let vm = this;

            // Because we now use Cloudflare the URL format to resize an image has changed
            vm.imageUrl = function (url) {
                try {
                    const parsedUrl = new URL(url);
                    parsedUrl.pathname = `/cdn-cgi/image/fit=cover,width=230,height=128,format=webp,quality=80${parsedUrl.pathname}`;
                    return parsedUrl.href;
                }
                catch (e) {
                    console.error("Invalid image URL format:", e);
                    return null;
                }
            }

            userService.getCurrentUser().then(function (user) {
                vm.currentUser = user;

                $http.get("/umbraco/backoffice/api/WelcomeApi/GetWelcomeApiContent").then(function (response) {
                    vm.api = JSON.parse(response.data);
                    vm.api.Welcome.WelcomeText = vm.api.Welcome.WelcomeText.replace("{{name}}", vm.currentUser.name);
                },
                    function (response) {
                        console.error(response);

                        vm.api = {
                            "Success": true,
                            "ErrorMessage": null,
                            "Welcome": {
                                "Heading": "Welcome to your careers site",
                                "WelcomeText": "<p>Welcome to your <strong>Happydance</strong> careers site.</p><p>You will find the pages you can edit in the tree on the left or you can select an option from the menu above.</p>",
                                "Alerts": []
                            },
                            "Posts": []
                        }
                    });
            });

            $http.get("/umbraco/backoffice/api/WelcomeApi/GetServerInfo").then(function (response) {
                vm.data = response.data;
            });

        });
})();