const selectAll = document.getElementById('select-all');
const filter = document.getElementById('filter');
const rows = [...document.querySelectorAll('tbody tr')];
const actions = document.querySelectorAll('[data-needs-selection]');

const getBox = row => row.querySelector('input[name="ids"]');
const visibleBoxes = () => rows.filter(row => !row.hidden).map(getBox);

function refresh() {
    const boxes = visibleBoxes();
    const count = boxes.filter(box => box.checked).length;
    selectAll.checked = count > 0 && count === boxes.length;
    selectAll.indeterminate = count > 0 && count < boxes.length;
    actions.forEach(button => button.disabled = count === 0);
}

// Hidden rows are also unselected, so an action never touches a user you cannot see.
function applyFilter() {
    const text = filter.value.trim().toLowerCase();
    rows.forEach(row => {
        row.hidden = !row.textContent.toLowerCase().includes(text);
        if (row.hidden) getBox(row).checked = false;
    });
    refresh();
}

function showTimes() {
    dayjs.extend(dayjs_plugin_relativeTime);
    document.querySelectorAll('time').forEach(el => {
        const time = dayjs(el.dateTime);
        el.textContent = time.fromNow();
        el.title = time.format('MMMM D, YYYY HH:mm:ss');
        el.dataset.bsToggle = 'tooltip';
    });
}

selectAll.addEventListener('change', () => {
    visibleBoxes().forEach(box => box.checked = selectAll.checked);
    refresh();
});
rows.forEach(row => getBox(row).addEventListener('change', refresh));
filter.addEventListener('input', applyFilter);
filter.addEventListener('keydown', event => {
    if (event.key === 'Enter') event.preventDefault(); // Enter must not submit the form
});

showTimes();
document.querySelectorAll('[data-bs-toggle="tooltip"]').forEach(el => new bootstrap.Tooltip(el, { animation: false }));
applyFilter();