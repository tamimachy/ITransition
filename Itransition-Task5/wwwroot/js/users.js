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
// Click a column header to sort. The choice is kept while the browser tab is open.
const headers = [...document.querySelectorAll('th[data-sort]')];
let sorting = { key: 'seen', desc: true };
try { sorting = JSON.parse(sessionStorage.getItem('sorting')) ?? sorting; } catch { }

function compareRows(a, b) {
    const x = a.dataset[sorting.key] ?? '', y = b.dataset[sorting.key] ?? '';
    if (!x || !y) return (x ? 0 : 1) - (y ? 0 : 1); // empty values go last
    return x.localeCompare(y) * (sorting.desc ? -1 : 1);
}

function applySort() {
    const byEmail = (a, b) => a.dataset.email.localeCompare(b.dataset.email);
    rows.sort((a, b) => compareRows(a, b) || byEmail(a, b));
    document.querySelector('tbody').append(...rows);
    headers.forEach(header => {
        const arrow = header.dataset.sort !== sorting.key ? '' : sorting.desc ? 'bi-arrow-down' : 'bi-arrow-up';
        header.querySelector('i').className = `bi text-secondary ${arrow}`;
    });
}

function changeSort(key) {
    sorting = { key, desc: sorting.key === key ? !sorting.desc : key === 'seen' };
    sessionStorage.setItem('sorting', JSON.stringify(sorting));
    applySort();
}

headers.forEach(header => {
    header.addEventListener('click', () => changeSort(header.dataset.sort));
    header.addEventListener('keydown', event => {
        if (event.key === 'Enter') changeSort(header.dataset.sort);
    });
});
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
applySort();
applyFilter();