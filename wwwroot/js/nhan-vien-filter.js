
document.addEventListener("DOMContentLoaded", function () {

    const table = document.querySelector("#my-table");

    if (!table || !table.tBodies.length) return;

    const path = window.location.pathname.toLowerCase();

    const rows = Array.from(table.tBodies[0].rows)
        .filter(row => !row.querySelector("td[colspan]"));

    let config;

    if (path.includes("/donthue")) {
        config = {
            status: 4,
            branch: -1,
            date: -1,
            unit: "đơn thuê",
            statuses: [
                "Chờ xác nhận",
                "Đã xác nhận",
                "Đang thuê",
                "Hoàn tất",
                "Đã hủy"
            ]
        };
    }
    else if (path.includes("/lichhen")) {
        config = {
            status: 6,
            branch: 4,
            date: 5,
            unit: "lịch hẹn",
            statuses: [
                "Chờ xác nhận",
                "Đã xác nhận",
                "Đã đến",
                "Hoàn tất",
                "Đã hủy"
            ]
        };
    }
    else if (path.includes("/kho")) {
        config = {
            status: 3,
            branch: 2,
            date: -1,
            unit: "trang phục",
            statuses: [
                "Sẵn sàng",
                "Đang thuê",
                "Đang giặt",
                "Đang sửa",
                "Hư hỏng",
                "Mất",
                "Ngừng cho thuê"
            ]
        };
    }
    else {
        return;
    }

    let currentPage = 1;
    let pageSize = 10;
    let filteredRows = [];

    function cellText(row, index) {
        return row.cells[index]?.textContent.trim() || "";
    }

    function normalize(value) {
        return String(value || "")
            .toLowerCase()
            .normalize("NFD")
            .replace(/[\u0300-\u036f]/g, "")
            .replace(/đ/g, "d")
            .replace(/\s+/g, " ")
            .trim();
    }

    function rowText(row) {
        return Array.from(row.cells)
            .slice(0, -1)
            .map(cell => cell.textContent)
            .join(" ");
    }

    const oldSearch = document.querySelector(
        '[data-table-search="#my-table"]'
    );

    if (oldSearch) {
        const oldToolbar = oldSearch.closest(".toolbar");

        if (oldToolbar) {
            oldToolbar.remove();
        } else {
            oldSearch.remove();
        }
    }

    const filterBox = document.createElement("div");
    filterBox.className = "nv-filter-box";

    const stats = document.createElement("div");
    stats.className = "nv-stats";

    const toolbar = document.createElement("div");
    toolbar.className = "nv-filter-grid";

    const footer = document.createElement("div");
    footer.className = "nv-filter-footer";

    const countText = document.createElement("span");

    const pagination = document.createElement("div");
    pagination.className = "nv-pagination";

    function createField(labelText, control) {
        const field = document.createElement("label");
        field.className = "nv-field";

        const title = document.createElement("span");
        title.textContent = labelText;

        field.append(title, control);

        return field;
    }

    function createSelect(defaultText, options) {
        const select = document.createElement("select");

        select.add(new Option(defaultText, ""));

        options.forEach(value => {
            select.add(new Option(value, value));
        });

        return select;
    }

    const search = document.createElement("input");

    search.type = "search";
    search.placeholder = "Nhập từ khóa tìm kiếm...";

    toolbar.append(
        createField("Tìm kiếm", search)
    );

    const statusSelect = createSelect(
        "Tất cả trạng thái",
        config.statuses
    );

    toolbar.append(
        createField("Trạng thái", statusSelect)
    );

    let branchSelect = null;

    if (config.branch >= 0) {

        const branches = [
            ...new Set(
                rows.map(row =>
                    cellText(row, config.branch)
                ).filter(Boolean)
            )
        ].sort();

        branchSelect = createSelect(
            "Tất cả chi nhánh",
            branches
        );

        toolbar.append(
            createField("Chi nhánh", branchSelect)
        );
    }

    let dateInput = null;

    if (config.date >= 0) {

        dateInput = document.createElement("input");
        dateInput.type = "date";

        toolbar.append(
            createField("Ngày hẹn", dateInput)
        );
    }

    const sizeSelect = document.createElement("select");

    [10, 20, 50, 100].forEach(size => {
        sizeSelect.add(
            new Option(size + " dòng", size)
        );
    });

    toolbar.append(
        createField("Số dòng mỗi trang", sizeSelect)
    );

    const resetButton = document.createElement("button");

    resetButton.type = "button";
    resetButton.className = "nv-reset";
    resetButton.textContent = "↻ Đặt lại bộ lọc";

    toolbar.append(resetButton);

    filterBox.append(stats, toolbar);

    const tableWrap = table.closest(".table-wrap") || table;

    tableWrap.before(filterBox);

    footer.append(countText, pagination);

    tableWrap.after(footer);

    function statusClass(status) {

        switch (status) {

            case "Sẵn sàng":
            case "Hoàn tất":
                return "nv-green";

            case "Chờ xác nhận":
            case "Đang giặt":
                return "nv-yellow";

            case "Đã xác nhận":
            case "Đang thuê":
            case "Đã đến":
                return "nv-blue";

            case "Đã hủy":
            case "Hư hỏng":
            case "Mất":
                return "nv-red";

            case "Đang sửa":
                return "nv-purple";

            default:
                return "nv-gray";
        }
    }

    rows.forEach(row => {

        const cell = row.cells[config.status];

        if (!cell) return;

        const status = cell.textContent.trim();

        const badge = document.createElement("span");

        badge.className =
            "nv-status " + statusClass(status);

        badge.textContent = status;

        cell.replaceChildren(badge);
    });

    function createStats() {

        const items = [
            {
                label: "Tổng số",
                value: "",
                count: rows.length
            }
        ];

        config.statuses.forEach(status => {

            items.push({
                label: status,
                value: status,
                count: rows.filter(row =>
                    cellText(row, config.status) === status
                ).length
            });
        });

        items.forEach(item => {

            const card = document.createElement("button");

            card.type = "button";
            card.className = "nv-stat-card";

            card.dataset.status = item.value;

            const label = document.createElement("span");
            label.textContent = item.label;

            const number = document.createElement("strong");

            number.textContent =
                item.count.toLocaleString("vi-VN");

            number.className = statusClass(item.value);

            card.append(label, number);

            card.addEventListener("click", function () {

                statusSelect.value = item.value;

                applyFilters();
            });

            stats.append(card);
        });
    }

    function updateStats() {

        stats.querySelectorAll(".nv-stat-card")
            .forEach(card => {

                const active =
                    card.dataset.status === statusSelect.value;

                card.classList.toggle("active", active);

                card.setAttribute("aria-pressed", active);
            });
    }

    function dateMatches(row) {

        if (!dateInput || !dateInput.value) {
            return true;
        }

        const parts = dateInput.value.split("-");

        const formatted =
            parts[2] + "/" + parts[1] + "/" + parts[0];

        return cellText(row, config.date)
            .startsWith(formatted);
    }

    function applyFilters() {

        const keyword = normalize(search.value);

        const selectedStatus = statusSelect.value;

        const selectedBranch = branchSelect
            ? branchSelect.value
            : "";

        pageSize = Number(sizeSelect.value);

        filteredRows = rows.filter(row => {

            const matchesSearch =
                !keyword ||
                normalize(rowText(row)).includes(keyword);

            const matchesStatus =
                !selectedStatus ||
                cellText(row, config.status) === selectedStatus;

            const matchesBranch =
                !selectedBranch ||
                cellText(row, config.branch) === selectedBranch;

            return matchesSearch &&
                   matchesStatus &&
                   matchesBranch &&
                   dateMatches(row);
        });

        currentPage = 1;

        updateStats();

        renderPage();
    }

    const emptyRow = document.createElement("tr");

    const emptyCell = document.createElement("td");

    emptyCell.colSpan =
        table.tHead?.rows[0]?.cells.length ||
        rows[0]?.cells.length ||
        6;

    emptyCell.className = "nv-empty";
    emptyCell.textContent = "Không tìm thấy dữ liệu phù hợp.";

    emptyRow.append(emptyCell);

    table.tBodies[0].append(emptyRow);

    Array.from(table.tBodies[0].rows)
        .filter(row =>
            row !== emptyRow &&
            row.querySelector("td[colspan]")
        )
        .forEach(row => {
            row.hidden = true;
        });

    function renderPage() {

        rows.forEach(row => {
            row.hidden = true;
        });

        const totalPages = Math.max(
            1,
            Math.ceil(filteredRows.length / pageSize)
        );

        currentPage = Math.min(
            Math.max(currentPage, 1),
            totalPages
        );

        const start = (currentPage - 1) * pageSize;

        const end = Math.min(
            start + pageSize,
            filteredRows.length
        );

        filteredRows.slice(start, end)
            .forEach(row => {
                row.hidden = false;
            });

        emptyRow.hidden = filteredRows.length !== 0;

        countText.textContent =
            "Hiển thị " +
            (filteredRows.length ? start + 1 : 0) +
            "–" + end +
            " trên " + filteredRows.length +
            " " + config.unit +
            " (tổng " + rows.length + ")";

        pagination.replaceChildren();

        function addButton(text, target, disabled, active) {

            const button = document.createElement("button");

            button.type = "button";
            button.textContent = text;
            button.disabled = disabled;

            if (active) {
                button.classList.add("active");
                button.setAttribute("aria-current", "page");
            }

            button.addEventListener("click", function () {

                currentPage = target;

                renderPage();
            });

            pagination.append(button);
        }

        addButton(
            "«",
            1,
            currentPage === 1,
            false
        );

        addButton(
            "‹",
            currentPage - 1,
            currentPage === 1,
            false
        );

        const first = Math.max(1, currentPage - 2);

        const last = Math.min(
            totalPages,
            currentPage + 2
        );

        for (let i = first; i <= last; i++) {

            addButton(
                i,
                i,
                false,
                i === currentPage
            );
        }

        addButton(
            "›",
            currentPage + 1,
            currentPage === totalPages,
            false
        );

        addButton(
            "»",
            totalPages,
            currentPage === totalPages,
            false
        );
    }

    search.addEventListener("input", applyFilters);

    statusSelect.addEventListener(
        "change",
        applyFilters
    );

    sizeSelect.addEventListener(
        "change",
        applyFilters
    );

    if (branchSelect) {
        branchSelect.addEventListener(
            "change",
            applyFilters
        );
    }

    if (dateInput) {
        dateInput.addEventListener(
            "change",
            applyFilters
        );
    }

    resetButton.addEventListener("click", function () {

        search.value = "";
        statusSelect.value = "";
        sizeSelect.value = "10";

        if (branchSelect) branchSelect.value = "";

        if (dateInput) dateInput.value = "";

        applyFilters();
    });

    createStats();

    applyFilters();
});
