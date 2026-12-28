// Dev server proxy: the browser only talks to http://localhost:4300, so the gateway session cookie is first-party and
// no CORS is needed. The AppHost passes the gateway address in WM_API_URL.
// The gateway must build the OIDC redirect_uri on the browser's origin (http://localhost:4300): changeOrigin stays
// false so it sees Host=localhost:4300, and the HTTP endpoint is used so the scheme matches.
const target = process.env['WM_API_URL'] ?? 'http://localhost:5180';

module.exports = {
  '/api': {
    target,
    secure: false,
    changeOrigin: false,
    xfwd: true,
  },
};
