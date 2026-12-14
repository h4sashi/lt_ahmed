# Sleepy Sailor Store — guest checkout prototype

Requires Node.js 18+. No dependencies. Run `npm start` and visit http://localhost:3000. Alternatively serve the public directory with any static web server.

Includes game navigation, nine provisional products, category filters, guest checkout, coin quantity, recipient review, and illustrative SVG artwork. No real payments or Player ID verification. No personal details are transmitted or persisted by the demo.

To add games, extend the games and products arrays in public/app.js, assigning each product its gameId. Replace placeholder artwork and prices with approved assets. For production, move catalogue/pricing to the server and implement per-game PlayFab recipient validation, Paystack initialization (server-calculated amounts), verified webhooks, durable orders, idempotent fulfillment, and secure guest order lookup. Keep all credentials server-side. Do not enable live payments until tested. See the prior commerce integration handoff for payment and fulfillment safety requirements, excluding storefront authentication.

This is a standalone reconstruction of the interactive preview, not a patch of the currently deployed store. No deployment has been performed.
