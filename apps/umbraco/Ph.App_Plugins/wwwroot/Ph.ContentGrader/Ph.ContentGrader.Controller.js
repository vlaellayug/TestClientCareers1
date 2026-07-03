/**
 * @ngdoc controller
 * @name Ph.ContentGrader.Controller
 * @function
 * 
 * @description
 * Controls the content grader content app
 * 
 */

function PhContentGraderController($sce, $scope, $rootScope, editorState, phContentGraderResource) {

    let content = "";
    let vm = this;

    vm.isLoading = true;
    vm.ok = true;
    vm.validLang = true;

    vm.unsafe = function (html) {
        return $sce.trustAsHtml(html);
    }

    const debugMode = false;

    const color = {
        red: "Red",
        amber: "Amber",
        green: "Green"
    }

    const currentVariants = editorState.current.variants.filter(function (v) {
        return v.active;
    })[0];

    if (currentVariants.language != null) {
        const culture = currentVariants.language.culture;

        if (culture.substring(0, 2) != "en") {
            vm.validLang = false;
        }
    }

    //main function
    function runGrader() {

        vm.ok = true;

        const tabs = editorState.current.variants[0].tabs;

        let heading = getPropertyFromTabsByAlias(tabs, "heading");

        if (!heading || heading.value.length < 1) {
            heading = editorState.current.variants[0]['name'];
        }

        heading = heading.value ?? "";

        if (heading) {
            heading = heading.toString().trim();
            //strip html tags, for mast heading block use cases
            heading = heading.replace(/(<([^>]+)>)/gi, "");
        }

        vm.heading = {
            title: heading,
            words: countWords(heading),
            chars: heading.length,
        }

        vm.heading.ragScore = calculateHeadingRag(vm.heading);

        const contentBlocks = getPropertyFromTabsByAlias(tabs, "contentBlocks");

        if (contentBlocks && contentBlocks.value) {
            content = "";
            content += phContentGraderResource.addContentFromArray(contentBlocks.value.contentData, debugMode);
        }

        if (content) {

            vm.isLoading = true;

            const request = {
                "content": content,
                "mode": "content",
                "lint": true,
                "sentiment": false,
                "readability": true,
                "genderBias": false,
                "keywords": true,
                "transitionWords": true
            };

            phContentGraderResource.gradeContent(request).then(function (response) {

                const result = JSON.parse(response);

                vm.isLoading = false;

                if (result.allSuccess) {

                    vm.readability = result.readability;
                    vm.linter = result.linter;
                    vm.keywords = result.keywords;
                    vm.transitionWords = result.transitionWords;
                    vm.ok = true;
                    //vm.gender = result.genderAnalysis;

                    let alertType = "info";
                    let badgeCount = 0;

                    if (result.readability.result.ragScore === color.red || result.readability.result.ragScore === color.amber) {
                        badgeCount++;
                    }

                    if (result.linter.result.ragScore === color.red || result.linter.result.ragScore === color.amber) {
                        badgeCount++;
                    }

                    if (vm.heading.ragScore === color.red || vm.heading.ragScore === color.amber) {
                        badgeCount++;
                    }

                    if (result.readability.result.ragScore === color.red || result.linter.result.ragScore === color.red || vm.heading.ragScore === color.red || vm.transitionWords.score.ragScore === color.red) {
                        alertType = "alert"
                    } else {
                        alertType = "warning"
                    }

                    $scope.model.badge = {
                        count: badgeCount, // the number for the badge - anything non-zero triggers the badge
                        type: alertType // optional: determines the badge color - "warning" = dark yellow, "alert" = red, anything else = blue (matching the top-menu background color)
                    };
                }

            });

        } else {
            vm.ok = false;
            vm.isLoading = false;
        }
    }

    //main function dependencies
    function getPropertyFromTabsByAlias(tabs, alias) {

        let item;

        tabs.some(tab => {
            item = getPropertyByAlias(tab.properties, alias);
            return item;
        });

        return item;
    };

    function getPropertyByAlias(properties, alias) {
        return properties.filter(function (item) {
            return item.alias === alias;
        })[0];
    };

    function countWords(str) {
        return str.trim().split(/\s+/).length;
    }

    function calculateHeadingRag(heading) {

        if ((heading.chars < 30 || heading.chars > 100) || (heading.words < 5 || heading.words > 20)) {
            return color.red;
        }
        else if ((heading.chars < 45 || heading.chars > 75) || (heading.words < 8 || heading.words > 12)) {
            return color.amber;
        }
        else {
            return color.green;
        }
    }

    $rootScope.$on('app.tabChange', (e, data) => {

        if (data.alias === 'phContentGrader') {
            vm.isLoading = true;
            runGrader();
        }
    });

    runGrader(); // run on first load
}

// Register it
angular.module('umbraco').controller("Ph.ContentGrader.Controller", PhContentGraderController).directive('phcgBadge', function () {
    return {
        restrict: 'E',
        scope: {
            v: '='
        },
        link: function (scope, element, attrs) {
        },
        templateUrl: '/App_Plugins/Ph.ContentGrader/badgeTemplate.html'
    };
});