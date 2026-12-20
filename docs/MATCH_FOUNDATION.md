# Offline Match and Game Rules — Stage 4

## Scope and status

This stage adds the source-level offline match foundation: teams, player match state, team spawns, round flow, freeze/buy timers, economy, buy-zone validation, bomb defusal, hostage escort/rescue, score tracking, side switching, and match completion.

It is deliberately offline-only. No bots, networking, visual HUD, graphical buy menu, or map content is included. The scoreboard data is exposed for the Stage 7 interface.

## Scene setup

1. Create a Counter-Strike Memories > Match Rules asset. Assign it to a CSMMatchManager in the gameplay scene.
2. Add CSMMatchPlayer, CSMHealthArmor, CSMPlayerController, and CSMWeaponController to each player root. The manager discovers active player objects when it starts. Set a team manually or leave it as None for automatic balancing.
3. Add CSMSpawnPoint to each team spawn transform and set its team in the Inspector. Assign all spawn points to the manager.
4. Add trigger volumes with CSMBuyZone and assign them to the manager. A buy zone can be restricted to Terrorists or Counter-Terrorists; the default None setting is unrestricted. Buying is disabled outside a configured zone or inside a zone restricted to the other team.
5. For Bomb Defusal, add CSMBombSite trigger volumes, one CSMBombObjective, and assign the sites and bomb objective to the manager. The bomb object can reference an optional visual GameObject.
6. For Hostage Rescue, add CSMHostage to each hostage object (with a collider and Rigidbody; the component configures the Rigidbody as kinematic), add CSMHostageRescueZone to rescue-zone trigger volumes, and assign hostages to the manager. Set the rules asset's objective mode to Hostage Rescue.
7. Create CSMBuyItem assets for each purchasable weapon, armor option, ammunition item, or defuse kit. Configure price, item type, optional weapon definition, and optional team restriction.

Player interaction uses F. A Terrorist carrying the bomb can plant at a configured bombsite. A Counter-Terrorist can begin defusing a planted bomb or escort a nearby hostage; escorted hostages follow the player and are rescued by entering a rescue zone.

## Default match rules

Defaults are configurable in the CSMMatchRules asset:

| Rule | Default |
|---|---:|
| Starting money | $800 |
| Maximum money | $16,000 |
| Freeze time | 6 seconds |
| Buy time | 90 seconds |
| Round time | 300 seconds |
| C4 timer | 45 seconds |
| Defuse time | 10 seconds |
| Defuse kit time | 5 seconds |
| Side switch | After 15 rounds |
| Rounds to win | 16 |
| Loss bonus progression | $1,400 + $500 per consecutive loss, capped at $3,400 |
| Round win reward | $3,250 |

These are editable baseline settings, not a claim that every server configuration uses these values. ReGameDLL exposes the corresponding match cvars, including mp_buytime, mp_maxmoney, mp_roundtime, mp_freezetime, and mp_c4timer; round duration is converted from minutes to seconds in the game-rules implementation.

## Implemented behavior

- Players are assigned to Terrorists or Counter-Terrorists. Unassigned players are balanced when registered.
- Round start resets health, places players at a team spawn, clears defuse-kit ownership, assigns the C4 to a living Terrorist, and starts freeze/buy timers.
- Freeze time blocks player movement and weapon input. The round timer starts after freeze time; the buy timer continues from round start.
- Purchases are accepted only while the buy timer is active and the player is in a configured buy zone. Buy zones can optionally restrict access by team; unrestricted zones remain available when the team is set to None.
- Buy items are data assets and support weapon, armor, armor plus helmet, ammunition, and defuse kit purchases. Optional team restrictions are supported.
- Weapon damage does not affect a player on the same team. Death events update player counters and reward an enemy killer.
- Dead players lose their current inventory; surviving players retain their weapons and ammunition between rounds.
- Bomb carrier assignment transfers to another living Terrorist if the carrier dies before planting.
- Bomb planting is restricted to configured bombsites. The C4 countdown continues independently of the round timer. Defusing takes 10 seconds or 5 seconds with a kit and is interrupted if the defuser dies or leaves interaction range.
- In Hostage Rescue mode, Counter-Terrorists can escort hostages to configured rescue zones. The round ends when the configured hostages have all been rescued.
- Team elimination and time expiration use the selected objective mode. If C4 has already been planted, ordinary round-time expiration does not override the bomb outcome.
- The manager exposes team score, round number, remaining timers, match state, and player kill/death counters for later UI use. The assist field is reserved but assist attribution is not implemented.
- The match ends when a team reaches the configured round-win target or the 30-round regulation limit is reached. Sides switch after the configured first-half round count; a tied regulation score is exposed as a draw. A new match can be started with StartMatch().

## Known limitations

- No player model/weapon drop presentation, planting animation, defuse animation, hostage navigation AI, or hostage damage behavior yet. Dead players currently lose their inventory and have no knife fallback until the Stage 5 weapon roster adds it.
- Hostage movement is a simple escort follow, not the original hostage pathfinding.
- Kill rewards use a configurable common default rather than weapon-specific CS reward values.
- No graphical buy menu or scoreboard is included; the purchase and match data APIs are ready for Stage 7 UI.
- No Unity Editor compilation, Play Mode, or live CS 1.6 comparison is claimed. Those tests remain owner-controlled.

## References

- ReGameDLL game-rule cvars and defaults: https://github.com/rehlds/ReGameDLL_CS/blob/master/README.md
- ReGameDLL round timing and game-rule implementation: https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/multiplay_gamerules.cpp
- Game-rule interface: https://github.com/rehlds/ReGameDLL_CS/blob/master/regamedll/dlls/gamerules.h
