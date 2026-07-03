function PhHeadingEditorController($scope, $q, assetsService, $timeout, tinyMceService, tinyMceAssets, $element, validationMessageService) {

    //$scope.model.config.htmlEnabled = 1;
    //$scope.model.config.boldEnabled = 1;

    var unsubscribe = [];
    $scope.isLoading = true;

    //To id the html textarea we need to use the datetime ticks because we can have multiple rte's per a single property alias
    // because now we have to support having 2x (maybe more at some stage) content editors being displayed at once. This is because
    // we have this mini content editor panel that can be launched with MNTP.
    $scope.textAreaHtmlId = $scope.model.alias + "_" + String.CreateGuid();

    let editorConfig = tinyMceService.defaultPrevalues();
    let width = 10;
    let height = 1;

    $scope.containerWidth = "auto";
    $scope.containerHeight = "auto";
    $scope.containerOverflow = "inherit";

    let promises = [];

    // we need to make sure that the element is initialized before we can init TinyMCE, because we find the placeholder by ID, so it needs to be appended to document before.
    let initPromise = $q((resolve, reject) => {
        this.$onInit = resolve;
    });

    promises.push(initPromise);

    if ($scope.model.config.htmlEnabled == 1) {
        initTinyMce();
    }
    else {
        initTextBox();
    }

    function initTextBox() {

        if (!$scope.model.value) {
            $scope.model.value = "";
        }

        // 512 is the maximum number that can be stored
        // in the database, so set it to the max, even
        // if no max is specified in the config
        $scope.maxChars = Math.min($scope.model.config.maxChars || 512, 512);
        $scope.charsCount = 0;
        $scope.nearMaxLimit = false;
        $scope.validLength = true;

        $scope.$on("formSubmitting", function () {

            if (!$scope.model.value) {
                $scope.model.value = "";
            }

            if ($scope.validLength === true) {
                $scope.textboxFieldForm.textbox.$setValidity("maxChars", true);
            } else {
                $scope.textboxFieldForm.textbox.$setValidity("maxChars", false);
            }
        });

        function checkLengthVadility() {
            $scope.validLength = $scope.charsCount <= $scope.maxChars;
        }

        $scope.change = function () {
            if ($scope.model.value) {
                $scope.charsCount = $scope.model.value.length;
                checkLengthVadility();
                $scope.nearMaxLimit = $scope.validLength && $scope.charsCount > Math.max($scope.maxChars * .8, $scope.maxChars - 25);
            }
            else {
                $scope.charsCount = 0;
                checkLengthVadility();
            }
        }
        $scope.model.onValueChanged = $scope.change;
        $scope.change();

        validationMessageService.getMandatoryMessage($scope.model.validation).then(function (value) {
            $scope.mandatoryMessage = value;
        });
    }

    function initTinyMce() {
        let toolbarItems = [];

        if ($scope.model.config.boldEnabled == 1) {
            toolbarItems.push("bold");
        }

        if ($scope.model.config.italicEnabled == 1) {
            toolbarItems.push("italic");
        }

        //queue file loading
        tinyMceAssets.forEach(function (tinyJsAsset) {
            promises.push(assetsService.loadJs(tinyJsAsset, $scope));
        });

        //stores a reference to the editor
        let tinyMceEditor = null;

        promises.push(tinyMceService.getTinyMceEditorConfig({
            htmlId: $scope.textAreaHtmlId,
            stylesheets: ["heading"],
            toolbar: toolbarItems,
            mode: "distraction-free"
        }));

        //wait for queue to end
        $q.all(promises).then(function (result) {

            var standardConfig = result[promises.length - 1];

            if (height !== null) {
                standardConfig.plugins.splice(standardConfig.plugins.indexOf("autoresize"), 1);
            }

            //create a baseline Config to extend upon
            let baseLineConfigObj = {
                maxImageSize: editorConfig.maxImageSize,
                width: width,
                height: height
            };

            baseLineConfigObj.setup = function (editor) {

                //set the reference
                tinyMceEditor = editor;

                tinyMceEditor.on('init', function (e) {
                    $timeout(function () {
                        $scope.isLoading = false;
                    });
                });
                tinyMceEditor.on("focus", function () {
                    $element[0].dispatchEvent(new CustomEvent('umb-rte-focus', { composed: true, bubbles: true }));
                });
                tinyMceEditor.on("blur", function () {
                    $element[0].dispatchEvent(new CustomEvent('umb-rte-blur', { composed: true, bubbles: true }));
                });

                //initialize the standard editor functionality for Umbraco
                tinyMceService.initializeEditor({
                    editor: editor,
                    toolbar: editorConfig.toolbar,
                    model: $scope.model,
                    currentFormInput: $scope.rteForm.modelValue
                });
            };

            Utilities.extend(baseLineConfigObj, standardConfig);

            // Readonly mode
            baseLineConfigObj.toolbar = $scope.readonly ? false : baseLineConfigObj.toolbar;
            baseLineConfigObj.readonly = $scope.readonly ? 1 : baseLineConfigObj.readonly;

            // We need to wait for DOM to have rendered before we can find the element by ID.
            $timeout(function () {
                tinymce.init(baseLineConfigObj);
            }, 150);

            //listen for formSubmitting event (the result is callback used to remove the event subscription)
            unsubscribe.push($scope.$on("formSubmitting", function () {
                if (tinyMceEditor !== undefined && tinyMceEditor != null && !$scope.isLoading) {

                    // Replace paragraphs with BR

                    let content = tinyMceEditor.getContent();

                    content = content.replace(/<p>(.*)<\/p>/g, "$1<br>");
                    content = content.replace(/(?:<br>\s*){2,}/g, '<br>')

                    // Remove trailing BR

                    const lastBr = content.lastIndexOf("<br>");
                    if (lastBr > 0) {
                        content = content.substring(0, lastBr);
                    }

                    // Strip HTML tags apart from those in whitelist

                    content = stripHTMLTags(content, ["br", "strong", "em"]);

                    $scope.model.value = content;
                }
            }));

            $scope.focus = function () {
                tinyMceEditor.focus();
            }

            //when the element is disposed we need to unsubscribe!
            // NOTE: this is very important otherwise if this is part of a modal, the listener still exists because the dom
            // element might still be there even after the modal has been hidden.
            $scope.$on('$destroy', function () {
                for (var i = 0; i < unsubscribe.length; i++) {
                    unsubscribe[i]();
                }
                if (tinyMceEditor !== undefined && tinyMceEditor != null) {
                    if ($element) {
                        $element[0]?.dispatchEvent(new CustomEvent('blur', { composed: true, bubbles: true }));
                    }
                    tinyMceEditor.destroy()
                }
            });

        });
    }

    function stripHTMLTags(inputString, whitelist) {
        const tagRegex = /<\/?([a-z][a-z0-9]*)\b[^>]*>/gi;

        return inputString.replace(tagRegex, function (match, tag) {
            if (whitelist.includes(tag.toLowerCase())) {
                return match; // Return whitelisted tag
            } else {
                return ''; // Remove non-whitelisted tag
            }
        });
    }

}

angular.module("umbraco").controller("Ph.HeadingEditorController", PhHeadingEditorController);
