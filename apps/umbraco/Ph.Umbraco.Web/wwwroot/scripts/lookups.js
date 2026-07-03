(() => {
    "use strict";

    // Used to update the lookup filter select lists dynamically based on the selected values.
    // It works in conjunction with Ph.Modules.JobsBoard.Controllers.LookupApiController.

    window.addEventListener("DOMContentLoaded", () => {

        // Get the select elements
        const countrySelect = document.getElementById("l-country");
        const regionSelect = document.getElementById("l-region");
        const locationSelect = document.getElementById("l-location");
        const teamSelect = document.getElementById("l-team");
        const subTeamSelect = document.getElementById("l-subteam");

        // Get the current culture and API base path
        const culture = document.documentElement.lang;
        const apiBasePath = "/JobsApi/";

        // Update regions and locations (cities) when country selection changes.
        if (countrySelect && regionSelect && locationSelect) {
            countrySelect.addEventListener("change", (event) => {
                clearOptions(regionSelect);
                clearOptions(locationSelect);

                const selectedCountries = event.target.selectedOptions;
                populateSelectList(selectedCountries, "GetRegionsForCountry", regionSelect, culture);
                populateSelectList(selectedCountries, "GetLocationsForCountry", locationSelect, culture);
            }, false);
        }

        // Update locations when region selection changes.
        if (regionSelect && locationSelect) {
            regionSelect.addEventListener("change", (event) => {
                clearOptions(locationSelect);

                const selectedRegions = event.target.selectedOptions;
                populateSelectList(selectedRegions, "GetLocationsForRegion", locationSelect, culture);
            }, false);
        }

        // Optionally update sub-teams when team selection changes.
        if (subTeamSelect && teamSelect) {
            teamSelect.addEventListener("change", (event) => {
                clearOptions(subTeamSelect);

                const selectedTeams = event.target.selectedOptions;
                populateSelectList(selectedTeams, "GetSubTeamsForTeam", subTeamSelect, culture);
            }, false);
        }

        /**
         * Populates the provided Tom Select list by calling the Lookup API controller endpoint.
         *
         * @param {HTMLOptionsCollection} selectedOptions - The selected options of the select list.
         * @param {string} apiPath - The API endpoint (relative to apiBasePath).
         * @param {HTMLElement} selectList - The select element to populate.
         * @param {string} culture - The current culture.
         */
        async function populateSelectList(selectedOptions, apiPath, selectList, culture) {
            const values = Array.from(selectedOptions).map(option => option.value);

            // this is the data sent in the body of the POST request
            const data = {
                "Culture": culture,
                "Values": values
            };

            try {
                const response = await fetch(apiBasePath + apiPath, {
                    method: "POST",
                    headers: {
                        "Accept": "application/json",
                        "Content-Type": "application/json",
                        "x-ph": "internal"
                    },
                    body: JSON.stringify(data)
                });

                const options = await response.json();

                if (selectList.tomselect) {
                    const instance = selectList.tomselect;
                    instance.clearOptions();
                    options.forEach(opt => {
                        instance.addOption({ value: opt, text: opt });
                    });
                }
            } catch (error) {
                console.error(`Error updating select list with ${apiPath}`, error);
            }
        }

        // Clears the options (selected items) of the provided Tom Select list.
        function clearOptions(list) {
            if (list?.tomselect) {
                list.tomselect.clear();
            }
        };
    });
})();
