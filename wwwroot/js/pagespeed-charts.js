/*
 * Rychlost stránek a historie metrik: grafy v detailu stránky, ve srovnání stránek a v historii (Chart.js).
 * Každý <canvas data-gsc-pagespeed-chart="ID"> má data v <script type="application/json" id="ID">:
 *   { kind: 'line' | 'bar', unit: 'ms' | 'cls' | 'score' | 'count', labels: [...], yMax: číslo nebo null,
 *     datasets: [{ label, data, color, colors, threshold }] }
 * Datové řady s threshold: true jsou vodorovné čáry prahů (přerušované, bez bodů, bez tooltipu).
 * Sloupcový graf je vodorovný (dlouhé názvy stránek) a výška kontejneru se řídí počtem stránek.
 */
(function () {
    'use strict';

    var lang = document.documentElement.lang || undefined;
    var integer = new Intl.NumberFormat(lang, { maximumFractionDigits: 0 });
    var oneDecimal = new Intl.NumberFormat(lang, { minimumFractionDigits: 1, maximumFractionDigits: 1 });
    var twoDecimals = new Intl.NumberFormat(lang, { minimumFractionDigits: 2, maximumFractionDigits: 2 });

    function format(value, unit) {
        if (value === null || value === undefined || isNaN(value)) {
            return '—';
        }
        if (unit === 'ms') {
            return value < 1000 ? integer.format(value) + ' ms' : oneDecimal.format(value / 1000) + ' s';
        }
        if (unit === 'cls') {
            return twoDecimals.format(value);
        }
        return integer.format(value);
    }

    function buildDataset(source, kind) {
        if (source.threshold) {
            return {
                label: source.label,
                data: source.data,
                borderColor: source.color,
                borderWidth: 1,
                borderDash: [6, 4],
                pointRadius: 0,
                pointHoverRadius: 0,
                fill: false,
                gscThreshold: true
            };
        }
        if (kind === 'bar') {
            return {
                label: source.label,
                data: source.data,
                backgroundColor: source.colors || source.color,
                borderWidth: 0
            };
        }
        return {
            label: source.label,
            data: source.data,
            borderColor: source.color,
            backgroundColor: source.color,
            borderWidth: 2,
            pointRadius: 2,
            fill: false,
            tension: 0.2,
            spanGaps: true
        };
    }

    function render(canvas) {
        var dataElement = document.getElementById(canvas.getAttribute('data-gsc-pagespeed-chart'));
        if (!dataElement) {
            return;
        }

        var data;
        try {
            data = JSON.parse(dataElement.textContent);
        } catch (error) {
            console.error('Neplatná data grafu rychlosti stránek:', error);
            return;
        }

        var kind = data.kind === 'bar' ? 'bar' : 'line';
        if (kind === 'bar' && canvas.parentElement) {
            canvas.parentElement.style.height = Math.max(120, 60 + data.labels.length * 32) + 'px';
        }

        var valueAxis = {
            beginAtZero: true,
            ticks: {
                callback: function (value) {
                    return format(value, data.unit);
                }
            }
        };
        if (typeof data.yMax === 'number') {
            valueAxis.max = data.yMax;
        }

        new window.Chart(canvas, {
            type: kind,
            data: {
                labels: data.labels,
                datasets: data.datasets.map(function (source) {
                    return buildDataset(source, kind);
                })
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                indexAxis: kind === 'bar' ? 'y' : 'x',
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: {
                        position: 'top',
                        display: kind === 'line' || data.datasets.length > 1
                    },
                    tooltip: {
                        filter: function (item) {
                            return !item.dataset.gscThreshold;
                        },
                        callbacks: {
                            label: function (item) {
                                var value = kind === 'bar' ? item.parsed.x : item.parsed.y;
                                return item.dataset.label + ': ' + format(value, data.unit);
                            }
                        }
                    }
                },
                scales: kind === 'bar' ? { x: valueAxis } : { y: valueAxis }
            }
        });
    }

    function init() {
        if (!window.Chart) {
            return;
        }
        Array.prototype.forEach.call(document.querySelectorAll('canvas[data-gsc-pagespeed-chart]'), render);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
