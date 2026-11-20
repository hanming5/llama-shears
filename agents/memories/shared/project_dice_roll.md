---
name: dice_roll uses IRandom
description: Bundled MCP dice_roll evaluates standard dice notation through an IRandom seam
type: project
---

`dice_roll` (`LlamaShears.Api.Tools.ModelContextProtocol.Dice`) rolls standard notation (`1d20`, `d6`, `2d6+3`, `2d6+1d4-1`, `-1d4`) and returns each face, the signed group subtotal, the constant modifier, and the total.

`DiceRoller` takes `IRandom`. Do not put `Random` or `Random.Shared` in a constructor. `SharedRandom` is the production `IRandom` and calls `Random.Shared.Next` from the method. Tests substitute `IRandom`.

Each group is 1–100 dice with 2–1000 sides. `times` is 1–20. The notation must contain at least one die.
