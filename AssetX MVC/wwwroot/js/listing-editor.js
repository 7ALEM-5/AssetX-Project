(function () {
    var form = document.querySelector("[data-steps]");
    if (!form) return;

    var sections = form.querySelectorAll("[data-step]");
    var labels = form.querySelectorAll("[data-step-label]");
    var back = form.querySelector("[data-step-back]");
    var next = form.querySelector("[data-step-next]");
    var finalButton = form.querySelector("[data-step-final]");
    var step = parseInt(form.getAttribute("data-start-step"), 10) || 1;
    var last = sections.length;

    function value(name) {
        var el = form.querySelector('[data-review="' + name + '"]');
        if (!el) return "";
        if (el.tagName === "SELECT") return el.value ? el.options[el.selectedIndex].text : "";
        return el.value.trim();
    }

    function money(v) {
        if (!v) return "—";
        return "EGP " + Number(v).toLocaleString("en-US");
    }

    function saleType() {
        var checked = form.querySelector("[data-sale-type]:checked");
        return checked ? checked.value : "FixedPrice";
    }

    function syncSaleType() {
        var type = saleType();
        form.querySelectorAll("[data-when]").forEach(function (block) {
            block.hidden = block.getAttribute("data-when") !== type;
        });
    }

    function fillReview() {
        var set = function (key, text) {
            var el = form.querySelector('[data-out="' + key + '"]');
            if (el) el.textContent = text || "—";
        };
        set("title", value("title"));
        set("category", value("category"));
        set("condition", value("condition"));
        set("quantity", value("quantity") ? value("quantity") + " units" : "");
        set("location", value("location"));
        set("description", value("description"));
        if (saleType() === "Auction") {
            set("saletype", "Auction, runs for " + (value("days") || "7") + " days");
            set("pricing", "Starts at " + money(value("starting")) + ", increments of " + money(value("increment")) + ", deposit " + money(value("deposit") || 0));
        } else {
            set("saletype", "Fixed price");
            set("pricing", money(value("price")) + " for the whole lot");
        }
    }

    function show(n) {
        step = Math.max(1, Math.min(last, n));
        sections.forEach(function (s) { s.hidden = parseInt(s.getAttribute("data-step"), 10) !== step; });
        labels.forEach(function (l) {
            var i = parseInt(l.getAttribute("data-step-label"), 10);
            l.classList.toggle("on", i === step);
            l.classList.toggle("done", i < step);
            if (i === step) l.setAttribute("aria-current", "step"); else l.removeAttribute("aria-current");
        });
        back.hidden = step === 1;
        next.hidden = step === last;
        finalButton.hidden = step !== last;
        if (step === last) fillReview();
    }

    back.addEventListener("click", function () { show(step - 1); window.scrollTo(0, 0); });
    next.addEventListener("click", function () { show(step + 1); window.scrollTo(0, 0); });
    form.querySelectorAll("[data-sale-type]").forEach(function (r) { r.addEventListener("change", syncSaleType); });

    var input = form.querySelector("[data-photo-input]");
    var count = form.querySelector("[data-photo-count]");
    if (input && count) {
        input.addEventListener("change", function () {
            var n = input.files.length;
            count.textContent = n === 0 ? "No new photos chosen" : n === 1 ? "1 photo chosen" : n + " photos chosen";
        });
    }

    syncSaleType();
    show(step);
})();
