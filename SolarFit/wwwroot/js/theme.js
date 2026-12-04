// Apply the saved preference before the styles load, so dark pages don't flash light.
(() => {
    const key = 'solarfit-theme';
    const root = document.documentElement;
    const themeColor = document.querySelector('meta[name="theme-color"]');

    function apply(theme) {
        const dark = theme === 'dark';
        root.dataset.bsTheme = dark ? 'dark' : 'light';
        themeColor?.setAttribute('content', dark ? '#151819' : '#f7f5f1');
    }

    function restore() {
        try {
            apply(window.localStorage.getItem(key));
        } catch {
            // If storage is unavailable, use the current mode (initially light).
        }
    }

    restore();
    window.addEventListener('pageshow', event => {
        if (event.persisted) restore();
    });
    window.addEventListener('storage', event => {
        if (event.key === key || event.key === null) restore();
    });

    document.addEventListener('DOMContentLoaded', () => {
        document.querySelectorAll('[data-sf-theme-toggle]').forEach(button => {
            button.hidden = false;
            button.addEventListener('click', () => {
                const theme = root.dataset.bsTheme === 'dark' ? 'light' : 'dark';
                apply(theme);
                try {
                    window.localStorage.setItem(key, theme);
                } catch {
                    // Theme switching still works for this page.
                }
            });
        });
    });
})();
