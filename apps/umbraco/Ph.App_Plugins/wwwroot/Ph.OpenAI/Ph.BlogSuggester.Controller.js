/**
 * @ngdoc controller
 * @name Ph.BlogSuggester.Controller
 * @function
 * 
 * @description
 * Controls the Blog Suggester content app that creates blog post suggestions using OpenAI
 */

function PhBlogSuggesterController($routeParams, editorState, phOpenAIResource, userService, contentEditingHelper) {

    let vm = this;
    vm.ideas = [];
    vm.pageTitle = document.getElementById("headerName").value;
    const state = editorState.getCurrent();

    phOpenAIResource.getParentData(state).then(function (response) {
        parentData = response;
    });

    vm.generateIdeas = function () {

        vm.generateButtonState = "busy";

        const request = {
            "PageTitle": vm.pageTitle,
            "Topic": vm.topic
        };

        phOpenAIResource.generateBlogSuggestions(request).then(function (response) {
            vm.ideas = response;
            vm.generateButtonState = "success";
        });
    };

    vm.createBlogPost = function (title) {

        vm.createButtonState = "busy";

        const pageData = phOpenAIResource.getPageData(state, parentData);

        const variant = state.variants.filter(x => x.active)[0];
        let culture = null;

        if (variant) {
            culture = variant?.language?.culture; // Get the culture from the active variant if not null
        }

        userService.getCurrentUser().then(function (user) {

            const request = {
                "Name": title,
                "ParentId": state.id,
                "Alias": "blogPost",
                "Culture": culture,
                "UserId": user.id,
                "ParentAlias": pageData.parentAlias,
                "ParentTitle": pageData.parentTitle
            };

            phOpenAIResource.createBlogSuggestion(request).then(function (id) {
                vm.createButtonState = "success";
                $routeParams.create = true;
                contentEditingHelper.redirectToCreatedContent(id, false);
            });

        });
    };
}

// Register it
angular.module('umbraco').controller("Ph.BlogSuggester.Controller", PhBlogSuggesterController);