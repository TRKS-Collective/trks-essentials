# Changelog

## 0.3.0

- New module Homes: `/sethome`, `/home`, `/delhome` and `/listhome`.
- New module Sort: stacks and sorts bags, chests and vessels with the middle mouse button (or another key) or with `/sort`.
- New module Waypoint sharing: `/wp-share` copies waypoints to a player or a group.
- `/back` looks for the nearest safe place instead of returning players into lava, water, fire or walls.
- The mod can now be installed on the client too. Only the middle mouse button needs it, players without the mod can still join.

## 0.2.0

- AFK module: supports the mod Hydrate or Diedrate. Its thirst stands still while a player is AFK. The mod stays optional.

## 0.1.0

First release, built for Vintage Story 1.23.0-pre.5.

- AFK module: `/afk` protects players who are away. Based on trks-afk 1.0.1, now in English and German.
- Back module: `/back` returns players to their last death point. Taken over from TRKS Back 0.1.0, saved death points are kept.
- `/back` ends AFK, so nobody stays protected at a dangerous death point.
- Every module can be switched off in `ModConfig/trksessentials.json`.
- Chat message for admins with all installed TRKS mods.
