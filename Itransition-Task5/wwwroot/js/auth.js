const password = document.getElementById('Password');
const toggle = document.getElementById('toggle-password');

toggle.addEventListener('click', () => {
    const show = password.type === 'password';
    password.type = show ? 'text' : 'password';
    toggle.firstElementChild.className = show ? 'bi bi-eye-slash-fill' : 'bi bi-eye-fill';
});