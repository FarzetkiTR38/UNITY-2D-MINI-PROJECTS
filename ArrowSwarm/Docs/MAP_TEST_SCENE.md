# MapTestScene gameplay testing

Open `Assets/_Project/Scenes/MapTestScene.unity` and select **MapSceneController**. The Inspector works in Edit and Play Mode. **Previous**, **Restart** and **Next** act on the selected campaign. **Jump to Level** takes an exact number. Shapes and Color Shift use their authored catalog sizes as bounds. Defense map selection opens a representative procedural level for that map.

**Defense Theme** lists the authored appearance catalog. Pick a theme to run it on the current Defense level, or use **Follow level rotation** to exercise the normal appearance sequence. Selecting a theme reloads the current attempt. During Play, **UI Appearance** and **Language** drive the real Light/Dark and localization bindings.

Play Mode also exposes hint and freeze balances, pause, camera reset and Defense outcome shortcuts. Set the skill balance to zero to open the existing reward popup from the HUD. A rewarded button supplies its reward locally. Tutorial runs only when enabled in this test scene. The saved profile serves as the initial values for this session's in-memory data.

On an outcome, the authored result panel stays open. Defense **Next** starts the next map level in place. Puzzle **Next** starts the next catalog entry, and the final entry offers **Retry**. Puzzle pause menu shortcuts resume the current board. Other exit actions start a fresh attempt at the selected level in MapTestScene. Stop Play to end the testing session.

## Implementation and verification

- [x] Preserve the open scene's unsaved edits and the two pre-existing worktree edits.
- [x] Bind the real Defense appearance catalog and verify all 31 themes at the same Defense level. Verify the terrain and portal sprites, return to level rotation, and load valid boards for all 12 maps.
- [x] Replace the puzzle slider with Inspector buttons and exact-level entry. Verify Defense 5 → 6 → 5, load all 100 puzzle entries, and verify the live Defense → Shapes → Color Shift → Defense round trip with one camera and one EventSystem.
- [x] Exercise the authored Defense Hint, Freeze, Pause, Resume, Revive and victory Next controls. Verify the tutorial enters and exits guidance on demand. Defense outcomes use the normal game events for these checks.
- [x] Fire a Shapes arrow through the Input System. Exercise exhausted Hint and local rewarded Continue after a normal blocked-arrow loss. Finish Shapes level 50 with the solver witness and press the authored Retry control.
- [x] Rotate Color Shift with the authored frame's pointer handler, spend and refill a rocket, complete level 1 using the solver witness, and advance through the authored Next control. Load level 50 directly.
- [x] Exercise the ten configured locale selections. Inspect actual Light/Dark captures at 1080×1920 and Color Shift at 1080×2400. Check the four Color Shift HUD controls against the Unity Game View safe rectangle.
- [x] Launch directly into Shapes level 15 using MapTestScene's authored managers. Step to level 16 and verify local reward balance and appearance edits. Compare the main save, backup, language, cached leaderboard and pending sync before and after Play.
- [x] Restore the original unsaved scene settings and Game View size. Verify that the review hub loads the gallery and all six images.
- [x] Commit the theme integration and the gameplay sandbox, then store this checklist and the preview together.

The first MCP run exposed a duplicate CoreManagers instance created before the test scene loaded. Its daily-login check wrote the save and backup. Both were restored using their exact pre-run SHA-256 fingerprints. The Editor now marks test launches before the domain reload so the bootstrapper uses the managers authored in MapTestScene.

### Review and resumption

The continuing review hub opens the gallery with two archived comparison frames and four current Unity captures. [MapTestScene native captures](http://127.0.0.1:8200/#/captures/MapTestScene/index.html)

For the next pass, open MapTestScene, select MapSceneController and start with the requested mode, level and appearance. Repeat the authored result controls and verify the same scene and save fingerprints afterward.
