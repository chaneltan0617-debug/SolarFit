// Assessment Create/Edit: when "We have no electricity connection" is ticked, hide the
// provider and brownout questions (elements marked data-grid-only), since they don't apply.
(function () {
    const noGrid = document.getElementById('NoGridConnection');
    if (!noGrid) {
        return;
    }

    function update() {
        document.querySelectorAll('[data-grid-only]').forEach((element) => {
            element.hidden = noGrid.checked;
        });
    }

    noGrid.addEventListener('change', update);
    update();
})();
