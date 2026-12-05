# Arrow tap review

- [x] Prioritize a direct hit on the rendered shaft or head in Defense, Shapes and Color Shift.
- [x] Give the empty gap between neighboring paths to the fireable arrow when the normal target is blocked.
- [x] Verify native Touchscreen input in Unity through MCP at 1080×1920 in Light and 1080×2400 in Dark. The Defense test used level 40, Shapes used level 6 and Color Shift used level 5.
- [x] Verify repeated blocked taps, an already rejected arrow becoming clear, two clear neighbors, exact midpoint taps, armed Rocket targeting, tap and flick detection, and camera panning.
- [x] Publish 12 before/after pairs and verify the gallery at desktop and phone browser widths. Each marker shows the actual viewport coordinates sent to Unity. Full Game View frames show the HUD and the life counter.

The near-side test taps the shaft at 0.12 cells from its center and the adjacent gap at 0.21 cells. At both sizes the gap tap removed the expected neighboring arrow without consuming a life. A direct blocked hit cost one life.

Implementation and native verification are in `bd094789`. The regression is available in Play Mode at **ArrowSwarm → Verification → Arrow Neighbor Tap (Play Mode)**. For gallery captures, call `ArrowSwarm.Core.Editor.TapGestureVerification.RunNeighborReview(folder, dark)` through Unity MCP from the main menu. Use `Captures/ArrowTouchReview/native/1920` and `Captures/ArrowTouchReview/native/2400` for the corresponding Game View profiles. Run `Tools/ArrowTouchReview/render.py` with a Python runtime that has Pillow. It validates the resolutions and publishes the gallery from passing native results.

Next checkpoint is user review of the implemented behavior and footage. [Open the ReviewHub gallery](http://127.0.0.1:8200/#%2Fcaptures%2FArrowTouchReview%2Findex.html)
