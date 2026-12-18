/*
 * Rychlost stránek: průběh běžícího měření na stránce přehledu.
 * Každých 5 sekund se zeptá na PageSpeedController.Progress a obnoví počty; po skončení měření stránku znovu načte,
 * aby se zobrazily nové výsledky. Texty jsou v data-* atributech, vkládají se přes textContent.
 */
(function () {
    'use strict';

    var panel = document.querySelector('[data-gsc-pagespeed-progress]');
    if (!panel) {
        return;
    }

    var counts = panel.querySelector('[data-gsc-pagespeed-counts]');
    var current = panel.querySelector('[data-gsc-pagespeed-current]');
    var template = panel.dataset.template || '';
    var interval = 5000;

    function poll() {
        fetch(panel.dataset.url, {
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' },
            cache: 'no-store'
        })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('HTTP ' + response.status);
                }
                return response.json();
            })
            .then(function (data) {
                if (!data.running) {
                    window.location.reload();
                    return;
                }

                if (counts) {
                    counts.textContent = template
                        .replace('{done}', String(data.done))
                        .replace('{total}', String(data.total));
                }
                if (current) {
                    current.textContent = data.currentUrl || '';
                }
                window.setTimeout(poll, interval);
            })
            .catch(function () {
                // Výpadek spojení: zkusit znovu později, stránka zůstane funkční.
                window.setTimeout(poll, interval * 3);
            });
    }

    window.setTimeout(poll, interval);
})();
