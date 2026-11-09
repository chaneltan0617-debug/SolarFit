// Assessment Details page: add, edit, and remove appliances without reloading the page (AJAX).
// The server (ApplianceController) validates every request again and returns either the
// finished table row as HTML, or a 400 response listing the validation errors.
(function () {
    const form = document.getElementById('appliance-form');
    if (!form) {
        return; // installers see the table read-only
    }

    const rows = document.getElementById('appliance-rows');
    const emptyMessage = document.getElementById('appliance-empty');
    const errorBox = document.getElementById('appliance-errors');
    const title = document.getElementById('appliance-form-title');
    const submitButton = document.getElementById('appliance-submit');
    const cancelButton = document.getElementById('appliance-cancel');
    const referenceInput = document.getElementById('appliance-reference');
    const editor = document.getElementById('appliance-editor');
    const addUrl = form.action;
    let editingRow = null;

    const field = (name) => form.querySelector(`[name="NewAppliance.${name}"]:not([type="hidden"])`);
    const token = () => form.querySelector('input[name="__RequestVerificationToken"]').value;

    // Picking a reference appliance copies its name, typical watts, and motor flag into the form.
    referenceInput.addEventListener('change', () => {
        const option = Array.from(document.querySelectorAll('#appliance-reference-list option'))
            .find((o) => o.value === referenceInput.value);
        if (!option) {
            return;
        }
        field('Name').value = option.dataset.name;
        field('Watts').value = option.dataset.watts;
        field('IsMotorLoad').checked = option.dataset.motor === 'true';
        referenceInput.value = '';
        field('HoursPerDay').focus();
    });

    form.addEventListener('submit', async (event) => {
        event.preventDefault();
        // Same client-side rules the lab forms use (jQuery unobtrusive validation).
        if (window.jQuery && !window.jQuery(form).valid()) {
            return;
        }
        clearErrors();
        submitButton.disabled = true;
        try {
            const response = await fetch(editingRow ? editingRow.dataset.editUrl : addUrl, {
                method: 'POST',
                body: new FormData(form) // includes the anti-forgery token
            });
            if (response.ok) {
                const html = await response.text();
                if (editingRow) {
                    editingRow.outerHTML = html;
                } else {
                    rows.insertAdjacentHTML('beforeend', html);
                }
                resetForm();
                updateEmptyMessage();
            } else if (response.status === 400) {
                showErrors(await response.json());
            } else {
                showErrors({ '': ['Something went wrong. Please reload the page and try again.'] });
            }
        } catch {
            showErrors({ '': ['Could not reach the server. Check your connection and try again.'] });
        } finally {
            submitButton.disabled = false;
        }
    });

    // Edit and Remove buttons live inside rows that may be added later, so listen on the table body.
    rows.addEventListener('click', async (event) => {
        const button = event.target.closest('button[data-action]');
        if (!button) {
            return;
        }
        const row = button.closest('tr');
        if (button.dataset.action === 'edit') {
            startEdit(row);
        } else if (button.dataset.action === 'remove') {
            await removeRow(row);
        }
    });

    cancelButton.addEventListener('click', resetForm);

    function startEdit(row) {
        resetForm();
        editingRow = row;
        field('Name').value = row.dataset.name;
        field('Watts').value = row.dataset.watts;
        field('Quantity').value = row.dataset.quantity;
        field('HoursPerDay').value = row.dataset.hours;
        field('UsagePeriod').value = row.dataset.period;
        const critical = field('IsCritical'); // absent when brownouts don't need backup
        if (critical) {
            critical.checked = row.dataset.critical === 'true';
        }
        field('IsMotorLoad').checked = row.dataset.motor === 'true';
        title.textContent = `Edit "${row.dataset.name}"`;
        submitButton.textContent = 'Save changes';
        cancelButton.hidden = false;
        editor.scrollIntoView({ behavior: 'smooth', block: 'start' });
        field('Name').focus();
    }

    async function removeRow(row) {
        if (!confirm(`Remove "${row.dataset.name}" from this assessment?`)) {
            return;
        }
        const response = await fetch(row.dataset.removeUrl, {
            method: 'POST',
            body: new URLSearchParams({ __RequestVerificationToken: token() })
        });
        if (response.ok) {
            if (row === editingRow) {
                resetForm();
            }
            row.remove();
            updateEmptyMessage();
        } else {
            showErrors({ '': ['The appliance could not be removed. Please reload the page and try again.'] });
        }
    }

    function resetForm() {
        form.reset();
        editingRow = null;
        title.textContent = 'Add an appliance';
        submitButton.textContent = 'Add appliance';
        cancelButton.hidden = true;
        clearErrors();
        if (window.jQuery) {
            window.jQuery(form).validate().resetForm();
        }
    }

    // errors looks like { "NewAppliance.Watts": ["Watts must be greater than 0."] }
    function showErrors(errors) {
        const general = [];
        for (const [key, messages] of Object.entries(errors)) {
            const span = form.querySelector(`[data-valmsg-for="${key}"]`);
            if (span) {
                span.textContent = messages.join(' ');
                span.classList.replace('field-validation-valid', 'field-validation-error');
            } else {
                general.push(...messages);
            }
        }
        errorBox.textContent = general.join(' ');
    }

    function clearErrors() {
        errorBox.textContent = '';
        form.querySelectorAll('[data-valmsg-for]').forEach((span) => {
            span.textContent = '';
        });
    }

    function updateEmptyMessage() {
        emptyMessage.hidden = rows.querySelector('tr') !== null;
    }
})();
