document.addEventListener("DOMContentLoaded", function () {

    if (typeof Chart === "undefined") {

        console.error("Chart.js is not available.");

        return;
    }

    const container = document.getElementById("reportCharts");

    if (!container) {
        return;
    }

    const charts = [];

    const currency = new Intl.NumberFormat("en-US", {
        style: "currency",
        currency: "USD"
    });

    const axisCurrency = new Intl.NumberFormat("en-US", {
        style: "currency",
        currency: "USD",
        maximumFractionDigits: 0
    });

    const palette = [
        "#22c55e",
        "#3b82f6",
        "#a78bfa",
        "#f59e0b",
        "#ec4899",
        "#06b6d4",
        "#ef4444",
        "#84cc16",
        "#f97316",
        "#6366f1",
        "#14b8a6",
        "#64748b"
    ];

    function getTheme() {

        const dark =
            document.documentElement.dataset.theme === "dark";

        return {
            text: dark ? "#cbd5e1" : "#334155",

            grid: dark
                ? "rgba(148, 163, 184, .15)"
                : "rgba(51, 65, 85, .12)"
        };
    }

    function readRows(tableId) {

        const rows = document.querySelectorAll(
            `#${tableId} tbody tr[data-label]`
        );

        return Array.from(rows).map(row => ({

            label: row.dataset.label,

            income: Number(row.dataset.income ?? 0),

            spending: Number(row.dataset.spending ?? 0),

            amount: Number(row.dataset.amount ?? 0),

            url: row.querySelector("a")?.href ?? null
        }));
    }

    function navigate(item) {

        if (item?.url) {

            window.location.assign(item.url);
        }
    }

    function registerChart(canvasId, config) {

        const canvas = document.getElementById(canvasId);

        if (!canvas) {
            return;
        }

        const chart = new Chart(canvas, config);

        charts.push(chart);

        return chart;
    }

    function commonOptions(items) {

        return {

            responsive: true,

            maintainAspectRatio: false,

            animation: {
                duration: 350
            },

            interaction: {
                mode: "nearest",
                intersect: true
            },

            onClick: function (event, elements) {

                if (elements.length === 0) {
                    return;
                }

                const index = elements[0].index;

                navigate(items[index]);
            },

            onHover: function (event, elements, chart) {

                const item = elements.length > 0
                    ? items[elements[0].index]
                    : null;

                chart.canvas.style.cursor =
                    item?.url ? "pointer" : "default";
            },

            plugins: {

                legend: {
                    display: false
                },

                tooltip: {

                    callbacks: {

                        label: function (context) {

                            return context.dataset.label +
                                ": " +
                                currency.format(context.raw);
                        }
                    }
                }
            }
        };
    }

    function currencyAxis() {

        const theme = getTheme();

        return {

            beginAtZero: true,

            ticks: {

                color: theme.text,

                callback: function (value) {

                    return axisCurrency.format(value);
                }
            },

            grid: {
                color: theme.grid
            }
        };
    }

    function labelAxis() {

        return {

            ticks: {
                color: getTheme().text
            },

            grid: {
                display: false
            }
        };
    }

    function buildMonthlyChart(items) {

        const options = commonOptions(items);

        options.plugins.legend = {

            display: true,

            position: "top",

            labels: {
                color: getTheme().text,
                usePointStyle: true
            }
        };

        options.plugins.tooltip.mode = "index";

        options.plugins.tooltip.intersect = false;

        options.scales = {

            x: labelAxis(),

            y: currencyAxis()
        };

        registerChart("reportMonthChart", {

            type: "bar",

            data: {

                labels: items.map(x => x.label),

                datasets: [

                    {
                        label: "Income",

                        data: items.map(x => x.income),

                        backgroundColor: "#22c55e",

                        borderRadius: 5,

                        maxBarThickness: 45
                    },

                    {
                        label: "Spending",

                        data: items.map(x => x.spending),

                        backgroundColor: "#3b82f6",

                        borderRadius: 5,

                        maxBarThickness: 45
                    }
                ]
            },

            options: options
        });
    }
    const doughnutCenterPlugin = {

        id: "reportDoughnutCenter",

        afterDraw(chart) {

            const { ctx, chartArea } = chart;

            if (!chartArea) {
                return;
            }

            const total = chart.data.datasets[0].data
                .reduce((sum, value) => sum + value, 0);

            const x = (chartArea.left + chartArea.right) / 2;

            const y = (chartArea.top + chartArea.bottom) / 2;

            const amount = currency.format(total);

            const maxWidth =
                Math.min(chartArea.width, chartArea.height) * .52;

            ctx.save();

            ctx.textAlign = "center";

            ctx.textBaseline = "middle";

            ctx.fillStyle = getTheme().text;

            ctx.font = "600 24px sans-serif";

            if (ctx.measureText(amount).width > maxWidth) {

                const size = Math.floor(
                    24 * maxWidth /
                    ctx.measureText(amount).width
                );

                ctx.font = `600 ${size}px sans-serif`;
            }

            ctx.fillText(amount, x, y - 9);

            ctx.font = "12px sans-serif";

            ctx.fillText("Total Spending", x, y + 16);

            ctx.restore();
        }
    };

    function buildCategoryDoughnut(items) {

        const segments = items
            .filter(x => x.amount > 0)
            .slice(0, 7);

        const remaining = items
            .filter(x => x.amount > 0)
            .slice(7);

        if (remaining.length > 0) {

            segments.push({

                label: "Remaining Categories",

                amount: remaining.reduce(
                    (sum, x) => sum + x.amount,
                    0
                ),

                url: null
            });
        }

        const options = commonOptions(segments);

        options.cutout = "70%";

        options.plugins.legend = {

            display: true,

            position: "bottom",

            labels: {

                color: getTheme().text,

                usePointStyle: true,

                boxWidth: 10,

                padding: 12
            },

            onClick: function (event, item) {

                navigate(segments[item.index]);
            }
        };

        options.plugins.tooltip.callbacks.label =
            function (context) {

                const value = context.raw;

                const total = segments.reduce(
                    (sum, x) => sum + x.amount,
                    0
                );

                const percentage = total > 0
                    ? (value / total * 100).toFixed(1)
                    : "0.0";

                return context.label + ": " +
                    currency.format(value) +
                    " (" + percentage + "%)";
            };

        registerChart("reportCategoryDoughnut", {

            type: "doughnut",

            data: {

                labels: segments.map(x => x.label),

                datasets: [

                    {
                        label: "Spending",

                        data: segments.map(x => x.amount),

                        backgroundColor: segments.map(
                            (x, index) => x.url
                                ? palette[index % palette.length]
                                : "#64748b"
                        ),

                        borderWidth: 0,

                        spacing: 3,

                        hoverOffset: 8
                    }
                ]
            },

            options: options,

            plugins: [doughnutCenterPlugin]
        });
    }

    function buildHorizontalChart(
        canvasId,
        items,
        label,
        colors) {

        const canvas = document.getElementById(canvasId);

        if (!canvas) {
            return;
        }

        const height = Math.max(
            250,
            items.length * 34 + 55
        );

        canvas.parentElement.style.height = `${height}px`;

        const options = commonOptions(items);

        options.indexAxis = "y";

        options.scales = {

            x: currencyAxis(),

            y: labelAxis()
        };

        options.scales.y.ticks.autoSkip = false;

        registerChart(canvasId, {

            type: "bar",

            data: {

                labels: items.map(x => x.label),

                datasets: [

                    {
                        label: label,

                        data: items.map(x => x.amount),

                        backgroundColor: colors,

                        borderRadius: 5,

                        maxBarThickness: 22
                    }
                ]
            },

            options: options
        });
    }

    function updateChartTheme() {

        const theme = getTheme();

        charts.forEach(chart => {

            if (chart.options.plugins.legend?.labels) {

                chart.options.plugins.legend.labels.color =
                    theme.text;
            }

            if (chart.options.scales) {

                Object.values(chart.options.scales)
                    .forEach(scale => {

                        if (scale.ticks) {

                            scale.ticks.color = theme.text;
                        }

                        if (scale.grid &&
                            scale.grid.display !== false) {

                            scale.grid.color = theme.grid;
                        }
                    });
            }

            chart.update("none");
        });
    }

    const themeObserver = new MutationObserver(
        updateChartTheme
    );

    themeObserver.observe(document.documentElement, {

        attributes: true,

        attributeFilter: ["data-theme"]
    });

    const months = readRows("reportMonthTable");

    const categories = readRows("reportCategoryTable");

    const tags = readRows("reportTagTable");

    container.hidden = false;

    buildMonthlyChart(months);

    buildCategoryDoughnut(categories);

    buildHorizontalChart(

        "reportCategoryChart",

        categories,

        "Spending",

        categories.map(
            (x, index) => palette[index % palette.length]
        )
    );

    buildHorizontalChart(

        "reportTagChart",

        tags,

        "Associated Spending",

        "#22c55e"
    );

    updateChartTheme();

});

document.addEventListener("DOMContentLoaded", function () {

    const container = document.getElementById(
        "reportTagGroups"
    );

    const addButton = document.getElementById(
        "addReportTagGroup"
    );

    if (!container || !addButton) {
        return;
    }

    function getGroups() {

        return Array.from(
            container.querySelectorAll(
                "[data-report-tag-group]"
            )
        );
    }

    function reindexGroups() {

        const groups = getGroups();

        groups.forEach((group, index) => {

            group.querySelector(
                "[data-group-title]"
            ).textContent = `Group ${index + 1}`;

            group.querySelector(
                "[data-group-connector]"
            ).hidden = index === 0;

            group.querySelector(
                "[data-group-index]"
            ).value = index;

            group.querySelectorAll(
                'input[type="checkbox"]'
            ).forEach(checkbox => {

                checkbox.name =
                    `Filter.TagGroups[${index}].Tags`;
            });

            group.querySelector(
                "[data-remove-group]"
            ).disabled = groups.length === 1;
        });

        addButton.disabled = groups.length >= 10;
    }

    addButton.addEventListener("click", function () {

        const groups = getGroups();

        if (groups.length >= 10) {
            return;
        }

        const newGroup = groups[0].cloneNode(true);

        newGroup.querySelectorAll(
            'input[type="checkbox"]'
        ).forEach(checkbox => {

            checkbox.checked = false;
            checkbox.defaultChecked = false;
        });

        newGroup.querySelector(
            "[data-group-search]"
        ).value = "";

        newGroup.querySelectorAll(
            "[data-group-option]"
        ).forEach(option => {

            option.classList.remove("d-none");
        });

        container.appendChild(newGroup);

        reindexGroups();

        newGroup.querySelector(
            "[data-group-search]"
        ).focus();
    });

    container.addEventListener("click", function (event) {

        const button = event.target.closest(
            "[data-remove-group]"
        );

        if (!button || getGroups().length === 1) {
            return;
        }

        button.closest(
            "[data-report-tag-group]"
        ).remove();

        reindexGroups();
    });

    container.addEventListener("input", function (event) {

        if (!event.target.matches("[data-group-search]")) {
            return;
        }

        const term = event.target.value
            .trim()
            .toLowerCase();

        const group = event.target.closest(
            "[data-report-tag-group]"
        );

        group.querySelectorAll(
            "[data-group-option]"
        ).forEach(option => {

            const name = option.textContent
                .trim()
                .toLowerCase();

            option.classList.toggle(
                "d-none",
                !name.includes(term)
            );
        });
    });

    container.addEventListener("keydown", function (event) {

        if (event.key === "Enter" &&
            event.target.matches("[data-group-search]")) {

            event.preventDefault();
        }
    });

    reindexGroups();
});
