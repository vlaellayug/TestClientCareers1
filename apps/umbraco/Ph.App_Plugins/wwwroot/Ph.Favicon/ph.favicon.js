/**
 * Replaces the Umbraco backoffice favicon with the site's configured favicon.
 *
 * This script runs after the Angular backoffice loads and reads the favicon URL
 * from server variables (set by FaviconServerVariablesHandler.cs). It removes
 * existing favicon links and injects new ones pointing to the custom favicon.
 *
 * Note: This only affects the backoffice after login. The login page favicon
 * is handled separately by LoginFaviconMiddleware.
 */
(function () {
    'use strict';

    angular.module("umbraco").run(['$timeout', function ($timeout) {
        $timeout(function () {
            var faviconUrl = Umbraco.Sys.ServerVariables.phBackofficeFavicon?.faviconUrl;
            
            if (!faviconUrl) {
                return;
            }

            // Remove existing favicon links to prevent browser confusion
            var existingFavicons = document.querySelectorAll('link[rel*="icon"]');
            existingFavicons.forEach(function (el) {
                el.remove();
            });

            // Add the custom favicon
            var link = document.createElement('link');
            link.rel = 'icon';
            link.href = faviconUrl;
            document.head.appendChild(link);

            // Add apple-touch-icon for iOS devices
            var appleLink = document.createElement('link');
            appleLink.rel = 'apple-touch-icon';
            appleLink.href = faviconUrl;
            document.head.appendChild(appleLink);
            
        }, 1000);
    }]);
})();
