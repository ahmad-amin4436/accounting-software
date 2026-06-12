/* ============================================================================
   FinVerse ERP — application shell behaviour
   Sidebar, theming, notifications, SignalR live updates, AI assistant.
   Exposes window.FinVerse with chart-theming helpers used by views.
   ========================================================================= */
(function () {
    "use strict";

    const $ = (sel, ctx = document) => ctx.querySelector(sel);
    const $$ = (sel, ctx = document) => Array.from(ctx.querySelectorAll(sel));

    /* ---------- Theme palette helper (read CSS variables) ----------------- */
    function cssVar(name) {
        return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    }

    const FinVerse = {
        palette() {
            return {
                accent: cssVar("--accent") || "#3b82f6",
                accent2: cssVar("--accent-2") || "#6366f1",
                success: cssVar("--success") || "#10b981",
                warning: cssVar("--warning") || "#f59e0b",
                danger: cssVar("--danger") || "#ef4444",
                text: cssVar("--text") || "#e2e8f0",
                muted: cssVar("--text-muted") || "#94a3b8",
                faint: cssVar("--text-faint") || "#64748b",
                grid: cssVar("--border") || "rgba(148,163,184,0.14)"
            };
        },
        money(n) {
            return new Intl.NumberFormat("en-US", {
                style: "currency", currency: "USD", maximumFractionDigits: 0
            }).format(n);
        },
        // Registry of redraw callbacks so charts can re-theme on theme switch.
        _redraws: [],
        onThemeChange(fn) { this._redraws.push(fn); }
    };
    window.FinVerse = FinVerse;

    /* ---------- Sidebar collapse / mobile ------------------------------- */
    const sidebar = $("#sidebar");
    const toggle = $("#sidebarToggle");
    const backdrop = $("#sidebarBackdrop");
    const isMobile = () => window.matchMedia("(max-width: 860px)").matches;

    if (toggle) {
        toggle.addEventListener("click", () => {
            if (isMobile()) {
                sidebar.classList.toggle("mobile-open");
            } else {
                sidebar.classList.toggle("collapsed");
                localStorage.setItem("finverse-sidebar", sidebar.classList.contains("collapsed") ? "1" : "0");
            }
        });
    }
    if (backdrop) backdrop.addEventListener("click", () => sidebar.classList.remove("mobile-open"));
    if (localStorage.getItem("finverse-sidebar") === "1" && !isMobile()) sidebar.classList.add("collapsed");

    /* ---------- Theme toggle -------------------------------------------- */
    const themeToggle = $("#themeToggle");
    function applyThemeIcon() {
        const dark = document.documentElement.getAttribute("data-theme") === "dark";
        const icon = themeToggle?.querySelector("i");
        if (icon) icon.className = dark ? "bi bi-moon-stars" : "bi bi-sun";
    }
    applyThemeIcon();
    if (themeToggle) {
        themeToggle.addEventListener("click", () => {
            const next = document.documentElement.getAttribute("data-theme") === "dark" ? "light" : "dark";
            document.documentElement.setAttribute("data-theme", next);
            localStorage.setItem("finverse-theme", next);
            applyThemeIcon();
            // Let charts re-theme with the new palette.
            FinVerse._redraws.forEach(fn => { try { fn(); } catch (e) { /* noop */ } });
        });
    }

    /* ---------- Global search keyboard shortcut (Ctrl + /) -------------- */
    document.addEventListener("keydown", (e) => {
        if ((e.ctrlKey || e.metaKey) && e.key === "/") {
            e.preventDefault();
            $("#globalSearch")?.focus();
        }
    });

    /* ---------- Notifications dropdown ----------------------------------- */
    const notifBtn = $("#notifBtn");
    const notifDropdown = $("#notifDropdown");
    const notifList = $("#notifList");
    const notifDot = $("#notifDot");

    if (notifBtn) {
        notifBtn.addEventListener("click", (e) => {
            e.stopPropagation();
            notifDropdown.classList.toggle("open");
            if (notifDot) notifDot.style.display = "none";
        });
        document.addEventListener("click", (e) => {
            if (!notifDropdown.contains(e.target) && !notifBtn.contains(e.target))
                notifDropdown.classList.remove("open");
        });
    }
    $("#notifClear")?.addEventListener("click", (e) => {
        e.preventDefault();
        if (notifList) notifList.innerHTML = '<li style="padding:18px;color:var(--text-faint);font-size:13px;">No new notifications.</li>';
    });

    function timeAgo(date) {
        const s = Math.floor((Date.now() - date) / 1000);
        if (s < 60) return "just now";
        if (s < 3600) return Math.floor(s / 60) + "m ago";
        return Math.floor(s / 3600) + "h ago";
    }
    function pushNotification(message, level) {
        if (!notifList) return;
        const cls = level === "warning" ? "warning" : "success";
        const icon = level === "warning" ? "exclamation-triangle" : "check-lg";
        const li = document.createElement("li");
        li.innerHTML = `<span class="fi ${cls}"><i class="bi bi-${icon}"></i></span>
                        <div class="body"><p>${message}</p><time>${timeAgo(Date.now())}</time></div>`;
        notifList.prepend(li);
        while (notifList.children.length > 12) notifList.removeChild(notifList.lastChild);
        if (notifDot && !notifDropdown.classList.contains("open")) notifDot.style.display = "block";
    }
    window.FinVerse.pushNotification = pushNotification;

    /* ---------- SignalR live updates ------------------------------------ */
    if (window.signalR) {
        const conn = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/finance")
            .withAutomaticReconnect()
            .build();

        conn.on("Notification", (n) => {
            pushNotification(n.message, n.level);
        });
        conn.on("MetricUpdated", (m) => {
            // Views can subscribe via FinVerse.onMetric.
            (FinVerse._metricHandlers || []).forEach(h => h(m));
        });

        const liveDot = $("#liveDot");
        conn.start()
            .then(() => { if (liveDot) liveDot.classList.add("live"); })
            .catch(() => { if (liveDot) { liveDot.classList.remove("live"); liveDot.style.background = "var(--danger)"; } });

        conn.onreconnecting(() => { if (liveDot) liveDot.style.background = "var(--warning)"; });
        conn.onreconnected(() => { if (liveDot) { liveDot.classList.add("live"); liveDot.style.background = ""; } });
    }
    FinVerse._metricHandlers = [];
    FinVerse.onMetric = (fn) => FinVerse._metricHandlers.push(fn);

    /* ---------- Knowledge Layer tabs (event-delegated) ------------------ */
    document.addEventListener("click", function (e) {
        const tab = e.target.closest(".know__tab");
        if (!tab) return;
        const card = tab.closest("[data-know]");
        if (!card) return;
        card.querySelectorAll(".know__tab").forEach(t => t.classList.remove("active"));
        card.querySelectorAll(".know__panel").forEach(p => p.classList.remove("active"));
        tab.classList.add("active");
        const panel = card.querySelector('.know__panel[data-panel="' + tab.dataset.tab + '"]');
        if (panel) panel.classList.add("active");
    });

    /* ---------- AI assistant (rule-based demo copilot) ------------------- */
    const aiFab = $("#aiFab");
    const aiPanel = $("#aiPanel");
    const aiBody = $("#aiBody");
    const aiInput = $("#aiInput");

    const aiKnowledge = [
        { k: ["accrued expense", "accrual"], a: "An <b>accrued expense</b> is a cost you've incurred but haven't paid yet — e.g. salaries earned by employees before payday. You record it with a debit to an expense and a credit to a liability (Accrued Liabilities). This keeps expenses in the period they relate to (the <i>matching principle</i>)." },
        { k: ["current ratio"], a: "The <b>current ratio</b> = Current Assets ÷ Current Liabilities. It measures short-term liquidity — your ability to pay bills due within a year. A ratio above <b>1.5–2.0</b> is generally healthy; below 1.0 signals possible cash-flow stress." },
        { k: ["profit decreasing", "why is profit", "profit down"], a: "Profit usually falls for one of three reasons: <b>1)</b> revenue dipped, <b>2)</b> cost of goods sold rose (margin squeeze), or <b>3)</b> operating expenses grew faster than sales. Check the Income Statement trend — in your data, marketing spend is rising each month, which compresses net margin even as revenue grows." },
        { k: ["expense trend", "show expense"], a: "Your expenses are trending upward, driven mainly by COGS (≈55% of revenue) and rising marketing spend. Open the <a href='/Dashboard'>Executive Dashboard</a> → Revenue vs Expense chart to see the month-by-month breakdown." },
        { k: ["debit", "credit"], a: "<b>Debits</b> and <b>credits</b> are the two sides of every entry. Assets &amp; Expenses increase with a debit; Liabilities, Equity &amp; Revenue increase with a credit. Every journal entry must have total debits = total credits — that's double-entry bookkeeping." },
        { k: ["working capital"], a: "<b>Working capital</b> = Current Assets − Current Liabilities. It's the cash cushion that funds day-to-day operations. Positive and growing is good; shrinking working capital can foreshadow liquidity problems." },
        { k: ["depreciation"], a: "<b>Depreciation</b> spreads the cost of a long-lived asset (like equipment) over its useful life, instead of expensing it all at once. Each period you debit Depreciation Expense and credit Accumulated Depreciation — matching the asset's cost to the revenue it helps generate." },
        { k: ["balance sheet"], a: "The <b>Balance Sheet</b> is a snapshot of what you own and owe at a point in time. It always balances: <b>Assets = Liabilities + Equity</b>. Assets are resources; liabilities are obligations; equity is the owners' residual stake." }
    ];

    function aiReply(question) {
        const q = question.toLowerCase();
        const hit = aiKnowledge.find(e => e.k.some(key => q.includes(key)));
        return hit ? hit.a
            : "Great question! In a production build I'd connect to Claude to answer that in depth. For now try asking about <i>accrued expense</i>, <i>current ratio</i>, <i>depreciation</i>, <i>working capital</i>, or <i>why profit is decreasing</i>.";
    }
    function addMsg(text, who) {
        const div = document.createElement("div");
        div.className = "ai-msg " + who;
        div.innerHTML = text;
        aiBody.appendChild(div);
        aiBody.scrollTop = aiBody.scrollHeight;
    }
    function askAI(q) {
        if (!q.trim()) return;
        addMsg(q, "user");
        aiInput.value = "";
        setTimeout(() => addMsg(aiReply(q), "bot"), 380);
    }

    aiFab?.addEventListener("click", () => aiPanel.classList.toggle("open"));
    $("#aiClose")?.addEventListener("click", () => aiPanel.classList.remove("open"));
    $("#aiSend")?.addEventListener("click", () => askAI(aiInput.value));
    aiInput?.addEventListener("keydown", (e) => { if (e.key === "Enter") askAI(aiInput.value); });
    $$(".ai-suggest button").forEach(b => b.addEventListener("click", () => askAI(b.dataset.q)));

})();
