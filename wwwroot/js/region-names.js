// PV.GoogleSearchConsoleModule – názvy zemí v jazyce administrace.
// Server vypisuje anglický název země a kód ISO 3166-1 alpha-2 v atributu data-gsc-region;
// skript název nahradí lokalizovaným názvem z Intl.DisplayNames (jazyk podle atributu lang stránky).
(function () {
    'use strict';

    function translate() {
        var elements = document.querySelectorAll('[data-gsc-region]');
        if (elements.length === 0 || typeof Intl === 'undefined' || !Intl.DisplayNames) {
            return;
        }

        var names;
        try {
            names = new Intl.DisplayNames([document.documentElement.lang || navigator.language], { type: 'region' });
        } catch (e) {
            return;
        }

        elements.forEach(function (element) {
            try {
                var name = names.of(element.dataset.gscRegion);
                if (name) {
                    element.textContent = name;
                }
            } catch (e) {
                // Neplatný kód – ponechat název ze serveru.
            }
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', translate);
    } else {
        translate();
    }
})();
