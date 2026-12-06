(() => {
    "use strict";

    function initialize() {
        const selectAll = document.getElementById("bulkSelectAll");
        const openButton = document.getElementById("bulkTagsOpen");
        const clearButton = document.getElementById("bulkSelectionClear");
        const countLabel = document.getElementById("bulkSelectionCount");
        const modal = document.getElementById("bulkTagsModal");
        const form = document.getElementById("bulkTagsForm");
        const categoryOpenButton = document.getElementById("bulkCategoryOpen");
        const categoryModal = document.getElementById("bulkCategoryModal");
        const categoryForm = document.getElementById("bulkCategoryForm");
        const categorySummary = document.getElementById("bulkCategorySummary");
        const categoryIds = document.getElementById("bulkCategoryIds");
        const rememberRule = document.getElementById("bulkRememberRule");
        const ruleFields = document.getElementById("bulkRuleFields");
        const rulePattern = document.getElementById("bulkRulePattern");
        const reconcileButton = document.getElementById("bulkReconcileOpen");

        if (!selectAll || !openButton || !clearButton ||
            !countLabel || !modal || !form) {
            return;
        }

        const checkboxes = [
            ...document.querySelectorAll("[data-bulk-tag-id]")
        ];

        const summary = document.getElementById("bulkTagsSummary");
        const error = document.getElementById("bulkTagsError");
        const maximumSelection = 500;

        function refreshRuleFields() {

            const enabled = rememberRule.checked;

            ruleFields.hidden = !enabled;
            rulePattern.disabled = !enabled;
            rulePattern.required = enabled;

            const submitButton =
                categoryForm.querySelector(
                    'button[type="submit"]');

            submitButton.textContent = enabled
                ? "Apply Category & Save Rule"
                : "Apply Category";
        }

        rememberRule.addEventListener(
            "change",
            refreshRuleFields);

        function selectedCount() {
            return checkboxes.filter(checkbox => checkbox.checked).length;
        }

        function showError(message) {
            error.textContent = message;
            error.hidden = !message;
        }

        function refreshSelection() {
            const count = selectedCount();

            countLabel.textContent = count > maximumSelection
                ? `${count} selected. Choose ${maximumSelection} or fewer.`
                : `${count} selected`;

            selectAll.checked =
                checkboxes.length > 0 &&
                count === checkboxes.length;

            selectAll.indeterminate =
                count > 0 &&
                count < checkboxes.length;

            openButton.disabled =
                count === 0 ||
                count > maximumSelection;

            categoryOpenButton.disabled =
                count === 0 ||
                count > maximumSelection;

            clearButton.disabled = count === 0;

            reconcileButton.disabled = count !== 2;
        }

        selectAll.addEventListener("change", () => {
            for (const checkbox of checkboxes) {
                checkbox.checked = selectAll.checked;
            }

            refreshSelection();
        });

        for (const checkbox of checkboxes) {
            checkbox.addEventListener("change", refreshSelection);
        }

        clearButton.addEventListener("click", () => {
            for (const checkbox of checkboxes) {
                checkbox.checked = false;
            }

            refreshSelection();
        });

        modal.addEventListener("show.bs.modal", event => {
            const count = selectedCount();

            if (count === 0 || count > maximumSelection) {
                event.preventDefault();
                refreshSelection();
                return;
            }

            showError("");

            summary.textContent = count === 1
                ? "Add the chosen tags to 1 selected transaction."
                : `Add the chosen tags to ${count} selected transactions.`;
        });

        // This runs after the tag picker's form submit handler,
        // which includes any new tag typed without clicking Add.
        modal.addEventListener("submit", event => {
            if (event.target !== form || event.defaultPrevented) {
                return;
            }

            const count = selectedCount();

            if (count === 0 || count > maximumSelection) {
                event.preventDefault();

                showError(
                    `Select between 1 and ${maximumSelection} transactions.`
                );

                return;
            }

            const tagsInput = form.querySelector("[data-tag-value]");

            if (!tagsInput.value.trim()) {
                event.preventDefault();
                showError("Choose or add at least one tag.");

                form.querySelector("[data-tag-menu] summary")?.focus();
                return;
            }

            showError("");
        });

        modal.addEventListener("hidden.bs.modal", () => {
            showError("");
        });

        categoryModal.addEventListener(
            "show.bs.modal", event => {

                const count = selectedCount();

                if (count === 0 ||
                    count > maximumSelection) {

                    event.preventDefault();
                    refreshSelection();
                    return;
                }

                categorySummary.textContent =
                    `Assign a category to ${count} selected ` +
                    `transaction${count === 1 ? "" : "s"}.`;

                const currentSearch =
                    categoryForm.querySelector(
                        'input[name="search"]').value.trim();

                rememberRule.checked = false;

                rulePattern.value =
                    currentSearch.length <= 200
                        ? currentSearch
                        : "";

                refreshRuleFields();

            });

        categoryForm.addEventListener("submit", event => {

            const selected = checkboxes.filter(
                checkbox => checkbox.checked);

            if (selected.length === 0 ||
                selected.length > maximumSelection) {

                event.preventDefault();
                refreshSelection();
                return;
            }

            categoryIds.replaceChildren();

            for (const checkbox of selected) {

                const input = document.createElement("input");

                input.type = "hidden";
                input.name = "ids";
                input.value = checkbox.value;

                categoryIds.appendChild(input);
            }
        });

        reconcileButton.addEventListener("click", () => {

            const selected = checkboxes.filter(
                checkbox => checkbox.checked);

            if (selected.length !== 2) {
                return;
            }

            const url = new URL(
                reconcileButton.dataset.url,
                window.location.origin);

            for (const checkbox of selected) {
                url.searchParams.append("ids", checkbox.value);
            }

            window.location.assign(url.toString());
        });

        reconcileButton.addEventListener("click", () => {

            const selected = checkboxes.filter(
                checkbox => checkbox.checked);

            if (selected.length !== 2) {
                return;
            }

            const url = new URL(
                reconcileButton.dataset.url,
                window.location.origin);

            for (const checkbox of selected) {
                url.searchParams.append("ids", checkbox.value);
            }

            window.location.assign(url.toString());
        });

        window.addEventListener("pageshow", refreshSelection);

        refreshSelection();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initialize);
    } else {
        initialize();
    }
})();