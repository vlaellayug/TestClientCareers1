(function () {
    'use strict';

    // Open AI Adviser Editor

    angular.module("umbraco")
        .controller("Ph.Adviser.Controller",
            function ($scope, userService, phOpenAIResource, editorState) {
                let vm = this;

                $scope.valid = true;
                $scope.model.hideLabel = true;
                const config = $scope.model.config;

                vm.adviseButtonState = vm.suggestButtonState = vm.clipboardButtonState = "init";
                vm.buttonDisabled = false;
                vm.alertText = null;
                vm.suggester = false;
                vm.openAIConfig = Umbraco.Sys.ServerVariables.phFeaturesConfig.OpenAI;
                vm.running = false;
                vm.pageTitle = document.getElementById("headerName").value;

                const state = editorState.getCurrent();

                let previousFields = {
                    heading: "",
                    content: ""
                };

                function updateButtonDisabledState() {
                    const fields = getFieldsToCheck();

                    if (!fields) {
                        vm.buttonDisabled = true;
                        return;
                    }

                    const headingEmpty = !fields.heading || fields.heading.trim().length === 0;
                    const contentEmpty = !fields.content || fields.content.trim().length === 0;

                    vm.buttonDisabled = headingEmpty && contentEmpty;
                }

                // checks if all requests have completed
                function checkCompleted(completed, checking) {
                    if (completed === checking) {
                        vm.adviseButtonState = "success";
                    }
                };

                // displays an alert message
                function displayAlert(text, style = "warning", adviseButtonState = "init") {
                    vm.alertStyle = style;
                    vm.alertText = text;
                    vm.adviseButtonState = adviseButtonState;
                }

                // displays an alert if there is no content or an error
                function displayNoContentAlert() {
                    displayAlert("Sorry, we are experiencing issues finding the content to analyse", "danger");
                }

                // gets the first RTE content from the parent element, returning plain text or null if not found
                function getRichTextContentAsTextFrom(parentElement) {

                    const rte = parentElement.querySelectorAll('.umb-rte:not(.heading-editor-rte)');

                    if (rte && rte.length) {
                        const rteiFrame = rte[0].getElementsByTagName("iframe")[0];

                        if (rteiFrame) {
                            return rteiFrame.contentWindow.document.body.innerText;
                        }
                    }

                    return null;
                }

                function stripTags(html) {
                    let doc = new DOMParser().parseFromString(html, 'text/html');
                    return doc.body.textContent || "";
                }

                function fieldsAreSame(current, previous) {
                    return current.heading === previous.heading && current.content === previous.content;
                }

                // This checks the target in config to decide which fields to check
                function getFieldsToCheck() {

                    let fields = {
                        heading: "",
                        content: ""
                    };

                    if (config.target === "WIDGET") {

                        const panel = document.getElementsByClassName("umb-group-panel__content")[0];

                        if (panel) {
                            const headingElem = [].filter.call(panel.getElementsByTagName('input'), el => el.id === "heading")[0];

                            if (headingElem) {
                                fields.heading = headingElem.value;
                            }

                            const textElem = panel.getElementsByTagName('textarea')[0];

                            if (textElem) {
                                fields.content = textElem.value;
                                return fields;
                            }

                            fields.content = getRichTextContentAsTextFrom(panel);
                        }

                        return fields;
                    }

                    const blockElem = document.getElementsByClassName("umb-block-editor")[0];

                    if (blockElem) {
                        const headingElem = [].filter.call(blockElem.getElementsByTagName('input'), el => el.id === "heading")[0];

                        if (headingElem) {
                            fields.heading = stripTags(headingElem.value);
                        }

                        fields.content = getRichTextContentAsTextFrom(blockElem);
                    }

                    return fields;
                }

                $scope.$watch(
                    function () {
                        return getFieldsToCheck();
                    },
                    function () {
                        updateButtonDisabledState();
                    },
                    true
                );

                vm.runAdviser = function () {

                    vm.running = true;

                    const fields = getFieldsToCheck();

                    if (!fields) {
                        displayNoContentAlert();
                        return;
                    }

                    if (fieldsAreSame(fields, previousFields)) {
                        return;
                    }

                    vm.adviseButtonState = "busy";
                    vm.alertText = null;
                    vm.suggester = false;

                    let checking = 0;
                    let completed = 0;

                    userService.getCurrentUser().then(function (user) {

                        if (fields.heading.length > 1) {

                            let request = {
                                Text: "Provide feedback on heading: '" + fields.heading + "'",
                                PageTitle: vm.pageTitle,
                                UserId: user.id,
                                Alias: state?.contentTypeAlias
                            };

                            checking++;

                            phOpenAIResource.advise(request).then(function (response) {
                                vm.headingResponse = response.Text;
                                completed++;
                                checkCompleted(completed, checking);
                                vm.suggester = true;
                            });
                        }

                        if (fields.content && fields.content.length > 1) {

                            let request = {
                                Text: "Provide feedback on content: '" + fields.content + "'",
                                MaxTextLength: 2048,
                                PageTitle: vm.pageTitle,
                                UserId: user.id,
                                Alias: state?.contentTypeAlias
                            };

                            checking++;

                            phOpenAIResource.advise(request).then(function (response) {
                                vm.contentResponse = response.Text;
                                completed++;
                                checkCompleted(completed, checking);
                            });
                        }

                        previousFields = fields;

                        if (checking === 0) {
                            displayAlert("You currently have no content to analyse. Get typing!", "warning");
                        }
                    });
                };

                vm.runSuggester = function () {

                    const fields = getFieldsToCheck();

                    if (fields.heading.length > 1) {

                        vm.suggestButtonState = "busy";

                        userService.getCurrentUser().then(function (user) {

                            let request = {
                                Text: "Generate short paragraph of text to match the headline: '" + fields.heading + "'",
                                UserId: user.id
                            };

                            phOpenAIResource.advise(request).then(function (response) {
                                vm.suggestionHeading = fields.heading;
                                vm.suggestionResponse = response.Text;
                                vm.suggestButtonState = "success";
                                vm.clipboardButtonState = "init";
                                document.getElementById("ph-suggested-text").style.borderColor = "#f3f3f5";
                            });

                        });
                    }
                };

                vm.copySuggestionSuccess = function () {
                    document.getElementById("ph-suggested-text").style.borderColor = "#2bc37c";
                    vm.clipboardButtonState = "success";
                };

                vm.copySuggestionError = function () {
                    vm.clipboardButtonState = "error";
                };

                updateButtonDisabledState();
            });
})();