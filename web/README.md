# web

Deliberately empty: the frontend framework is chosen per project.

1.  Create the app INSIDE this folder (React + Vite, Next.js, SvelteKit, Angular...).
2.  Proxy `/api` to the API in the dev server, so the browser sees ONE origin and the auth
    cookies just work, with no CORS setup. Vite example:

        server: { proxy: { '/api': { target: 'http://localhost:5080', ws: true } } }

3.  Send every request with `credentials: 'include'`.
4.  On a 401, call `POST /api/v1/auth/refresh` ONCE (single-flight: one refresh shared by all
    waiting requests), then retry. Never cache or auto-repeat the refresh call itself.
5.  Generate types from the API instead of writing them by hand:

        npx openapi-typescript http://localhost:5080/openapi/v1.json -o src/api/schema.d.ts

6.  Before production: add a Dockerfile here and uncomment the `web` service in
    docker-compose.yml. 🚧 The production compose file is in progress, see the
    [Roadmap](../README.md#roadmap).
