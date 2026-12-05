(function () {
    document.querySelectorAll("[data-ax-menu]").forEach(function (button) {
        var nav = document.getElementById(button.getAttribute("aria-controls"));
        button.addEventListener("click", function () {
            var open = nav.classList.toggle("open");
            button.setAttribute("aria-expanded", open ? "true" : "false");
        });
    });

    function pad(n) { return n < 10 ? "0" + n : String(n); }

    function tick() {
        document.querySelectorAll("[data-ends]").forEach(function (el) {
            var left = new Date(el.getAttribute("data-ends")).getTime() - Date.now();
            if (left <= 0) { el.textContent = "Ended"; return; }
            var s = Math.floor(left / 1000);
            var d = Math.floor(s / 86400);
            var h = Math.floor((s % 86400) / 3600);
            var m = Math.floor((s % 3600) / 60);
            var sec = s % 60;
            el.textContent = d > 0 ? d + "d " + pad(h) + ":" + pad(m) + ":" + pad(sec) : pad(h) + ":" + pad(m) + ":" + pad(sec);
        });
    }
    if (document.querySelector("[data-ends]")) { tick(); setInterval(tick, 1000); }

    document.querySelectorAll("[data-gallery]").forEach(function (gallery) {
        var main = gallery.querySelector("[data-gallery-main]");
        gallery.querySelectorAll("[data-gallery-thumb]").forEach(function (thumb) {
            thumb.addEventListener("click", function () {
                main.src = thumb.getAttribute("data-gallery-thumb");
                gallery.querySelectorAll("[data-gallery-thumb]").forEach(function (t) {
                    t.classList.toggle("on", t === thumb);
                    t.setAttribute("aria-pressed", t === thumb ? "true" : "false");
                });
            });
        });
    });

    document.querySelectorAll("[data-show-password]").forEach(function (button) {
        var input = document.getElementById(button.getAttribute("data-show-password"));
        button.addEventListener("click", function () {
            var hidden = input.type === "password";
            input.type = hidden ? "text" : "password";
            button.textContent = hidden ? "Hide" : "Show";
        });
    });

    document.querySelectorAll("[data-autosubmit]").forEach(function (el) {
        el.addEventListener("change", function () { el.form.submit(); });
    });
})();
