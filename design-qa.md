# Design QA v3

- Source visual truth: `artifacts/references-v3/variable-red-zone.jpg` and `artifacts/references-v3/full-red-zone.jpg`
- Implementation screenshot: `artifacts/design-qa-v3/implementation-v3.png`
- Combined comparison: `artifacts/design-qa-v3/comparison-v3.png`
- Viewport: 960 × 100
- State: 9200 RPM maximum, red zone 8200–10000, gear 4, 144Hz target

**Evidence**

The combined comparison shows two game vehicles with different red-zone starts and the v3 horizontal implementation. V3 starts red between 8 and 9 for a 9200 RPM limiter and extends continuously to 10000, matching the variable-start behavior rather than forcing a whole-thousand interval.

The complete HUD is readable in the full comparison, so no additional focused crop is required.

**Required fidelity surfaces**

- Typography: unchanged game-like condensed numeral hierarchy.
- Layout: unchanged compact bottom-center scale and gear ring.
- Colors: variable red segment preserves the game pink-red family and reaches the scale endpoint.
- Asset fidelity: native vector HUD remains sharp; no missing image assets.
- Content: RPM, scale, and gear only.

**Findings**

- No actionable P0, P1, or P2 mismatch.
- Actual game red-zone start is inferred from the only available engine limit telemetry field; regression cases cover whole and half-thousand starts.

**Patches made**

- Red start changed from rounded maximum minus 1000 to actual `EngineMaxRpm - 1000`.
- Static cache now invalidates when red start changes even if two cars share the same rounded scale maximum.
- Default dynamic refresh changed from 60Hz to 144Hz and made configurable from 30–240Hz.

final result: passed