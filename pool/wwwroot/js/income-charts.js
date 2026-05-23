window.IncomeCharts = (function () {
    let dailyChart = null;
    let typeChart = null;

    function disposeChart(chart) {
        if (chart) chart.clear();
    }

    function renderDailyIncomeChart(containerId, points) {
        disposeChart(dailyChart);
        const el = document.getElementById(containerId);
        if (!el) return;

        if (!points || !points.length) {
            el.innerHTML = '<div class="chart-empty">داده‌ای برای نمایش وجود ندارد</div>';
            return;
        }
        el.innerHTML = "";

        dailyChart = AmCharts.makeChart(containerId, {
            type: "serial",
            theme: "light",
            language: "fa",
            dataProvider: points,
            categoryField: "dateLabel",
            startDuration: 0.6,
            plotAreaFillColors: ["#e8f4fd"],
            plotAreaFillAlphas: 0.4,
            graphs: [{
                balloonText: "[[category]]<br><b>[[value]]</b> ریال",
                fillAlphas: 0.85,
                lineAlpha: 0.2,
                type: "column",
                valueField: "totalPriceAmount",
                lineColor: "#0d6efd",
                fillColors: "#0d6efd",
                cornerRadiusTop: 4
            }],
            chartCursor: { categoryBalloonEnabled: true, cursorAlpha: 0.1 },
            categoryAxis: {
                gridAlpha: 0.08,
                axisColor: "#cbd5e1",
                labelRotation: 45
            },
            valueAxes: [{
                title: "مبلغ اصلی (ریال)",
                gridAlpha: 0.08,
                axisColor: "#cbd5e1"
            }]
        });
    }

    function renderTypeServiceChart(containerId, points) {
        disposeChart(typeChart);
        const el = document.getElementById(containerId);
        if (!el) return;

        if (!points || !points.length) {
            el.innerHTML = '<div class="chart-empty">داده‌ای برای نمایش وجود ندارد</div>';
            return;
        }
        el.innerHTML = "";

        typeChart = AmCharts.makeChart(containerId, {
            type: "serial",
            theme: "light",
            language: "fa",
            dataProvider: points,
            categoryField: "typeServiceName",
            startDuration: 0.6,
            graphs: [
                {
                    balloonText: "تعداد: <b>[[value]]</b>",
                    fillAlphas: 0.85,
                    lineAlpha: 0.2,
                    type: "column",
                    title: "تعداد فروش",
                    valueField: "salesCount",
                    valueAxis: "v1",
                    lineColor: "#198754",
                    fillColors: "#198754",
                    columnWidth: 0.45
                },
                {
                    balloonText: "مبلغ: <b>[[value]]</b> ریال",
                    fillAlphas: 0.85,
                    lineAlpha: 0.2,
                    type: "column",
                    title: "مبلغ فروش",
                    valueField: "totalAmount",
                    valueAxis: "v2",
                    lineColor: "#fd7e14",
                    fillColors: "#fd7e14",
                    columnWidth: 0.45
                }
            ],
            chartCursor: { categoryBalloonEnabled: true },
            legend: { position: "top", marginRight: 80, autoMargins: false },
            categoryAxis: {
                gridAlpha: 0.08,
                axisColor: "#cbd5e1",
                labelRotation: 30
            },
            valueAxes: [
                { id: "v1", title: "تعداد", position: "left", gridAlpha: 0.06 },
                { id: "v2", title: "مبلغ (ریال)", position: "right", gridAlpha: 0 }
            ]
        });
    }

    return {
        renderDailyIncomeChart,
        renderTypeServiceChart
    };
})();
