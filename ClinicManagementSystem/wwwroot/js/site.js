// Theme toggle (Bootstrap 5.3): uses data-bs-theme on <body>
(function () {
    const key = 'cms.theme';

    function apply(theme) {
        const t = theme === 'dark' ? 'dark' : 'light';
        document.body.setAttribute('data-bs-theme', t);
    }

    function getSaved() {
        return localStorage.getItem(key) || 'light';
    }

    function toggle() {
        const next = (getSaved() === 'dark') ? 'light' : 'dark';
        localStorage.setItem(key, next);
        apply(next);
    }

    document.addEventListener('DOMContentLoaded', () => {
        apply(getSaved());

        const btn = document.getElementById('themeToggle');
        if (btn) btn.addEventListener('click', toggle);
    });
})();
