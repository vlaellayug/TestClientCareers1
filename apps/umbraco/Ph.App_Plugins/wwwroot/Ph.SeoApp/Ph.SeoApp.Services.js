(function () {
    'use strict';

    angular.module('umbraco.resources')
        .service('seoContentService', function (phContentGraderResource) {
            this.getContent = function (tabs, keywordEditors, debugMode) {
                let content = "";
                tabs.forEach((tab, tIndex) => {
                    tab.properties.forEach((prop, pIndex) => {
                        if (debugMode) {
                            console.log(`Tab[${tIndex}] Property:`, prop);
                        }

                        if (!prop.alias.includes('Script') && keywordEditors.includes(prop.editor)) {
                            if (debugMode) {
                                console.log("Editor:", prop.editor);
                            }

                            if (prop.value != null) {
                                if (Array.isArray(prop.value)) {
                                    content += phContentGraderResource.addContentFromArray(prop.value, debugMode);
                                } else if (Array.isArray(prop.value.contentData)) {
                                    content += phContentGraderResource.addContentFromArray(prop.value.contentData, debugMode);
                                } else {
                                    if (debugMode) {
                                        console.log("prop.value =", prop.value);
                                    }
                                    content += `${prop.value} `;
                                }
                            }
                        }
                    });
                });

                return content ? content.replace("[object Object]", "").trim() : "";
            };
        })
        .service('propertyService', function () {
            this.getPropertyByAlias = function (tabs, alias, debugMode) {
                if (debugMode) {
                    console.log("getPropertyByAlias:", alias);
                }

                for (let tab of tabs) {
                    const property = tab.properties.find(prop => prop.alias === alias);
                    if (property) {
                        return property;
                    }
                }
                return null;
            };

            this.getPropertyValueByAlias = function (tabs, alias, debugMode) {
                if (debugMode) {
                    console.log("getPropertyValueByAlias:", alias);
                }

                const prop = this.getPropertyByAlias(tabs, alias, debugMode);
                if (!prop) return "";

                return prop.value?.markup !== undefined ? prop.value.markup : prop.value;
            };
        });
})();