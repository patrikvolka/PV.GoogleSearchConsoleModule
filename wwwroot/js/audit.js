/*
 * SEO audit: průběh běžícího auditu na stránce přehledu.
 * Každé 3 sekundy se zeptá na AuditController.Progress a obnoví počty; po skončení auditu stránku znovu načte,
 * aby se zobrazil nový běh v seznamu. Texty jsou v data-* atributech, vkládají se přes textContent.
 */
(function () {
    'use strict';

    var panel = document.querySelector('[data-gsc-audit-progress]');
    if (!panel) {
        return;
    }

    var counts = panel.querySelector('[data-gsc-audit-counts]');
    var current = panel.querySelector('[data-gsc-audit-current]');
    var template = panel.dataset.template || '';
    var interval = 3000;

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
                        .replace('{processed}', String(data.processed))
                        .replace('{queued}', String(data.queued));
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
