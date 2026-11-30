# Google Play Games progress sync

Arrow Swarm opens one Saved Games snapshot for the active Google Play Games profile when the game starts, returns to the foreground or records new campaign progress. It imports existing local progress on the first successful connection. Each mode keeps the highest unlock and best stars per level from every available copy. Tutorial completion is also combined. Settings, consumables, nicknames and the existing Unity leaderboard identity remain device-local. Offline play continues with the usual local save and backup. A local save already linked to a different Play Games profile stays local when the selected profile changes.

## Android service setup

- [x] Linked the Arrow Swarm Cloud project in Play Console and verified that **Saved Games** is enabled in the draft.
- [x] Set the Play Games project ID `244101825267` in `Assets/Plugins/Android/ArrowSwarmPlayGames.androidlib/res/values/arrowswarm_play_games.xml`.
- [x] Saved and verified the Google OAuth consent configuration with the `games`, `games_lite`, and `drive.appdata` scopes.
- [x] Linked three Android OAuth clients for `com.farzetkigames.arrowswarm` in the Play Games draft. They match the current classical, legacy, and post-quantum Play App Signing certificates.
- [x] Verified that the existing developer test account is listed in Play Games Services and added it to the Google Auth Platform Testing audience.
- [ ] Install a new Play-signed test build containing the sync integration on both devices. Update the phone in place and run the checks below with the authorized Play Games profile.

See [Play Games Services configuration](https://developer.android.com/games/pgs/console/setup) and [Saved Games](https://developer.android.com/games/pgs/savedgames).

## Phone and tablet verification

Use the same Play Games profile on both Android devices. Keep the older installation on the phone and update it in place to preserve its existing PlayerPrefs.

1. Launch the configured update on the phone with internet access. Note its unlocked levels and best stars in all three modes.
2. Launch the same version on the tablet. Verify those results appear and the completed tutorial does not repeat when the initial restore finishes during startup.
3. Play a different level offline on each device. Reconnect and foreground both, then verify both results appear on both devices. Replaying a level with fewer stars must preserve its previous best.
4. Confirm the game remains playable without a connected profile. On a test device with a disposable copy of the local save, switch the Play Games profile and verify the first profile’s progress is not sent to the second profile.

Unity MCP verified the merge with two isolated save models, including an older save, offline changes, a repeated merge, invalid snapshot rejection and preservation of device-local data. The Play Games configuration is ready for draft testing. Live verification awaits a Play-signed update containing this integration and two connected Android devices.
