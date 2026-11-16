// KOINU dark mode.
// Runs before the page shows, so there's no white flash when dark mode is saved.
// Blazor calls koinuTheme.get() and koinuTheme.set("dark" | "light") through ThemeService.
(function () {
    var KEY = "koinu-theme";

    function apply(theme) {
        document.documentElement.setAttribute("data-theme", theme === "dark" ? "dark" : "light");
    }

    var saved = null;
    try { saved = localStorage.getItem(KEY); } catch (e) { }
    apply(saved);

    window.koinuTheme = {
        get: function () { return document.documentElement.getAttribute("data-theme") || "light"; },
        set: function (theme) {
            apply(theme);
            try { localStorage.setItem(KEY, theme); } catch (e) { }
        }
    };
})();
