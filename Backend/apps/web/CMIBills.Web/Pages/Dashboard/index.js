(function () {
    // Get transaction data from server (passed from Razor page)
    var transactionData = window.dashboardData || [];
    
    console.log('[Dashboard] Transaction data received:', transactionData);
    console.log('[Dashboard] Transaction data length:', transactionData ? transactionData.length : 'null/undefined');
    
    // Format data for chart
    var labels = transactionData.map(function(item) {
        var date = new Date(item.date);
        return date.toLocaleDateString('fr-FR', { weekday: 'short' });
    });
    
    var transactionCounts = transactionData.map(function(item) {
        return item.transactionCount;
    });
    
    var successRates = transactionData.map(function(item) {
        return Math.round(item.successRate);
    });
    
    console.log('[Dashboard] Labels:', labels);
    console.log('[Dashboard] Transaction counts:', transactionCounts);
    console.log('[Dashboard] Success rates:', successRates);

    var ctx1 = document.getElementById('chartActivity');
    if (ctx1 && window.Chart) {
        new Chart(ctx1, {
            type: 'line',
            data: {
                labels: labels,
                datasets: [
                    {
                        label: 'Transactions',
                        data: transactionCounts,
                        borderColor: '#0d6efd',
                        backgroundColor: 'rgba(13,110,253,.1)',
                        borderWidth: 2,
                        fill: true,
                        tension: .35
                    },
                    {
                        label: 'Taux succès %',
                        data: successRates,
                        borderColor: '#198754',
                        backgroundColor: 'rgba(25,135,84,.08)',
                        borderWidth: 2,
                        fill: false,
                        tension: .35,
                        yAxisID: 'y1'
                    }
                ]
            },
            options: {
                responsive: true,
                interaction: { mode: 'index', intersect: false },
                scales: {
                    y: { beginAtZero: true },
                    y1: { position: 'right', beginAtZero: false, min: 0, max: 100, grid: { drawOnChartArea: false } }
                },
                plugins: { legend: { display: true } }
            }
        });
    }

    var ctx2 = document.getElementById('chartStatus');
    if (ctx2 && window.Chart) {
        new Chart(ctx2, {
            type: 'doughnut',
            data: {
                labels: ['Actifs', 'Inactifs', 'Panne', 'Maintenance'],
                datasets: [{
                    data: [72, 18, 6, 4],
                    backgroundColor: ['#198754', '#6c757d', '#dc3545', '#ffc107'],
                    borderWidth: 0
                }]
            },
            options: { cutout: '60%' }
        });
    }

    var ctx3 = document.getElementById('chartTopBills');
    if (ctx3 && window.Chart) {
        new Chart(ctx3, {
            type: 'bar',
            data: {
                labels: ['Eau','Élec','Télécom A','Télécom B','TV','Impôts','Parking','Éducation','Banque','Autres'],
                datasets: [{
                    label: 'Volume (J)',
                    data: [6200, 5800, 5100, 4900, 4300, 4200, 4100, 3900, 3700, 3300],
                    backgroundColor: '#0d6efd'
                }]
            },
            options: {
                indexAxis: 'y',
                scales: { x: { beginAtZero: true } },
                plugins: { legend: { display: false } }
            }
        });
    }
})();


