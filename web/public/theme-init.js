// Applies the saved theme before the first paint, so a dark page never flashes white.
// Same storage key as provideUiKit({ themeStorageKey }) in app.config.ts.
(function () {
  try {
    var theme = localStorage.getItem('wm-theme');
    if (theme === 'light' || theme === 'dark') {
      document.documentElement.setAttribute('data-theme', theme);
    }
  } catch (e) {
    // Storage blocked (private mode, policies): the system theme applies.
  }
})();
