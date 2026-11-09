// Assessment Create/Edit: show the battery field only for off-grid and hybrid, and backup hours
// only for hybrid. Elements carry data-show-for="OffGrid Hybrid" listing where they apply.
(function () {
    const select = document.getElementById('ConfigurationType');
    if (!select) {
        return;
    }

    function update() {
        document.querySelectorAll('[data-show-for]').forEach((element) => {
            element.hidden = !element.dataset.showFor.split(' ').includes(select.value);
        });
    }

    select.addEventListener('change', update);
    update();
})();
