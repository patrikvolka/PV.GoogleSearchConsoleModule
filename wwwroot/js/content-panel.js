/*
 * Panel Google Search Console v editoru obsahu.
 * Data se načtou až ve chvíli, kdy je panel vidět (např. po přepnutí na záložku SEO), aby otevření editoru
 * nečekalo na Google a zbytečně nečerpalo kvótu API. Server vrací hotový HTML fragment (ContentPanelController),
 * texty jsou v něm už zakódované.
 */
(function () {
    'use strict';

    var panels = document.querySelectorAll('[data-gsc-content-panel]');
    if (panels.length === 0) {
        return;
    }

    function load(panel) {
        if (panel.dataset.gscLoaded) {
            return;
        }
        panel.dataset.gscLoaded = 'true';

        var body = panel.querySelector('[data-gsc-content-panel-body]');
        fetch(panel.dataset.url, {
            credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        })
            .then(function (response) {
                if (!response.ok) {
                    throw new Error('HTTP ' + response.status);
                }
                return response.text();
            })
            .then(function (html) {
                body.innerHTML = html;
            })
            .catch(function () {
                body.textContent = panel.dataset.errorText || '';
                body.classList.add('text-danger', 'small');
            });
    }

    if (!('IntersectionObserver' in window)) {
        panels.forEach(load);
        return;
    }

    var observer = new IntersectionObserver(function (entries) {
        entries.forEach(function (entry) {
            if (entry.isIntersecting) {
                observer.unobserve(entry.target);
                load(entry.target);
            }
        });
    });

    panels.forEach(function (panel) {
        observer.observe(panel);
    });
})();
