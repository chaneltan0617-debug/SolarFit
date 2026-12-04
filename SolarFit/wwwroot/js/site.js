// Small behaviours used across SolarFit's signed-in pages. Uses Bootstrap's own JavaScript
// (loaded by _Layout.cshtml) and needs no other library.
(function () {
    // 1. Toasts: show the "Saved" style messages rendered by _Toasts.cshtml; they fade out on their own.
    document.querySelectorAll('.toast').forEach((element) => {
        bootstrap.Toast.getOrCreateInstance(element).show();
    });

    // 2. Tabs: open the tab named in the address, e.g. /assessments/details/5#bills, so that after
    //    adding a bill or sharing, the page comes back on the tab you were using.
    const openTabFromHash = () => {
        const name = window.location.hash.replace('#', '');
        const trigger = name ? document.querySelector(`[data-sf-tab="${name}"]`) : null;
        if (trigger) {
            bootstrap.Tab.getOrCreateInstance(trigger).show();
        }
    };
    openTabFromHash();
    window.addEventListener('hashchange', openTabFromHash);

    // Keep the address in step with the chosen tab, without jumping the page.
    document.querySelectorAll('[data-sf-tab]').forEach((trigger) => {
        trigger.addEventListener('shown.bs.tab', () => {
            history.replaceState(null, '', `#${trigger.dataset.sfTab}`);
        });
    });

})();
