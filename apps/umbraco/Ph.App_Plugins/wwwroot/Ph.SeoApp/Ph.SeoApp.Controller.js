/**
 * @ngdoc controller
 * @name Ph.SeoApp.Controller
 * @function
 * 
 * @description
 * Controls the SEO content app
 * 
 */

function PhSeoAppController($sce, $rootScope, editorState, contentResource, editorService, userService, phSeoAppResource, phContentGraderResource, phOpenAIResource, seoContentService, propertyService) {

    const debugMode = false;
    const vm = this;

    // Initialize ViewModel properties
    vm.result = null;
    vm.shareImage = null;
    vm.noIndex = false;
    vm.noSeo = false;
    vm.isLoading = true;
    vm.keywordsLoading = true;
    vm.advice = null;
    vm.runAdviser = runAdviser;
    vm.unsafe = unsafe;
    vm.openMedia = openMedia;

    const state = editorState.getCurrent();

    // Private variables
    let siteName = "Your Site";

    const keywordEditors = [
        "Umbraco.TextArea",
        "Umbraco.TextBox",
        "Umbraco.NestedContent",
        "Umbraco.BlockList",
        "Umbraco.TinyMCE",
        "Umbraco.Community.Contentment.TextInput"
    ];

    let currentVariants, culture, currentUrl;
    let img = null;

    // Fetch site name on initialization — stored as a promise so getSeoData() can await it
    const siteNamePromise = contentResource.getById(1292).then(node => {

        var orgSiteName = node?.variants?.[0].tabs?.find(tab => tab.alias == "organisation")?.properties?.find(field => field.alias == "siteName").value

        if (orgSiteName) {
            siteName = orgSiteName;
        }

    }).catch(error => {
        if (debugMode) console.error("Error fetching site name:", error);
    });

    // Listen for tab changes
    const tabChangeListener = $rootScope.$on('app.tabChange', (e, data) => {
        if (data.alias === 'phSeoApp') {
            const seoAppTab = state.apps.find(app => app.alias === 'phSeoApp');
            if (seoAppTab) {
                seoAppTab.active = true;
                getSeoData();
            }
        }
    });

    // Cleanup listener on destroy
    vm.$onDestroy = () => {
        tabChangeListener();
    };

    // Fetch SEO data
    function getSeoData() {
        if (debugMode) console.log("Fetching SEO data...");

        vm.isLoading = true;
        vm.keywordsLoading = true;
        vm.noSeo = false;
        vm.noIndex = false;

        currentVariants = state.variants.find(v => v.active);
        if (!currentVariants) {
            if (debugMode) console.warn("No active variants found.");
            return;
        }

        if (currentVariants.language) {
            culture = currentVariants.language.culture;
            currentUrl = state.urls.find(url => url.culture === culture);
        } else {
            currentUrl = state.urls[0];
        }

        if (debugMode) console.log("currentURL", currentUrl);

        if (!state.template) {
            vm.noSeo = true;
            vm.isLoading = false;
            return;
        }

        const doNotIndexProp = propertyService.getPropertyByAlias(currentVariants.tabs, "doNotIndex", debugMode);
        if (doNotIndexProp?.value === "1") {
            vm.noIndex = true;
            vm.isLoading = false;
            return;
        }

        img = getImageProperty();

        siteNamePromise.then(() => {
            const request = buildSeoRequest();

            if (debugMode) console.log("SEO Request:", request);

            phSeoAppResource.postSeoData(request)
                .then(result => {
                    if (debugMode) console.log("SEO Result:", result);
                    vm.result = processSeoResult(result);
                    vm.isLoading = false;
                })
                .catch(error => {
                    if (debugMode) console.error("Error posting SEO data:", error);
                    vm.isLoading = false;
                });
        });

        // Handle Keywords
        const content = seoContentService.getContent(currentVariants.tabs, keywordEditors, debugMode);
        if (content.length > 20) {
            const kwRequest = {
                content,
                mode: "content",
                lint: false,
                sentiment: false,
                readability: false,
                genderBias: false,
                keywords: true,
                transitionWords: false
            };

            phSeoAppResource.getKeywords(kwRequest)
                .then(result => {
                    vm.keywords = JSON.parse(result).keywords;
                    vm.keywordsLoading = false;
                })
                .catch(error => {
                    if (debugMode) console.error("Error fetching keywords:", error);
                    vm.keywords = null;
                    vm.keywordsLoading = false;
                });
        } else {
            vm.keywords = null;
            vm.keywordsLoading = false;
        }
    }

    // Build SEO Request Object
    function buildSeoRequest() {
        const markUpHtml = getMarkupHtml('bodyText');

        return {
            PageName: currentVariants.name,
            Title: getPropertyValue('metaTitle'),
            Heading: getPropertyValue('heading'),
            SiteName: siteName,
            MastStrapline: getPropertyValue('mastStrapline'),
            MetaDescription: getPropertyValue('metaDescription'),
            Summary: getPropertyValue('summary'),
            BodyText: markUpHtml,
            Url: currentUrl ? currentUrl.text : "",
            ShareImage: img?.value?.[0]?.mediaKey || null
        };
    }

    // Process SEO Result
    function processSeoResult(result) {
        return {
            ...result,
            mobileDescription: truncate(result.description, 200, true),
            description: truncate(result.description, 158, true),
            mobileTitle: truncate(result.title, 90, true)
        };
    }

    // Get Image Property
    function getImageProperty() {
        let imageProp = propertyService.getPropertyByAlias(currentVariants.tabs, "socialShareImage", debugMode);
        if (!imageProp?.value.length) {
            imageProp = propertyService.getPropertyByAlias(currentVariants.tabs, "image", debugMode);
        }
        if (!imageProp?.value.length) {
            imageProp = propertyService.getPropertyByAlias(currentVariants.tabs, "mastImage", debugMode);
        }
        return imageProp;
    }

    // Get Markup HTML
    function getMarkupHtml(alias) {
        const bodyText = propertyService.getPropertyValueByAlias(currentVariants.tabs, alias, debugMode);
        return bodyText?.markup || "";
    }

    // Get Property Value
    function getPropertyValue(alias) {
        return propertyService.getPropertyValueByAlias(currentVariants.tabs, alias, debugMode);
    }

    // Process Truncation
    function truncate(str, length, useWordBoundary) {
        if (!str) return "";
        if (str.length <= length) return str;
        const subString = str.substr(0, length - 1);
        return (useWordBoundary
            ? subString.substr(0, subString.lastIndexOf(" "))
            : subString) + " …";
    }

    // Safely bind HTML
    function unsafe(html) {
        return $sce.trustAsHtml(html);
    }

    // Open Media Editor
    function openMedia() {
        const oldState = angular.copy(state);
        const editorConfig = {
            id: vm.result.shareImageId,
            submit: () => {
                editorState.set(oldState);
                getSeoData();
                editorService.close();
            },
            close: () => {
                editorState.set(oldState);
                editorService.close();
            }
        };
        editorService.mediaEditor(editorConfig);
    }

    // Run Adviser Function
    function runAdviser() {
        vm.adviserButtonState = "busy";
        vm.adviserTitle = getAdviserTitle();

        userService.getCurrentUser()
            .then(user => {
                const userId = user.id;

                // Create advise requests
                const titleRequest = createAdviseRequest(
                    `Provide score, feedback and advice on browser title: '${vm.adviserTitle}'`,
                    userId, state, vm.adviserTitle
                );

                const descRequest = createAdviseRequest(
                    `Provide score, feedback and advice on website meta description: '${vm.result.description}'`,
                    userId, state, vm.adviserTitle
                );

                // Initialize a counter to track successful responses
                let successCount = 0;

                // Function to update the button state when both requests are successful
                const checkAllSuccess = () => {
                    successCount++;
                    if (successCount === 2) {
                        vm.adviserButtonState = "success";
                    }
                };

                // Handle title advice response
                phOpenAIResource.scoredAdvise(titleRequest)
                    .then(response => {
                        vm.titleAdviceResponse = response;
                        checkAllSuccess();
                    })
                    .catch(error => {
                        if (debugMode) console.error("Error running title adviser:", error);
                        vm.adviserButtonState = "error";
                    });

                // Handle description advice response
                phOpenAIResource.scoredAdvise(descRequest)
                    .then(response => {
                        vm.descAdviceResponse = response;
                        checkAllSuccess();
                    })
                    .catch(error => {
                        if (debugMode) console.error("Error running description adviser:", error);
                        vm.adviserButtonState = "error";
                    });
            })
            .catch(error => {
                if (debugMode) console.error("Error fetching user:", error);
                vm.adviserButtonState = "error";
            });
    }

    // Create Advise Request
    function createAdviseRequest(text, userId, state, title) {
        return {
            Text: text,
            UserId: userId,
            Alias: state?.contentTypeAlias,
            "PageTitle": title
        };
    }

    // Get Adviser Title
    function getAdviserTitle() {
        let title = getPropertyValue('metaTitle') || getPropertyValue('heading') || currentVariants.name;
        return title;
    }
}

// Register it
angular.module('umbraco').controller("Ph.SeoApp.Controller", PhSeoAppController);