# ChudOS Menu Servers plan

Keep Menu Servers as a separate project from the beta. Any future Gorilla Tag integration must honor the game's official authentication and moderation decisions. If the game reports a ban or denies access, keep that denial in place and stop the join flow. If there is no supported way to verify eligibility for an integrated mode, leave that mode unavailable.

Prototype a standalone ChudOS sandbox with authorized content, a separate Photon application and PlayFab title, and its own accounts and moderation. Use the services' supported authentication flows. Keep the sandbox's room and account data separate from Gorilla Tag.

Add a dedicated Menu Servers page for creating invite-only rooms, joining with an invite, and changing the game mode. The host selects the mode and active rule set. The server checks room access and validates mode changes, and the client shows which tools each mode supports. Start with a practice mode, a movement course, and a consensual tag mode.

Test invite expiry, host migration, disconnects, incompatible clients, disallowed mod actions, and join denial before rolling out the first sandbox build.
