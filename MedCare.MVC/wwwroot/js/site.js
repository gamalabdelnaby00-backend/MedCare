(() => {
  const key = 'medcare-theme';
  if (localStorage.getItem(key) === 'dark') document.body.classList.add('dark');
  document.getElementById('themeToggle')?.addEventListener('click', () => {
    document.body.classList.toggle('dark');
    localStorage.setItem(key, document.body.classList.contains('dark') ? 'dark' : 'light');
  });
})();
