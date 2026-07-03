(function () {
    'use strict';

    window.addEventListener('DOMContentLoaded', function () {

        //
        //GLOBAL VARS
        //
        
        // Get the computed style of the root element (:root or html) for accessing css variables
        const rootStyles = getComputedStyle(document.documentElement);

        const nav = document.getElementById('js-nav'),
            header = document.getElementById('header');

        if (nav && header) {
            // toggle css class on opening the mobile nav
            nav.addEventListener('show.bs.collapse', function () {
                header.classList.add('is-open')
            });

            nav.addEventListener('hide.bs.collapse', function () {
                header.classList.remove('is-open')
            });
        }

        // when the navbar is expanded, click the top link to take you to the page.
        const dropdownLinks = document.querySelectorAll('.navbar-nav .dropdown-toggle:not(.btn)');
        dropdownLinks.forEach(function (link) {
            link.addEventListener('click', function () {
                if (window.matchMedia('(min-width: 992px)').matches) {
                    window.location = link.href;
                }
            });
        })

        // Responsive Tables
        const contentTable = document.querySelectorAll('.cms-content table');
        if (contentTable) {
            contentTable.forEach(function (table) {
                table.classList.add('table');
                let wrapper = document.createElement('div');
                wrapper.classList.add('table-responsive');
                table.parentNode.insertBefore(wrapper, table);
                wrapper.appendChild(table);
            });
        }

        //Range Slider Input
        const ranges = document.querySelectorAll("input[type=range]")
        const rangeProgressColour = rootStyles.getPropertyValue('--rangeProgressColour').trim();
        const rangeTrackColour = rootStyles.getPropertyValue('--rangeTrackColour').trim();
        ranges.forEach(function (range) {
            const rangeValue = range.value;
            function handleRangeInput(e) {
                if (range.max != "" || range.max != null) {
                    const progress = (e / range.max) * 100;
                    range.style.background = `linear-gradient(to right, ${rangeProgressColour} ${progress}%, ${rangeTrackColour} ${progress}%)`;
                }            
            }
            range.addEventListener("input", (event) => {
                const rangeValueEvent = event.target.value;
                handleRangeInput(rangeValueEvent);
            })
            handleRangeInput(rangeValue);
        })

        // Opens FAQ item via anchor
        const hash = window.location.hash.substring(1);
        if (hash.length && hash.lastIndexOf("collapse", 0) === 0) {
            document.getElementById(hash).classList.add('show');
            document.querySelector('.accordion-button[data-bs-target="#' + hash + '"]').classList.remove('collapsed');
        }

        //Handle accordion focus
        // Get all accordion collapse elements
        var collapseElements = document.querySelectorAll('.accordion .collapse');
        // Function to handle the "shown" event
        function handleCollapseShown(event) {
            var current = event.target;
            // Scroll down to the current opened collapse element (compensating for fixed header with 200)
            var topOffset = current.getBoundingClientRect().top + window.pageYOffset - 200;
            window.scrollTo({
                top: topOffset,
                behavior: 'smooth'
            });
        }
        // Attach event listeners to all collapse elements
        collapseElements.forEach(function (collapse) {
            collapse.addEventListener('shown.bs.collapse', handleCollapseShown);
        });

        // Hides the site alert, when clicked
        const siteAlert = document.getElementById('js-sitealert');

        if (siteAlert) {
            siteAlert.addEventListener('closed.bs.alert', function () {
                Cookies.set("alert", '1', { sameSite: 'strict', secure: true });
            });

            if (Cookies.get("alert")) {
                siteAlert.style.display = 'none';
            }
        }

        // Add event listener to handle screen size changes
        window.addEventListener('resize', function () {
            initializeSwiper();
        });

        //multi select fields
        const multiSelects = document.querySelectorAll('.js-select');
        multiSelects.forEach(el => new TomSelect(el, {
            plugins: {
                remove_button: {
                    title: 'Remove',
                    label: '<span class="remove-inner"><span class="visually-hidden">Remove</span>X</span>',
                }
            },
            onItemAdd: function () {
                this.setTextboxValue('');
                this.refreshOptions();
                tabIndex();
            },
            maxOptions: null
        }));

        //change tabindex for tomselect remove button so keyboard uses can access it
        function tabIndex() {
            var remove = document.querySelectorAll('.remove');
            if (remove.length > 0) {
                remove.forEach(rem => {
                    const parentDataValue = rem.parentElement.getAttribute('data-value');
                    rem.tabIndex = '0';                    
                    if (parentDataValue !== null) {
                        rem.setAttribute('aria-label', 'Delete ' + parentDataValue);
                    }
                })
            }
        }
        tabIndex();


        // Check if the user prefers reduced motion
        const prefersReducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)");
    });
})();