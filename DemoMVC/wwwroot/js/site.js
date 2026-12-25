(() => {
    const themeToggle = document.getElementById("themeToggle");
    const formModalElement = document.getElementById("formModal");
    const deleteModalElement = document.getElementById("deleteModal");
    const formModal = bootstrap.Modal.getOrCreateInstance(formModalElement);
    const deleteModal = bootstrap.Modal.getOrCreateInstance(deleteModalElement);
    const modalBody = document.getElementById("formModalBody");
    const modalTitle = document.getElementById("formModalTitle");
    const deleteDescription = document.getElementById("deleteModalDescription");
    const deleteError = document.getElementById("deleteError");
    const deleteButton = document.getElementById("confirmDelete");
    const tokenElement = document.querySelector("#antiForgeryTokenSource input[name='__RequestVerificationToken']");
    const dashboard = document.getElementById("resultsDashboard");
    const sessionsPage = document.getElementById("sessionsPage");
    let activeDeleteUrl = null;
    let activeDeleteKind = null;
    let returnFocusElement = null;
    let searchTimer = null;
    let resultsAbortController = null;

    function showToast(message, kind = "success") {
        const container = document.getElementById("toastContainer");
        const toast = document.createElement("div");
        toast.className = `toast app-toast toast-${kind}`;
        toast.setAttribute("role", kind === "error" ? "alert" : "status");
        toast.setAttribute("aria-live", kind === "error" ? "assertive" : "polite");
        toast.setAttribute("aria-atomic", "true");

        const content = document.createElement("div");
        content.className = "d-flex align-items-start";
        const body = document.createElement("div");
        body.className = "toast-body";
        body.textContent = message;
        const close = document.createElement("button");
        close.type = "button";
        close.className = "btn-close me-2 m-auto";
        close.setAttribute("data-bs-dismiss", "toast");
        close.setAttribute("aria-label", "Đóng thông báo");
        content.append(body, close);
        toast.append(content);
        container.append(toast);

        const toastInstance = bootstrap.Toast.getOrCreateInstance(toast, { delay: 5000 });
        toast.addEventListener("hidden.bs.toast", () => toast.remove(), { once: true });
        toastInstance.show();
    }

    function setTheme(theme) {
        document.documentElement.setAttribute("data-bs-theme", theme);
        themeToggle?.setAttribute("aria-pressed", String(theme === "dark"));
        const label = themeToggle?.querySelector(".theme-label");
        if (label) {
            label.textContent = theme === "dark" ? "Giao diện tối" : "Giao diện sáng";
        }
        try {
            localStorage.setItem("exam-theme", theme);
        } catch (error) {
            console.warn("Không thể lưu tùy chọn giao diện.", error);
        }
    }

    const activeTheme = document.documentElement.getAttribute("data-bs-theme") === "dark" ? "dark" : "light";
    themeToggle?.setAttribute("aria-pressed", String(activeTheme === "dark"));
    const initialThemeLabel = themeToggle?.querySelector(".theme-label");
    if (initialThemeLabel) {
        initialThemeLabel.textContent = activeTheme === "dark" ? "Giao diện tối" : "Giao diện sáng";
    }

    themeToggle?.addEventListener("click", () => {
        const currentTheme = document.documentElement.getAttribute("data-bs-theme");
        setTheme(currentTheme === "dark" ? "light" : "dark");
    });

    function idUrl(baseUrl, id) {
        const url = new URL(baseUrl, window.location.href);
        url.searchParams.set("id", id);
        return `${url.pathname}${url.search}`;
    }

    async function readResponseBody(response) {
        const contentType = response.headers.get("content-type") || "";
        if (contentType.includes("json")) {
            try {
                return await response.json();
            } catch (error) {
                console.error("Không đọc được phản hồi JSON từ máy chủ.", error);
                return { title: "Phản hồi từ máy chủ không hợp lệ." };
            }
        }

        const text = await response.text();
        return text ? { detail: text } : {};
    }

    function problemMessage(problem) {
        return problem.detail || problem.title || "Yêu cầu không thành công. Vui lòng thử lại.";
    }

    function clearValidation(form) {
        form.querySelectorAll(".field-error").forEach((element) => {
            element.textContent = "";
        });
        form.querySelectorAll(".is-invalid").forEach((element) => {
            element.classList.remove("is-invalid");
            element.removeAttribute("aria-invalid");
        });
        const summary = form.querySelector("[data-validation-summary]");
        if (summary) {
            summary.hidden = true;
            summary.replaceChildren();
        }
    }

    function renderValidation(form, problem) {
        clearValidation(form);
        const summary = form.querySelector("[data-validation-summary]");
        const errors = problem.errors || {};
        const summaryMessages = [];

        Object.entries(errors).forEach(([field, messages]) => {
            const textMessages = Array.isArray(messages) ? messages : [String(messages)];
            const target = Array.from(form.querySelectorAll("[data-valmsg-for]"))
                .find((element) => element.dataset.valmsgFor.toLowerCase() === field.toLowerCase());
            const input = Array.from(form.elements)
                .find((element) => element.name && element.name.toLowerCase() === field.toLowerCase());

            if (target) {
                target.textContent = textMessages.join(" ");
            }
            if (input) {
                input.classList.add("is-invalid");
                input.setAttribute("aria-invalid", "true");
                if (target?.id) {
                    input.setAttribute("aria-describedby", target.id);
                }
            }
            textMessages.forEach((message) => summaryMessages.push(message));
        });

        if (!summaryMessages.length) {
            summaryMessages.push(problemMessage(problem));
        }
        if (summary) {
            const list = document.createElement("ul");
            summaryMessages.forEach((message) => {
                const item = document.createElement("li");
                item.textContent = message;
                list.append(item);
            });
            summary.append(list);
            summary.hidden = false;
        }
    }

    function requestHeaders() {
        const headers = {
            "X-Requested-With": "XMLHttpRequest",
            "Accept": "application/json, application/problem+json"
        };
        if (tokenElement?.value) {
            headers.RequestVerificationToken = tokenElement.value;
        }
        return headers;
    }

    async function fetchSessionsForForm(form) {
        const sessionSelect = form.querySelector("[name='ExamSessionId']");
        if (!sessionSelect || !dashboard) {
            return;
        }

        try {
            const response = await fetch(dashboard.dataset.sessionListUrl, {
                headers: { "Accept": "application/json" }
            });
            if (!response.ok) {
                throw new Error(`Không tải được danh sách đợt thi (${response.status}).`);
            }

            const sessions = await response.json();
            const sessionMap = new Map(sessions.map((session) => [String(session.id), session]));
            Array.from(sessionSelect.options).forEach((option) => {
                const session = sessionMap.get(option.value);
                if (session) {
                    option.dataset.certificateType = session.certificateType;
                }
            });

            const updateScores = () => {
                const certificateType = sessionSelect.selectedOptions[0]?.dataset.certificateType;
                const fields = Array.from(form.querySelectorAll("[data-score-field]"));
                const isToeic = certificateType === "TOEIC";
                const allSkills = ["IELTS", "VSTEP"].includes(certificateType);
                const maxScore = isToeic ? "495" : certificateType === "IELTS" ? "9" : "10";
                const step = isToeic ? "1" : certificateType === "IELTS" ? "0.5" : "0.01";

                fields.forEach((field) => {
                    const input = field.querySelector("input");
                    const required = isToeic
                        ? ["ListeningScore", "ReadingScore"].includes(field.dataset.scoreField)
                        : allSkills;
                    field.hidden = !required;
                    input.required = required;
                    input.setAttribute("aria-required", String(required));
                    input.min = "0";
                    input.max = maxScore;
                    input.step = step;
                    if (!required) {
                        input.value = "";
                        input.removeAttribute("aria-invalid");
                        input.classList.remove("is-invalid");
                    }
                });

                const help = form.querySelector("#scoreHelp");
                if (help) {
                    help.textContent = isToeic
                        ? "TOEIC yêu cầu Listening và Reading (mỗi kỹ năng 0–495)."
                        : allSkills
                            ? `${certificateType} yêu cầu đủ Listening, Reading, Speaking và Writing.`
                            : "Chọn một đợt thi để nhập các kỹ năng tương ứng.";
                }
            };

            sessionSelect.addEventListener("change", updateScores);
            updateScores();
        } catch (error) {
            console.error(error);
            showToast(error.message || "Không tải được danh sách đợt thi.", "error");
        }
    }

    function updateSessionPassingScore(form) {
        const typeSelect = form.querySelector("[name='CertificateType']");
        const passingScore = form.querySelector("[name='PassingScore']");
        const hint = form.querySelector("#passingScoreHint");
        if (!typeSelect || !passingScore) {
            return;
        }

        const limits = {
            TOEIC: { max: "990", step: "1" },
            IELTS: { max: "9", step: "0.5" },
            VSTEP: { max: "10", step: "0.01" }
        };
        const selected = limits[typeSelect.value] || limits.TOEIC;
        passingScore.max = selected.max;
        passingScore.step = selected.step;
        if (hint) {
            hint.textContent = `Ngưỡng điểm hợp lệ: 0–${selected.max}`;
        }
    }

    async function openForm(button) {
        returnFocusElement = button;
        modalTitle.textContent = button.dataset.modalTitle || "Thông tin";
        modalBody.setAttribute("aria-busy", "true");
        modalBody.innerHTML = '<div class="skeleton-list" role="status" aria-label="Đang tải biểu mẫu"><span class="skeleton skeleton-long"></span><span class="skeleton skeleton-medium"></span><span class="skeleton skeleton-long"></span></div>';
        formModal.show();

        try {
            const response = await fetch(button.dataset.url, {
                headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "text/html" }
            });
            if (!response.ok) {
                const problem = await readResponseBody(response);
                throw new Error(problemMessage(problem));
            }
            modalBody.innerHTML = await response.text();
            modalBody.setAttribute("aria-busy", "false");

            const form = modalBody.querySelector("[data-ajax-form]");
            if (form?.dataset.kind === "result") {
                await fetchSessionsForForm(form);
            } else if (form?.dataset.kind === "session") {
                updateSessionPassingScore(form);
                form.querySelector("[name='CertificateType']")
                    ?.addEventListener("change", () => updateSessionPassingScore(form));
            }

            modalBody.querySelectorAll("[data-validation-summary]").forEach((summary) => {
                summary.hidden = true;
            });
            const firstInput = modalBody.querySelector("input:not([type='hidden']):not([disabled]), select:not([disabled]), textarea:not([disabled])");
            firstInput?.focus();
        } catch (error) {
            modalBody.setAttribute("aria-busy", "false");
            formModal.hide();
            showToast(error.message || "Không thể tải biểu mẫu.", "error");
        }
    }

    function updateResultSelectOptions(select, options, selectedValue) {
        const placeholder = document.createElement("option");
        placeholder.value = "";
        placeholder.textContent = "Tất cả đợt thi";
        select.replaceChildren(placeholder);

        options.forEach((option) => {
            const element = document.createElement("option");
            element.value = option.value;
            element.textContent = option.text;
            select.append(element);
        });
        select.value = selectedValue == null ? "" : String(selectedValue);
    }

    function makeActionButton(text, className, attributes, hiddenLabel) {
        const button = document.createElement("button");
        button.type = "button";
        button.className = className;
        button.textContent = text;
        Object.entries(attributes).forEach(([name, value]) => {
            button.setAttribute(name, value);
        });
        if (hiddenLabel) {
            const label = document.createElement("span");
            label.className = "visually-hidden";
            label.textContent = hiddenLabel;
            button.append(label);
        }
        return button;
    }

    function renderResults(data) {
        const body = document.getElementById("resultsBody");
        const searchSelect = document.getElementById("examSessionId");
        body.replaceChildren();

        if (searchSelect) {
            updateResultSelectOptions(searchSelect, data.examSessions || [], data.examSessionId);
        }

        document.getElementById("kpiTotal").textContent = data.totalRecords;
        document.getElementById("kpiPassRate").textContent = `${Number(data.passRate || 0).toLocaleString("vi-VN", { maximumFractionDigits: 1 })}%`;
        document.getElementById("kpiAverage").textContent = Number(data.averageScore || 0).toLocaleString("vi-VN", { maximumFractionDigits: 2 });
        document.getElementById("kpiPassed").textContent = data.passedCount;
        document.getElementById("kpiFailed").textContent = data.failedCount;
        document.getElementById("resultCountLabel").textContent = `${data.totalRecords} bản ghi`;
        document.getElementById("currentPage").textContent = data.page;

        const totalPages = Math.max(1, Math.ceil(data.totalRecords / data.pageSize));
        document.getElementById("pageSummary").textContent = `Trang ${data.page} / ${totalPages}`;
        document.querySelectorAll("[data-results-page]").forEach((button) => {
            const targetPage = Number(button.dataset.resultsPage);
            button.disabled = targetPage < 1 || targetPage > totalPages || targetPage === data.page;
        });

        if (!data.results.length) {
            const row = document.createElement("tr");
            row.className = "empty-row";
            const cell = document.createElement("td");
            cell.colSpan = 6;
            const empty = document.createElement("div");
            empty.className = "empty-state";
            const icon = document.createElement("span");
            icon.className = "empty-icon";
            icon.setAttribute("aria-hidden", "true");
            icon.textContent = "⌕";
            const title = document.createElement("h3");
            title.textContent = "Chưa có kết quả phù hợp";
            const message = document.createElement("p");
            message.textContent = "Thử thay đổi bộ lọc hoặc tạo kết quả thi đầu tiên.";
            const createButton = makeActionButton(
                "Thêm kết quả thi",
                "btn btn-primary",
                {
                    "data-open-modal": "",
                    "data-url": dashboard.dataset.createUrl,
                    "data-modal-title": "Thêm kết quả thi"
                });
            const resetButton = makeActionButton("Xóa bộ lọc", "btn btn-link", { "data-reset-filters": "" });
            empty.append(icon, title, message, createButton, resetButton);
            cell.append(empty);
            row.append(cell);
            body.append(row);
            return;
        }

        data.results.forEach((result) => {
            const row = document.createElement("tr");
            const studentCell = document.createElement("td");
            studentCell.dataset.label = "Sinh viên";
            const name = document.createElement("span");
            name.className = "student-name";
            name.textContent = result.studentName;
            const meta = document.createElement("span");
            meta.className = "student-meta";
            meta.textContent = result.className
                ? `${result.studentCode} · ${result.className}`
                : result.studentCode;
            studentCell.append(name, meta);

            const sessionCell = document.createElement("td");
            sessionCell.dataset.label = "Đợt thi";
            sessionCell.textContent = result.sessionName;

            const certificateCell = document.createElement("td");
            certificateCell.dataset.label = "Chứng chỉ";
            const certificate = document.createElement("span");
            certificate.className = "certificate-tag";
            certificate.textContent = result.certificateType;
            certificateCell.append(certificate);

            const scoreCell = document.createElement("td");
            scoreCell.dataset.label = "Tổng điểm";
            scoreCell.className = "text-end tabular-nums";
            scoreCell.textContent = result.totalScore == null
                ? "—"
                : Number(result.totalScore).toLocaleString("vi-VN", { maximumFractionDigits: 2 });

            const statusCell = document.createElement("td");
            statusCell.dataset.label = "Trạng thái";
            const status = document.createElement("span");
            status.className = `status-pill ${result.isPassed ? "status-pass" : "status-fail"}`;
            status.textContent = result.isPassed ? "Đạt" : "Chưa đạt";
            statusCell.append(status);

            const actions = document.createElement("td");
            actions.dataset.label = "Thao tác";
            actions.className = "row-actions";
            actions.append(
                makeActionButton("Sửa", "btn btn-sm btn-outline-secondary", {
                    "data-open-modal": "",
                    "data-url": idUrl(dashboard.dataset.editUrl, result.id),
                    "data-modal-title": "Sửa kết quả thi"
                }, ` kết quả của ${result.studentName}`),
                makeActionButton("Xóa", "btn btn-sm btn-quiet-danger", {
                    "data-confirm-delete": "",
                    "data-delete-url": idUrl(dashboard.dataset.deleteUrl, result.id),
                    "data-delete-label": `kết quả của ${result.studentName}`
                }, ` kết quả của ${result.studentName}`));

            row.append(studentCell, sessionCell, certificateCell, scoreCell, statusCell, actions);
            body.append(row);
        });
    }

    async function loadResults(page) {
        if (!dashboard) {
            return;
        }

        resultsAbortController?.abort();
        const requestController = new AbortController();
        resultsAbortController = requestController;
        const filters = document.getElementById("resultFilters");
        const params = new URLSearchParams(new FormData(filters));
        params.set("page", String(page));
        params.set("pageSize", dashboard.dataset.pageSize || "10");
        for (const [key, value] of Array.from(params.entries())) {
            if (!value) {
                params.delete(key);
            }
        }

        const tableWrap = document.getElementById("resultsTableWrap");
        const loading = document.getElementById("resultsLoading");
        tableWrap.hidden = true;
        tableWrap.setAttribute("aria-busy", "true");
        loading.hidden = false;

        try {
            const response = await fetch(`${dashboard.dataset.searchUrl}?${params.toString()}`, {
                headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" },
                signal: requestController.signal
            });
            const payload = await readResponseBody(response);
            if (!response.ok) {
                throw new Error(problemMessage(payload));
            }

            dashboard.dataset.page = String(payload.page);
            renderResults(payload);
        } catch (error) {
            if (error.name !== "AbortError") {
                console.error(error);
                showToast(error.message || "Không thể tải kết quả thi.", "error");
            }
        } finally {
            if (resultsAbortController === requestController) {
                resultsAbortController = null;
                loading.hidden = true;
                tableWrap.hidden = false;
                tableWrap.setAttribute("aria-busy", "false");
            }
        }
    }

    function renderSessionRows(sessions) {
        const body = document.getElementById("sessionsBody");
        body.replaceChildren();
        document.getElementById("sessionCount").textContent = `${sessions.length} đợt thi`;

        if (!sessions.length) {
            const row = document.createElement("tr");
            row.className = "empty-row";
            const cell = document.createElement("td");
            cell.colSpan = 6;
            const empty = document.createElement("div");
            empty.className = "empty-state";
            const title = document.createElement("h3");
            title.textContent = "Chưa có đợt thi";
            const message = document.createElement("p");
            message.textContent = "Tạo đợt thi trước khi nhập kết quả cho sinh viên.";
            const createButton = makeActionButton(
                "Tạo đợt thi đầu tiên",
                "btn btn-primary",
                {
                    "data-open-modal": "",
                    "data-url": sessionsPage.dataset.createUrl,
                    "data-modal-title": "Thêm đợt thi"
                });
            empty.append(title, message, createButton);
            cell.append(empty);
            row.append(cell);
            body.append(row);
            return;
        }

        sessions.forEach((session) => {
            const row = document.createElement("tr");
            const nameCell = document.createElement("td");
            nameCell.dataset.label = "Tên đợt thi";
            const name = document.createElement("span");
            name.className = "student-name";
            name.textContent = session.sessionName;
            nameCell.append(name);

            const dateCell = document.createElement("td");
            dateCell.dataset.label = "Ngày thi";
            dateCell.className = "tabular-nums";
            const date = new Date(`${session.examDate}T00:00:00`);
            dateCell.textContent = Number.isNaN(date.getTime())
                ? session.examDate
                : new Intl.DateTimeFormat("vi-VN").format(date);

            const typeCell = document.createElement("td");
            typeCell.dataset.label = "Chứng chỉ";
            const typeTag = document.createElement("span");
            typeTag.className = "certificate-tag";
            typeTag.textContent = session.certificateType;
            typeCell.append(typeTag);

            const passingCell = document.createElement("td");
            passingCell.dataset.label = "Ngưỡng đạt";
            passingCell.className = "text-end tabular-nums";
            passingCell.textContent = Number(session.passingScore).toLocaleString("vi-VN", { maximumFractionDigits: 2 });

            const resultCell = document.createElement("td");
            resultCell.dataset.label = "Số kết quả";
            resultCell.className = "text-end tabular-nums";
            resultCell.textContent = session.resultCount;

            const actions = document.createElement("td");
            actions.dataset.label = "Thao tác";
            actions.className = "row-actions";
            actions.append(
                makeActionButton("Sửa", "btn btn-sm btn-outline-secondary", {
                    "data-open-modal": "",
                    "data-url": idUrl(sessionsPage.dataset.editUrl, session.id),
                    "data-modal-title": "Sửa đợt thi"
                }, ` ${session.sessionName}`),
                makeActionButton("Xóa", "btn btn-sm btn-quiet-danger", {
                    "data-confirm-delete": "",
                    "data-delete-url": idUrl(sessionsPage.dataset.deleteUrl, session.id),
                    "data-delete-label": `đợt thi ${session.sessionName}`
                }, ` ${session.sessionName}`));

            row.append(nameCell, dateCell, typeCell, passingCell, resultCell, actions);
            body.append(row);
        });
    }

    async function refreshSessions() {
        if (!sessionsPage) {
            return;
        }

        const table = document.getElementById("sessionsTableWrap");
        const loading = document.getElementById("sessionLoading");
        table.hidden = true;
        table.setAttribute("aria-busy", "true");
        loading.hidden = false;
        try {
            const response = await fetch(sessionsPage.dataset.listUrl, {
                headers: { "X-Requested-With": "XMLHttpRequest", "Accept": "application/json" }
            });
            const payload = await readResponseBody(response);
            if (!response.ok) {
                throw new Error(problemMessage(payload));
            }
            renderSessionRows(payload);
        } catch (error) {
            console.error(error);
            showToast(error.message || "Không thể tải danh sách đợt thi.", "error");
        } finally {
            loading.hidden = true;
            table.hidden = false;
            table.setAttribute("aria-busy", "false");
        }
    }

    async function refreshVisibleData(kind) {
        if (kind === "session") {
            await refreshSessions();
        }
        if (dashboard) {
            const currentPage = Number(dashboard.dataset.page) || 1;
            await loadResults(kind === "result" ? currentPage : 1);
        }
    }

    function restoreFocus() {
        if (returnFocusElement?.isConnected) {
            returnFocusElement.focus();
        } else {
            const fallback = dashboard?.querySelector("[data-open-modal]")
                || sessionsPage?.querySelector("[data-open-modal]");
            fallback?.focus();
        }
        returnFocusElement = null;
    }

    document.addEventListener("click", async (event) => {
        const openButton = event.target.closest("[data-open-modal]");
        if (openButton) {
            event.preventDefault();
            await openForm(openButton);
            return;
        }

        const deleteTrigger = event.target.closest("[data-confirm-delete]");
        if (deleteTrigger) {
            event.preventDefault();
            returnFocusElement = deleteTrigger;
            activeDeleteUrl = deleteTrigger.dataset.deleteUrl;
            activeDeleteKind = deleteTrigger.closest("#sessionsPage") ? "session" : "result";
            deleteDescription.textContent = `Bạn có chắc muốn xóa ${deleteTrigger.dataset.deleteLabel || "mục này"}? Thao tác không thể hoàn tác.`;
            deleteError.hidden = true;
            deleteError.replaceChildren();
            deleteModal.show();
            return;
        }

        const pageButton = event.target.closest("[data-results-page]");
        if (pageButton && dashboard) {
            await loadResults(Number(pageButton.dataset.resultsPage));
            return;
        }

        const resetButton = event.target.closest("[data-reset-filters]");
        if (resetButton && dashboard) {
            document.getElementById("searchTerm").value = "";
            document.getElementById("examSessionId").value = "";
            document.getElementById("isPassed").value = "";
            await loadResults(1);
        }
    });

    document.addEventListener("submit", async (event) => {
        const form = event.target.closest("[data-ajax-form]");
        if (!form) {
            return;
        }

        event.preventDefault();
        clearValidation(form);
        if (!form.reportValidity()) {
            return;
        }

        const submitButton = form.querySelector("button[type='submit']");
        if (submitButton) {
            submitButton.disabled = true;
        }

        try {
            const response = await fetch(form.action, {
                method: "POST",
                body: new FormData(form),
                headers: requestHeaders()
            });
            const payload = await readResponseBody(response);

            if (response.status === 400 && payload.errors) {
                renderValidation(form, payload);
                const firstInvalid = form.querySelector(".is-invalid");
                firstInvalid?.focus();
                return;
            }
            if (!response.ok) {
                throw new Error(problemMessage(payload));
            }

            const kind = form.dataset.kind;
            formModal.hide();
            showToast(kind === "session" ? "Đã lưu đợt thi." : "Đã lưu kết quả thi.");
            await refreshVisibleData(kind);
        } catch (error) {
            console.error(error);
            showToast(error.message || "Không thể lưu dữ liệu.", "error");
        } finally {
            if (submitButton?.isConnected) {
                submitButton.disabled = false;
            }
        }
    });

    deleteButton.addEventListener("click", async () => {
        if (!activeDeleteUrl) {
            return;
        }

        deleteButton.disabled = true;
        deleteError.hidden = true;
        deleteError.replaceChildren();
        try {
            const response = await fetch(activeDeleteUrl, {
                method: "POST",
                headers: requestHeaders()
            });
            if (response.status === 204) {
                deleteModal.hide();
                showToast("Đã xóa dữ liệu.");
                await refreshVisibleData(activeDeleteKind);
                return;
            }

            const problem = await readResponseBody(response);
            if (!response.ok) {
                deleteError.textContent = problemMessage(problem);
                deleteError.hidden = false;
                showToast(problemMessage(problem), "error");
                return;
            }
        } catch (error) {
            console.error(error);
            deleteError.textContent = error.message || "Không thể xóa dữ liệu.";
            deleteError.hidden = false;
            showToast(deleteError.textContent, "error");
        } finally {
            deleteButton.disabled = false;
        }
    });

    document.getElementById("resultFilters")?.addEventListener("submit", async (event) => {
        event.preventDefault();
        await loadResults(1);
    });

    document.getElementById("resultFilters")?.addEventListener("input", (event) => {
        if (event.target.id !== "searchTerm") {
            return;
        }
        window.clearTimeout(searchTimer);
        searchTimer = window.setTimeout(() => loadResults(1), 300);
    });

    document.getElementById("resultFilters")?.addEventListener("change", async (event) => {
        if (event.target.id === "examSessionId" || event.target.id === "isPassed") {
            await loadResults(1);
        }
    });

    formModalElement.addEventListener("shown.bs.modal", () => {
        const firstInput = modalBody.querySelector("input:not([type='hidden']):not([disabled]), select:not([disabled]), textarea:not([disabled])");
        firstInput?.focus();
    });
    formModalElement.addEventListener("hidden.bs.modal", () => {
        restoreFocus();
    });
    deleteModalElement.addEventListener("hidden.bs.modal", () => {
        activeDeleteUrl = null;
        activeDeleteKind = null;
        restoreFocus();
    });
})();
