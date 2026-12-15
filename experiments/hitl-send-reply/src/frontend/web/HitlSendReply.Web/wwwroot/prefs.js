// The viewer's language and theme, kept in this browser. With nothing saved, the language follows
// the browser (Spanish for any "es-*", English otherwise) and the theme follows the system.
const key = 'hitl-desk-prefs';

export function load() {
  let saved = {};
  try { saved = JSON.parse(localStorage.getItem(key) ?? '{}') ?? {}; } catch { saved = {}; }
  const lang = saved.lang === 'es' || saved.lang === 'en'
    ? saved.lang
    : ((navigator.languages?.[0] ?? navigator.language ?? 'en').toLowerCase().startsWith('es') ? 'es' : 'en');
  const dark = typeof saved.dark === 'boolean'
    ? saved.dark
    : window.matchMedia?.('(prefers-color-scheme: dark)').matches === true;
  document.documentElement.lang = lang;
  return { lang, dark };
}

export function save(lang, dark) {
  document.documentElement.lang = lang;
  try { localStorage.setItem(key, JSON.stringify({ lang, dark })); } catch { /* private window: not kept */ }
}
