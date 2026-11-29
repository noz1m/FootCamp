// StadiumHub: применяет сохранённую вселенную/тему до загрузки приложения (Design System 1.2).
// Приоритет: URL → cookie. Внешний файл — чтобы не ослаблять CSP (script-src 'self').
(function () {
  var themes = { sport: ['football', 'basketball', 'volleyball', 'tennis-grass', 'tennis-clay'], esports: ['cs2', 'dota2'] };
  function cookie(name) {
    var m = document.cookie.match(new RegExp('(?:^|; )' + name + '=([^;]*)'));
    return m ? decodeURIComponent(m[1]) : null;
  }
  var u = cookie('sh_universe');
  var t = cookie('sh_theme');
  var m = location.pathname.match(/^\/(sport|esports)\/([^/]+)/);
  if (m) {
    u = m[1];
    t = m[2] === 'tennis' ? (new URLSearchParams(location.search).get('surface') === 'clay' ? 'tennis-clay' : 'tennis-grass') : m[2];
  }
  if (!themes[u]) u = 'sport';
  if (themes[u].indexOf(t) < 0) t = themes[u][0];
  var root = document.documentElement;
  root.setAttribute('data-universe', u);
  root.setAttribute('data-theme', t);
  root.setAttribute('data-mode', cookie('sh_mode') === 'light' ? 'light' : 'dark');
  if (cookie('sh_lang') === 'tg') root.setAttribute('lang', 'tg');
})();
