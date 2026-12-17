// PV.GoogleSearchConsoleModule – dashboard: graf vývoje kliknutí a zobrazení v čase.
// Data i lokalizované popisky připravuje server do <script type="application/json" data-gsc-chart-data>
// (data jsou už naformátovaná podle kultury uživatele). S čerstvými daty server posílá incompleteFrom: index
// prvního neúplného dne; od něj se čára kreslí přerušovaně a tooltip ukazuje poznámku.
(function () {
    'use strict';

    function init() {
        var dataElement = document.querySelector('[data-gsc-chart-data]');
        var canvas = document.getElementById('gsc-overview-chart');
        if (!dataElement || !canvas || !window.Chart) {
            return;
        }

        var data;
        try {
            data = JSON.parse(dataElement.textContent);
        } catch (error) {
            console.error('Neplatná data grafu Google Search Console:', error);
            return;
        }

        // Čerstvá data: úseky končící v neúplném dni se kreslí přerušovaně a popisek dne dostane poznámku.
        var incompleteFrom = typeof data.incompleteFrom === 'number' ? data.incompleteFrom : -1;
        function isIncomplete(index) {
            return incompleteFrom >= 0 && index >= incompleteFrom;
        }
        var segment = {
            borderDash: function (ctx) {
                return isIncomplete(ctx.p1DataIndex) ? [6, 4] : undefined;
            }
        };

        new window.Chart(canvas, {
            type: 'line',
            data: {
                labels: data.labels,
                datasets: [{
                    label: data.i18n.clicks,
                    data: data.clicks,
                    borderColor: '#4285f4',
                    backgroundColor: 'rgba(66, 133, 244, 0.1)',
                    borderWidth: 2,
                    fill: false,
                    tension: 0.1,
                    segment: segment
                }, {
                    label: data.i18n.impressions,
                    data: data.impressions,
                    borderColor: '#ea4335',
                    backgroundColor: 'rgba(234, 67, 53, 0.1)',
                    borderWidth: 2,
                    fill: false,
                    tension: 0.1,
                    segment: segment,
                    yAxisID: 'y1'
                }]
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                plugins: {
                    legend: { position: 'top' },
                    tooltip: {
                        callbacks: {
                            footer: function (items) {
                                return items.length && isIncomplete(items[0].dataIndex) ? data.i18n.incomplete : '';
                            }
                        }
                    }
                },
                interaction: {
                    mode: 'index',
                    intersect: false
                },
                scales: {
                    x: {
                        title: { display: true, text: data.i18n.date }
                    },
                    y: {
                        type: 'linear',
                        position: 'left',
                        beginAtZero: true,
                        title: { display: true, text: data.i18n.clicks }
                    },
                    y1: {
                        type: 'linear',
                        position: 'right',
                        beginAtZero: true,
                        title: { display: true, text: data.i18n.impressions },
                        grid: { drawOnChartArea: false }
                    }
                }
            }
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
