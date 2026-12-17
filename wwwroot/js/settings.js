// PV.GoogleSearchConsoleModule – editor na stránce Nastavení OrchardCore: test připojení s výsledkem v toastu.
(function () {
    'use strict';

    // Toast se stejným markupem, jaký TheAdmin používá pro notifikace z INotifier.
    function showToast(anchor, success, message, closeText) {
        if (!window.bootstrap || !window.bootstrap.Toast) {
            alert(message);
            return;
        }

        var container = document.querySelector('.oc-notify-toast-container');
        if (!container) {
            container = document.createElement('div');
            container.className = 'toast-container position-fixed p-3 oc-notify-toast-container';
            // Pro případ, že stránka nemá žádnou notifikaci a styl kontejneru z TheAdmin chybí.
            container.style.insetInlineStart = 'auto';
            container.style.insetInlineEnd = '1rem';
            container.style.zIndex = '1080';
            // Stejné místo jako u TheAdmin (zóna Messages nad obsahem stránky).
            anchor.before(container);
        }

        var toastElement = document.createElement('div');
        toastElement.className = 'toast border-0 shadow ' + (success ? 'message-success text-bg-success' : 'message-error text-bg-danger');
        toastElement.setAttribute('role', 'alert');
        toastElement.setAttribute('aria-live', 'assertive');
        toastElement.setAttribute('aria-atomic', 'true');
        toastElement.dataset.bsAutohide = success ? 'true' : 'false';
        toastElement.dataset.bsDelay = '5000';

        var row = document.createElement('div');
        row.className = 'd-flex';
        var body = document.createElement('div');
        body.className = 'toast-body';
        body.textContent = message;
        var close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close btn-close-white me-2 m-auto';
        close.dataset.bsDismiss = 'toast';
        close.setAttribute('aria-label', closeText);
        row.append(body, close);
        toastElement.appendChild(row);
        container.appendChild(toastElement);

        window.bootstrap.Toast.getOrCreateInstance(toastElement).show();
        toastElement.addEventListener('hidden.bs.toast', function () { toastElement.remove(); }, { once: true });
    }

    // Hodnoty formuláře pro test připojení: pole editoru bez prefixu driveru (např. "GoogleSearchConsoleSettings.SiteUrl"
    // → "SiteUrl") a antiforgery token. Pole ostatních částí stránky nastavení se neposílají.
    function buildTestData(form, prefix) {
        var source = new FormData(form);
        if (!prefix) {
            return source;
        }

        var data = new FormData();
        var start = prefix + '.';
        source.forEach(function (value, name) {
            if (name === '__RequestVerificationToken') {
                data.append(name, value);
            } else if (name.indexOf(start) === 0) {
                data.append(name.substring(start.length), value);
            }
        });
        return data;
    }

    function init() {
        var button = document.getElementById('gsc-test-connection');
        if (!button) {
            return;
        }

        var anchor = button.closest('[data-gsc-settings]') || button.form;

        button.addEventListener('click', function () {
            var originalText = button.textContent;
            button.textContent = button.dataset.testingText;
            button.disabled = true;

            // Formulář obsahuje i antiforgery token; test použije neuložené hodnoty.
            fetch(button.dataset.url, {
                method: 'POST',
                body: buildTestData(button.form, button.dataset.prefix)
            })
                .then(function (response) {
                    if (!response.ok) {
                        throw new Error('HTTP ' + response.status);
                    }
                    return response.json();
                })
                .then(function (data) {
                    showToast(anchor, data.success, data.message, button.dataset.closeText);
                })
                .catch(function (error) {
                    console.error('Test připojení selhal:', error);
                    showToast(anchor, false, button.dataset.errorText, button.dataset.closeText);
                })
                .finally(function () {
                    button.textContent = originalText;
                    button.disabled = false;
                });
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
